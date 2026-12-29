using BepInEx.Configuration;
using NOSim.Core;
using UnityEngine;

namespace NOSim.AGM
{
    /// <summary>Lock conditions of the four missiles (agm.md, AGM-1 to AGM-6).</summary>
    public class AgmRules : WeaponRules
    {
        private const float PositionTolerance = 100f;

        private readonly ConfigEntry<float> minRange, shortestLock, longestLock, laserLock, holdTime;

        public bool UsesLaser { get; }
        public override float HoldTime => holdTime.Value;

        public AgmRules(ConfigFile config, string weapon, bool usesLaser)
        {
            UsesLaser = usesLaser;
            minRange = config.Bind(weapon, "Minimum launch range", 0.5f, "Kilometers. A change needs a restart of the game.");
            shortestLock = config.Bind(weapon, "Lock time: shortest", 0.4f, "Seconds for a seeker lock. Each lock takes a random time between the shortest and the longest.");
            longestLock = config.Bind(weapon, "Lock time: longest", 1f, "Seconds for a seeker lock.");
            holdTime = config.Bind(weapon, "Hold time", 0.3f, "Seconds that you hold the trigger before the launch.");
            if (usesLaser) laserLock = config.Bind(weapon, "Lock time with a laser", 0f, "Seconds for a laser lock.");
        }

        public override void Prepare(WeaponInfo info) => info.targetRequirements.minRange = minRange.Value * Units.MetersPerKilometer;

        /// <summary>AGM-2: the seeker range for one target, in meters.</summary>
        public float SeekerRange(WeaponInfo info, Unit target)
        {
            float maximum = info.targetRequirements.maxRange * (UsesLaser ? AgmPlugin.HandoffPart.Value : 1f);
            if (target == null) return maximum;
            return Mathf.Min(maximum, Mathf.Max(target.GetVisibility() * AgmPlugin.SeekerFactor.Value, AgmPlugin.SeekerMinimum.Value * Units.MetersPerKilometer));
        }

        public override float LockRange(SimAircraft sim, WeaponStation station, Unit target) =>
            UsesLaser ? station.WeaponInfo.targetRequirements.maxRange : SeekerRange(station.WeaponInfo, target);

        public override LockCheck Check(SimAircraft sim, WeaponStation station, Unit target)
        {
            Aircraft aircraft = sim.Aircraft;
            FactionHQ hq = aircraft.NetworkHQ;
            WeaponInfo info = station.WeaponInfo;
            Vector3 eye = aircraft.transform.position;

            if (!hq.TryGetKnownPosition(target, out GlobalPosition known)) return LockCheck.No(LaunchCue.OldPosition);
            bool lased = UsesLaser && hq.IsTargetLased(target);
            if (!lased)
            {
                // The datalink can point the seeker, but the seeker must see the target (AGM-3).
                bool correct = hq.IsTargetPositionAccurate(target, PositionTolerance);
                bool lineOfSight = correct ? target.LineOfSight(eye, Sensors.AnyDistance) : !Physics.Linecast(eye, known.ToLocalPosition() + Vector3.up * 2f, PhysicsLayers.StaticsMask);
                if (!lineOfSight) return LockCheck.No(LaunchCue.NoLineOfSight);
                if (!correct) return LockCheck.No(LaunchCue.OldPosition);
            }

            float distance = FastMath.Distance(known, aircraft.GlobalPosition());
            float maximum = info.targetRequirements.maxRange;
            if (sim.IsLocal) maximum = Mathf.Min(maximum, sim.KinematicRange(station, target, known));
            float seekerRange = SeekerRange(info, target);
            if (distance > maximum || (!UsesLaser && distance > seekerRange)) return LockCheck.No(LaunchCue.OutOfRange);
            if (distance < info.targetRequirements.minRange) return LockCheck.No(LaunchCue.TooClose);
            if (Vector3.Angle(known.ToLocalPosition() - eye, aircraft.transform.forward) > AgmPlugin.LockAngle.Value) return LockCheck.No(LaunchCue.OutOfArc);
            if (target.speed * Units.KmhPerMeterPerSecond > AgmPlugin.MaxTargetSpeed.Value) return LockCheck.No(AgmCues.TooFast);

            if (lased) return LockCheck.Yes(laserLock.Value, laserLock.Value);
            if (distance > seekerRange) return LockCheck.No(AgmCues.NoLaser);
            Sensors.NoteOwn(aircraft, target);
            return LockCheck.Yes(shortestLock.Value, longestLock.Value);
        }
    }
}
