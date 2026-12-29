using System.Collections.Generic;
using HarmonyLib;

namespace NOSim.FiringRange
{
    /// <summary>Keeps the trials apart: a unit can shoot only at units of its own trial. It also finds who shot a weapon down.</summary>
    internal static class Referee
    {
        private static readonly Dictionary<Unit, Trial> trials = new Dictionary<Unit, Trial>();

        /// <summary>If it is off, all units of the map can take part. We use this to find the effect of other units.</summary>
        internal static bool KeepApart = true;

        internal static void Add(Unit unit, Trial trial) => trials[unit] = trial;
        internal static void Remove(Unit unit) => trials.Remove(unit);

        /// <summary>A missile belongs to the trial of its launcher. A bomblet belongs to the trial of its bomb.</summary>
        internal static Trial TrialOf(Unit unit)
        {
            for (; unit != null; unit = (unit as Missile)?.owner)
                if (trials.TryGetValue(unit, out Trial trial)) return trial;
            return null;
        }

        [HarmonyPatch(typeof(CombatAI), nameof(CombatAI.AnalyzeTarget))]
        private static class TargetChoice
        {
            private static bool Prefix(Unit analyzer, TrackingInfo trackingInfo, ref bool waitingForAlliedAttacks, ref OpportunityThreat __result)
            {
                if (!trackingInfo.TryGetUnit(out Unit target)) return true;
                Trial own = TrialOf(analyzer), other = TrialOf(target);
                bool allowed = own != null ? own.UnitsCanShoot && (own == other || !KeepApart) : other == null || !KeepApart;
                if (allowed) return true;
                waitingForAlliedAttacks = false;
                __result = new OpportunityThreat(0f, 0f);
                return false;
            }
        }

        [HarmonyPatch(typeof(Missile), nameof(Missile.TakeDamage))]
        private static class ShootDown
        {
            private static void Prefix(Missile __instance, out bool __state) => __state = __instance.disabled;

            private static void Postfix(Missile __instance, bool __state, float impactDamage, PersistentID dealerID)
            {
                if (__state || !__instance.disabled) return;
                TrialOf(__instance)?.WeaponDestroyed(__instance, impactDamage > 0f ? null : NameOf(dealerID));
            }

            internal static string NameOf(PersistentID id) =>
                UnitRegistry.TryGetPersistentUnit(id, out PersistentUnit unit) && unit.definition != null ? unit.definition.unitName : null;
        }

        /// <summary>A weapon that flies into an interceptor explodes, but the game does not tell who destroyed it.</summary>
        [HarmonyPatch(typeof(Missile), nameof(Missile.Detonate))]
        private static class Collision
        {
            private const float ContactDistance = 50f; // Meters. The two missiles move fast between two pictures.

            private static void Prefix(Missile __instance)
            {
                if (__instance.disabled) return;
                Trial trial = TrialOf(__instance);
                if (trial == null || !trial.IsFarFromTarget(__instance)) return;
                Missile interceptor = trial.Interceptors.Find(i => i != null && FastMath.InRange(i.transform.position, __instance.transform.position, ContactDistance));
                if (interceptor != null) trial.WeaponDestroyed(__instance, ShootDown.NameOf(interceptor.ownerID));
            }
        }
    }
}