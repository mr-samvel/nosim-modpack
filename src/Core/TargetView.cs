using UnityEngine;

namespace NOSim.Core
{
    /// <summary>The lock conditions that all modules use.</summary>
    public static class TargetView
    {
        private const float PositionTolerance = 100f;
        private const float AboveGround = 2f;

        /// <summary>Returns the reason why the aircraft cannot see the target now, or null if it sees it.</summary>
        public static LaunchCue Examine(Aircraft aircraft, Unit target, GlobalPosition known)
        {
            Vector3 eye = aircraft.transform.position;
            // The position of the datalink can be wrong. Then we examine the view to that position, not to the true one.
            bool correct = aircraft.NetworkHQ.IsTargetPositionAccurate(target, PositionTolerance);
            bool lineOfSight = correct ? target.LineOfSight(eye, Sensors.AnyDistance) : !Physics.Linecast(eye, known.ToLocalPosition() + Vector3.up * AboveGround, PhysicsLayers.StaticsMask);
            if (!lineOfSight) return LaunchCue.NoLineOfSight;
            return correct ? null : LaunchCue.OldPosition;
        }
    }
}
