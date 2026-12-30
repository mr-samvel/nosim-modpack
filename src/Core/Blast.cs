using System.Collections.Generic;
using System.Reflection;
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
    /// Up to 200 kg, the game makes the damage immediately (DamageEffects). With more explosive, a shock wave travels to the units (Shockwave).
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

        // ---- Shock waves ----

        private const float LargestPressure = 25000f; // The game calculates: this value / (distance / blast power)³
        private const float PartOfSize = 0.333f;

        private static readonly Dictionary<Shockwave, IBlastRules> waves = new Dictionary<Shockwave, IBlastRules>();

        /// <summary>The game makes the shock wave while the weapon explodes.</summary>
        internal static void Note(Shockwave wave)
        {
            if (exploding != null) waves[wave] = exploding;
        }

        internal static void Begin(Shockwave wave) => exploding = waves.Count > 0 && waves.TryGetValue(wave, out IBlastRules rules) ? rules : null;

        internal static void Remove(Shockwave wave) => waves.Remove(wave);

        internal static void ChangePressure(Collider part, Vector3 origin, float traveled, ref float pressure, ref float blastPower)
        {
            if (exploding == null || part == null) return;
            Bounds bounds = part.bounds;
            float reach = traveled + (bounds.extents.x + bounds.extents.y + bounds.extents.z) * PartOfSize;
            if ((bounds.center - origin).sqrMagnitude > reach * reach) return; // The wave did not reach it.
            float factor = FactorFor(part);
            if (factor == 1f) return;
            blastPower *= factor;
            float distance = Mathf.Max(traveled / blastPower, 1f);
            pressure = LargestPressure / (distance * distance * distance);
        }

        // ---- Push on falling bombs (BMB-37) ----

        /// <summary>
        /// The speed in m/s that an explosion gives to a bomb: impulse x side area / mass.
        /// The original push is approximately 20 times stronger, so one interception moves all bombs of a row away from their targets.
        /// </summary>
        private static float PushOn(Missile bomb, Vector3 origin, float yield)
        {
            const float powerOfYield = 2f / 3f, nearest = 1f; // Meters
            float distance = Mathf.Max(Vector3.Distance(origin, bomb.transform.position), nearest);
            float impulse = CorePlugin.BlastPush.Value * Mathf.Pow(yield, powerOfYield) / distance;
            return impulse * bomb.definition.length * bomb.definition.width / bomb.rb.mass;
        }

        private static bool IsBomb(Missile missile)
        {
            WeaponInfo info = missile.GetWeaponInfo();
            return info != null && (info.bomb || info.glideBomb);
        }

        /// <summary>Explosions up to 200 kg. Returns false if the missile is not a bomb.</summary>
        internal static bool Push(Missile missile, Vector3 origin, float blastPower)
        {
            if (!IsBomb(missile)) return false;
            float yield = blastPower * blastPower * blastPower;
            missile.rb.linearVelocity += (missile.transform.position - origin).normalized * PushOn(missile, origin, yield);
            return true;
        }

        /// <summary>Larger explosions. The game limits the impulse of a shock wave to: this limit x yield. We use the limit to set the impulse.</summary>
        internal static void LimitPush(IDamageable damageable, Vector3 origin, ref float yield)
        {
            const float limit = 200f;
            if (damageable is Missile missile && missile != null && IsBomb(missile)) yield = PushOn(missile, origin, yield) * missile.rb.mass / limit;
        }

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

    [HarmonyPatch(typeof(Missile), nameof(Missile.Detonate))]
    internal static class NoteDetonation
    {
        private static void Prefix(Missile __instance) => Blast.Begin(__instance.persistentID);

        private static void Finalizer() => Blast.End();
    }

    [HarmonyPatch(typeof(Shockwave), nameof(Shockwave.SetOwner))]
    internal static class NoteShockwave
    {
        private static void Postfix(Shockwave __instance) => Blast.Note(__instance);
    }

    [HarmonyPatch(typeof(Shockwave), GameMembers.Update)]
    internal static class MoveShockwave
    {
        private static void Prefix(Shockwave __instance) => Blast.Begin(__instance);

        private static void Finalizer() => Blast.End();
    }

    [HarmonyPatch(typeof(Shockwave), GameMembers.OnDestroy)]
    internal static class ForgetShockwave
    {
        private static void Postfix(Shockwave __instance) => Blast.Remove(__instance);
    }

    [HarmonyPatch]
    internal static class ChangeShockwave
    {
        private static MethodBase TargetMethod() => AccessTools.Method(AccessTools.Inner(typeof(Shockwave), GameMembers.InfluencedObject), GameMembers.HasShockwaveReached);

        private static void Prefix(Collider ___collider, IDamageable ___damageable, Vector3 blastOrigin, float blastPropagation, ref float overpressure, ref float blastYield, ref float blastPower)
        {
            Blast.ChangePressure(___collider, blastOrigin, blastPropagation, ref overpressure, ref blastPower);
            Blast.LimitPush(___damageable, blastOrigin, ref blastYield);
        }
    }

    [HarmonyPatch(typeof(Missile), nameof(Missile.TakeShockwave))]
    internal static class ChangePushOnBomb
    {
        private static bool Prefix(Missile __instance, Vector3 origin, float blastPower) => !Blast.Push(__instance, origin, blastPower);
    }
}
