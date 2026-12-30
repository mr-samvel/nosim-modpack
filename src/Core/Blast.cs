using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace NOSim.Core
{
    /// <summary>The types of targets that have their own kill distance (rockets.md and bombs.md, section 6).</summary>
    public enum BlastTarget
    {
        /// <summary>Trucks and emplacements</summary>
        LittleArmor,
        /// <summary>Light APCs and IFVs</summary>
        LightArmor,
        /// <summary>Heavy IFVs and anti-aircraft gun vehicles</summary>
        HeavyArmor,
        Tank,
        /// <summary>Pillboxes and infantry bunkers</summary>
        Fortification,
        /// <summary>Aircraft shelters, munitions bunkers, underground hangars and dams</summary>
        HardStructure
    }

    public interface IBlastRules
    {
        /// <summary>Multiple of the original kill distance.</summary>
        float BlastFactor(BlastTarget target);
    }

    /// <summary>
    /// RKT-15 and BMB-30: a different kill distance for each type of target.
    /// In the game, the damage of an explosion decreases with: distance / blast power. We change the blast power only for this unit and this weapon.
    /// </summary>
    public static class Blast
    {
        // Limits of the blast armor in the game data: trucks and emplacements have 100 or less, light APCs and IFVs 120 to 200, heavy ones 300 to 400, tanks 450 or more.
        private const float LittleArmor = 100f, LightArmor = 200f, HeavyArmor = 400f, HardArmor = 1000f;

        private static readonly Dictionary<PersistentID, IBlastRules> weapons = new Dictionary<PersistentID, IBlastRules>();
        private static IBlastRules exploding;

        public static void Add(Missile missile, IBlastRules rules) => weapons[missile.persistentID] = rules;

        public static void Remove(Missile missile) => weapons.Remove(missile.persistentID);

        internal static void Begin(PersistentID missile) => exploding = weapons.TryGetValue(missile, out IBlastRules rules) ? rules : null;

        internal static void End() => exploding = null;

        internal static float FactorFor(Collider part)
        {
            if (exploding == null || !part.TryGetComponent(out IDamageable damageable)) return 1f;
            BlastTarget? type = TypeOf(damageable.GetUnit(), damageable.GetArmorProperties());
            return type.HasValue ? exploding.BlastFactor(type.Value) : 1f;
        }

        /// <summary>Null for all other units. They keep the damage of the original game.</summary>
        public static BlastTarget? TypeOf(Unit unit, ArmorProperties armor)
        {
            if (armor == null) return null;
            if (unit is Building && armor.blastArmor >= HardArmor) return BlastTarget.HardStructure;
            if (UnitTypes.IsEmplacement(unit)) return armor.blastArmor <= LittleArmor ? BlastTarget.LittleArmor : BlastTarget.Fortification;
            if (!(unit is GroundVehicle)) return null;
            if (armor.blastArmor <= LittleArmor) return BlastTarget.LittleArmor;
            if (armor.blastArmor <= LightArmor) return BlastTarget.LightArmor;
            return armor.blastArmor <= HeavyArmor ? BlastTarget.HeavyArmor : BlastTarget.Tank;
        }

        public static BlastTarget? TypeOf(Unit unit) =>
            unit != null && unit.partLookup.Count > 0 && unit.partLookup[0] != null ? TypeOf(unit, unit.partLookup[0].GetArmorProperties()) : null;
    }

    [HarmonyPatch(typeof(DamageEffects), nameof(DamageEffects.BlastFrag))]
    internal static class NoteExplosion
    {
        private static void Prefix(PersistentID missileID) => Blast.Begin(missileID);

        private static void Finalizer() => Blast.End();
    }

    [HarmonyPatch(typeof(DamageEffects), nameof(DamageEffects.FragTrace))]
    internal static class ChangeKillDistance
    {
        private static void Prefix(ref float blastPower, Collider fragTarget) => blastPower *= Blast.FactorFor(fragTarget);
    }
}