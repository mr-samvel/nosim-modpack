using UnityEngine;

namespace NOSim.Core
{
    /// <summary>The ground and the hills of the map.</summary>
    public static class GroundView
    {
        private const float SearchHeight = 4000f, TargetHeight = 5f;

        /// <summary>Is there a clear line from a point above the ground at the first place to the second place?</summary>
        /// <param name="height">Meters above the ground of the first place.</param>
        public static bool CanSee(GlobalPosition from, float height, GlobalPosition to)
        {
            Vector3 eye = from.ToLocalPosition(), target = to.ToLocalPosition() + Vector3.up * TargetHeight;
            eye.y = GroundAt(eye) + height;
            return !Physics.Linecast(eye, target, PhysicsLayers.StaticsMask);
        }

        /// <summary>The height of the ground or the sea, in the local coordinates of the game.</summary>
        private static float GroundAt(Vector3 place)
        {
            float sea = Datum.LocalSeaY;
            Vector3 top = new Vector3(place.x, sea + SearchHeight, place.z);
            return Physics.Raycast(top, Vector3.down, out RaycastHit hit, SearchHeight, PhysicsLayers.StaticsMask) ? hit.point.y : sea;
        }
    }
}
