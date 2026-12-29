using UnityEngine;

namespace NOSim.Core
{
    /// <summary>Finds the laser that a missile in flight follows (CORE-12 and CORE-13).</summary>
    public sealed class LaserReceiver
    {
        private readonly Missile missile;
        private readonly SimAircraft launcher;
        private readonly Unit teammateTarget;

        /// <param name="teammateTarget">The laser of a teammate can guide the missile to this target only. Null: the missile does not use it.</param>
        public LaserReceiver(Missile missile, SimAircraft launcher, Unit teammateTarget)
        {
            this.missile = missile;
            this.launcher = launcher;
            this.teammateTarget = teammateTarget;
        }

        /// <summary>The lased target that the missile sees, or null.</summary>
        /// <param name="viewAngle">Degrees from the nose of the missile.</param>
        public Unit FindTarget(float viewAngle)
        {
            Unit own = launcher != null && launcher.Aircraft != null && !launcher.Aircraft.disabled ? launcher.LasedTarget : null;
            if (own != null) return Sees(own, viewAngle) ? own : null;
            return teammateTarget != null && missile.NetworkHQ.IsTargetLased(teammateTarget) && Sees(teammateTarget, viewAngle) ? teammateTarget : null;
        }

        private bool Sees(Unit target, float viewAngle) =>
            !target.disabled
            && Vector3.Angle(target.transform.position - missile.transform.position, missile.transform.forward) < viewAngle
            && target.LineOfSight(missile.transform.position, Sensors.AnyDistance);
    }
}