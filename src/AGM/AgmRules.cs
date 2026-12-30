using BepInEx.Configuration;
using NOSim.Core;
using UnityEngine;

namespace NOSim.AGM
{
    /// <summary>Lock conditions of the four missiles (agm.md, AGM-1 to AGM-6).</summary>
    public class AgmRules : WeaponRules
    {

        private readonly ConfigEntry<float> minRange, shortestLock, longestLock, laserLock;
        private readonly WeaponTrigger trigger;
        private readonly LaunchCondition[] conditions;

        public bool UsesLaser { get; }
        public override bool UsesTeammateLaser => UsesLaser;
        public override WeaponTrigger Trigger(bool targetSelected) => trigger;
        protected override LaunchCondition[] Conditions => conditions;

        public AgmRules(ConfigFile config, string weapon, bool usesLaser)
        {
            UsesLaser = usesLaser;
            minRange = config.Bind(weapon, "Minimum launch range", 0.5f, ModulePlugin.Kilometers + ModulePlugin.NeedsRestart);
            shortestLock = config.Bind(weapon, "Lock time: shortest", 0.4f, "Seconds for a seeker lock. Each lock takes a random time between the shortest and the longest.");
            longestLock = config.Bind(weapon, "Lock time: longest", 1f, "Seconds for a seeker lock.");
            trigger = LaunchTrigger.Single(config.Bind(weapon, "Hold time", 0.3f, "Seconds that you hold the trigger before the launch."));
            if (usesLaser) laserLock = config.Bind(weapon, "Lock time with a laser", 0f, "Seconds for a laser lock.");
            conditions = new LaunchCondition[]
            {
                LaunchConditions.KnownPosition, ViewOrLaser, LaunchConditions.Range, SeekerOrLaserRange, LaunchConditions.NotTooClose,
                LaunchConditions.Angle((in LaunchSituation situation) => AgmPlugin.LockAngle.Value), NotTooFast, SeekerOrLaser
            };
        }

        public override WeaponGuidance AddGuidance(GameObject weapon) => weapon.AddComponent<AgmGuidance>();

        public override void Prepare(WeaponInfo info) => info.targetRequirements.minRange = minRange.Value * Units.MetersPerKilometer;

        /// <summary>AGM-2: the seeker range for one target, in meters.</summary>
        public float SeekerRange(WeaponInfo info, Unit target)
        {
            float maximum = info.targetRequirements.maxRange * (UsesLaser ? AgmPlugin.HandoffPart.Value : 1f);
            if (target == null) return maximum;
            return Mathf.Min(maximum, Mathf.Max(target.GetVisibility() * AgmPlugin.SeekerFactor.Value, AgmPlugin.SeekerMinimum.Value * Units.MetersPerKilometer));
        }

        public override float LockRange(WeaponStation station, Unit target) =>
            UsesLaser ? base.LockRange(station, target) : SeekerRange(station.WeaponInfo, target);

        // ---- Conditions ----

        private bool HasLaser(in LaunchSituation situation) => UsesLaser && situation.IsLased;

        private bool IsInSeekerRange(in LaunchSituation situation) => situation.Distance <= SeekerRange(situation.Weapon, situation.Target);

        /// <summary>The datalink can point the seeker, but the seeker must see the target (AGM-3).</summary>
        private LaunchCue ViewOrLaser(in LaunchSituation situation) => HasLaser(situation) ? null : LaunchConditions.View(situation);

        private LaunchCue SeekerOrLaserRange(in LaunchSituation situation) => UsesLaser || IsInSeekerRange(situation) ? null : LaunchCue.OutOfRange;

        private static LaunchCue NotTooFast(in LaunchSituation situation) =>
            situation.Target.speed * Units.KmhPerMeterPerSecond > AgmPlugin.MaxTargetSpeed.Value ? AgmCues.TooFast : null;

        /// <summary>Outside the range of the seeker, the missile needs a laser.</summary>
        private LaunchCue SeekerOrLaser(in LaunchSituation situation) => HasLaser(situation) || IsInSeekerRange(situation) ? null : LaunchCue.NoLaser;

        protected override LockCheck Accept(in LaunchSituation situation)
        {
            if (HasLaser(situation)) return LockCheck.Yes(laserLock.Value, laserLock.Value);
            Sensors.NoteOwn(situation.Aircraft, situation.Target);
            return LockCheck.Yes(shortestLock.Value, longestLock.Value);
        }
    }
}
