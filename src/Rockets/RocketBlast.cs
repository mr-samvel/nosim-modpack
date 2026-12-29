using System.Collections.Generic;
using HarmonyLib;
using NOSim.Core;
using UnityEngine;

namespace NOSim.Rockets
{
    /// <summary>
    /// RKT-15: a larger kill distance against units with little armor.
    /// In the game, the damage of an explosion decreases with: distance / blast power. We increase the blast power only for this unit and this rocket.
    /// </summary>
    internal static class RocketBlast
    {
        // Limits of the blast armor in the game data: trucks and emplacements have 100 or less, light APCs and IFVs 120 to 200, heavy ones 300 to 400, tanks 450 or more.
        private const float LittleArmor = 100f, LightArmor = 200f, HeavyArmor = 400f;

        private static readonly Dictionary<PersistentID, RocketRules> rockets = new Dictionary<PersistentID, RocketRules>();
        private static RocketRules exploding;

        internal static void Add(Missile missile, RocketRules rules) => rockets[missile.persistentID] = rules;

        internal static void Remove(Missile missile) => rockets.Remove(missile.persistentID);

        internal static void Begin(PersistentID missile) => exploding = rockets.TryGetValue(missile, out RocketRules rules) ? rules : null;

        internal static void End() => exploding = null;

        internal static float FactorFor(Collider part)
        {
            if (exploding == null || !part.TryGetComponent(out IDamageable damageable)) return 1f;
            Unit unit = damageable.GetUnit();
            bool vehicle = unit is GroundVehicle;
            if (!vehicle && !UnitTypes.IsEmplacement(unit)) return 1f;
            ArmorProperties armor = damageable.GetArmorProperties();
            if (armor == null) return 1f;
            if (armor.blastArmor <= LittleArmor) return exploding.LittleArmorFactor.Value;
            if (!vehicle || armor.blastArmor > HeavyArmor) return 1f;
            return armor.blastArmor <= LightArmor ? exploding.LightArmorFactor.Value : exploding.HeavyArmorFactor.Value;
        }

        /// <summary>An unguided ripple can destroy the unit. The AGR-24 has a better way for armored vehicles: the laser.</summary>
        internal static bool IsAreaTarget(Unit unit, RocketRules rules) =>
            (unit is GroundVehicle || UnitTypes.IsEmplacement(unit))
            && unit.partLookup.Count > 0 && unit.partLookup[0] != null && unit.partLookup[0].GetArmorProperties()?.blastArmor <= (rules.Guided ? LittleArmor : LightArmor);
    }

    [HarmonyPatch(typeof(DamageEffects), nameof(DamageEffects.BlastFrag))]
    internal static class NoteExplosion
    {
        private static void Prefix(PersistentID missileID) => RocketBlast.Begin(missileID);

        private static void Finalizer() => RocketBlast.End();
    }

    [HarmonyPatch(typeof(DamageEffects), nameof(DamageEffects.FragTrace))]
    internal static class IncreaseKillDistance
    {
        private static void Prefix(ref float blastPower, Collider fragTarget) => blastPower *= RocketBlast.FactorFor(fragTarget);
    }
}
