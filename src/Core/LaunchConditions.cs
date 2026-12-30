using System;
using UnityEngine;

namespace NOSim.Core
{
    /// <summary>What the pilot sees and does at the moment of one examination. The conditions of a weapon use it.</summary>
    public readonly struct LaunchSituation
    {
        public readonly SimAircraft Sim;
        public readonly WeaponStation Station;
        public readonly Unit Target;
        /// <summary>The position in the datalink. It is only correct if "HasPosition" is true.</summary>
        public readonly GlobalPosition Known;
        public readonly bool HasPosition;
        /// <summary>Meters to the known position.</summary>
        public readonly float Distance;

        public LaunchSituation(SimAircraft sim, WeaponStation station, Unit target)
        {
            Sim = sim;
            Station = station;
            Target = target;
            HasPosition = sim.Aircraft.NetworkHQ.TryGetKnownPosition(target, out Known);
            Distance = HasPosition ? FastMath.Distance(Known, sim.Aircraft.GlobalPosition()) : 0f;
        }

        public Aircraft Aircraft => Sim.Aircraft;
        public WeaponInfo Weapon => Station.WeaponInfo;

        /// <summary>Degrees from the nose of the aircraft.</summary>
        public float Angle => Vector3.Angle(Known.ToLocalPosition() - Aircraft.transform.position, Aircraft.transform.forward);

        /// <summary>An aircraft of the same side has its laser on the target.</summary>
        public bool IsLased => Aircraft.NetworkHQ.IsTargetLased(Target);
    }

    /// <summary>Returns the launch text that gives the problem, or null if the condition is satisfied.</summary>
    public delegate LaunchCue LaunchCondition(in LaunchSituation situation);

    public delegate float LaunchLimit(in LaunchSituation situation);

    /// <summary>The conditions that more than one module uses. Each weapon has a list, and the first problem goes on the HUD.</summary>
    public static class LaunchConditions
    {
        public static readonly LaunchCondition[] None = Array.Empty<LaunchCondition>();

        public static LaunchCue KnownPosition(in LaunchSituation situation) => situation.HasPosition ? null : LaunchCue.OldPosition;

        /// <summary>The aircraft must see the target now.</summary>
        public static LaunchCue View(in LaunchSituation situation) => TargetView.Examine(situation.Aircraft, situation.Target, situation.Known);

        /// <summary>The laser of the launch aircraft itself must be on the target.</summary>
        public static LaunchCue OwnLaser(in LaunchSituation situation) => situation.Sim.LasedTarget == situation.Target ? null : LaunchCue.NoLaser;

        /// <summary>The range of the weapon in the game data. For the player, also the range that its energy gives now.</summary>
        public static LaunchCue Range(in LaunchSituation situation)
        {
            float maximum = situation.Weapon.targetRequirements.maxRange;
            if (situation.Sim.IsLocal) maximum = Mathf.Min(maximum, situation.Sim.KinematicRange(situation.Station, situation.Target, situation.Known));
            return situation.Distance > maximum ? LaunchCue.OutOfRange : null;
        }

        public static LaunchCue NotTooClose(in LaunchSituation situation) =>
            situation.Distance < situation.Weapon.targetRequirements.minRange ? LaunchCue.TooClose : null;

        /// <param name="largest">Degrees from the nose of the aircraft.</param>
        public static LaunchCondition Angle(LaunchLimit largest) => (in LaunchSituation situation) => situation.Angle > largest(situation) ? LaunchCue.OutOfArc : null;
    }
}
