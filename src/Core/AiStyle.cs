using HarmonyLib;
using UnityEngine;

namespace NOSim.Core
{
    /// <summary>
    /// The person in an AI aircraft (CORE-50 to CORE-52). The game gives almost all pilots the same skill and bravery.
    /// Thus each pilot gets small differences that stay the same, and each decision varies a little.
    /// </summary>
    public sealed class AiStyle : AircraftPart
    {
        private const float LeastSkill = 0.3f, SkillLoss = 0.25f, BraveryDeviation = 0.18f, HabitDeviation = 0.5f;
        private const float RangeMargin = 500f; // Meters. The function of the game adds 20% to the range of a defense.
        private const float DeepInDefenses = 4000f; // Meters inside the range of a known air defense. From here, the danger does not increase.

        private static float lastAvoidanceEnd = -1000f;

        private bool ready;
        private float skillPart, braveryChange;
        private GlobalPosition avoidedPlace;
        private float avoidedRadius, avoidedUntil = -1000f;

        /// <summary>From 0.3 to 1.</summary>
        public float Skill => Mathf.Clamp(Aircraft.skill * Personal().skillPart, LeastSkill, 1f);

        /// <summary>From 0 to 1. The usual value is 0.5.</summary>
        public float Bravery => Mathf.Clamp01(Aircraft.bravery + Personal().braveryChange);

        /// <summary>From -1 to 1. A habit of this pilot, for example to use many weapons.</summary>
        public float Habit { get; private set; }

        public static AiStyle Get(Aircraft aircraft) => Of<AiStyle>(aircraft);

        /// <summary>A value that is a little different each time.</summary>
        /// <param name="part">The usual size of the difference, as a part of the value.</param>
        public static float Vary(float value, float part) => value * (1f + part * Mathf.Clamp(GaussianRandom.NormalRandom(1f), -2f, 2f));

        /// <summary>How dangerous the known air defenses make this place: from 0 to 1.</summary>
        public float DangerAt(GlobalPosition place) => Mathf.Clamp01(CombatAI.GetSafeStandoffDist(place, Aircraft.NetworkHQ) / DeepInDefenses);

        /// <summary>No known air defense can shoot at an aircraft at this place.</summary>
        public bool IsOutOfRange(GlobalPosition place) => CombatAI.GetSafeStandoffDist(place, Aircraft.NetworkHQ) < RangeMargin;

        /// <summary>CORE-52: for some time, the pilot does not select targets near this place.</summary>
        public void Avoid(GlobalPosition place, float radius, float seconds)
        {
            avoidedPlace = place;
            avoidedRadius = radius;
            avoidedUntil = Time.timeSinceLevelLoad + seconds;
            lastAvoidanceEnd = Mathf.Max(lastAvoidanceEnd, avoidedUntil);
        }

        public bool Avoids(GlobalPosition place) => Time.timeSinceLevelLoad < avoidedUntil && FastMath.InRange(place, avoidedPlace, avoidedRadius);

        private AiStyle Personal()
        {
            if (ready) return this;
            ready = true;
            skillPart = 1f - Random.value * SkillLoss;
            braveryChange = Mathf.Clamp(GaussianRandom.NormalRandom(BraveryDeviation), -2f * BraveryDeviation, 2f * BraveryDeviation);
            Habit = Mathf.Clamp(GaussianRandom.NormalRandom(HabitDeviation), -1f, 1f);
            return this;
        }

        [HarmonyPatch(typeof(CombatAI), nameof(CombatAI.AnalyzeTarget))]
        private static class NoTargetInAvoidedPlace
        {
            private static void Postfix(Unit analyzer, TrackingInfo trackingInfo, ref OpportunityThreat __result)
            {
                if (Time.timeSinceLevelLoad >= lastAvoidanceEnd || !(analyzer is Aircraft aircraft) || !aircraft.TryGetComponent(out AiStyle style)) return;
                if (style.Avoids(trackingInfo.GetPosition())) __result = new OpportunityThreat(0f, __result.threat);
            }
        }
    }
}
