using UnityEngine;

namespace NOSim.Tools
{
    /// <summary>Finds places on the ground.</summary>
    internal static class Land
    {
        private const float Probe = 5000f, Flat = 0.97f, Dry = 3f, Draft = 20f;

        internal static Vector3 GroundAt(Vector3 point)
        {
            if (Find(point, out RaycastHit hit)) point.y = hit.point.y;
            return point;
        }

        /// <summary>The nearest place that is flat and dry. Vehicles fall over on a slope and are lost in water.</summary>
        internal static Vector3 FlatPlaceNear(Vector3 point)
        {
            for (float distance = 0f; distance <= 1500f; distance += 50f)
                for (float angle = 0f; angle < 360f; angle += distance > 0f ? 30f : 360f)
                    if (TryFlatPlace(point + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * distance, out Vector3 place)) return place;
            return GroundAt(point);
        }

        internal static bool TryFlatPlace(Vector3 point, out Vector3 place)
        {
            bool found = Find(point, out RaycastHit hit);
            place = hit.point;
            return found && hit.normal.y >= Flat && place.ToGlobalPosition().y >= Dry;
        }

        /// <summary>True if the sea is deep enough for a ship.</summary>
        internal static bool IsDeepSea(Vector3 point) => !Find(point, out RaycastHit hit) || hit.point.ToGlobalPosition().y < -Draft;

        internal static bool InView(Vector3 from, Vector3 to) => !Physics.Linecast(from, to, PhysicsLayers.StaticsMask);

        private static bool Find(Vector3 point, out RaycastHit hit) =>
            Physics.Raycast(new Vector3(point.x, Probe, point.z), Vector3.down, out hit, Probe * 2f, PhysicsLayers.StaticsMask);
    }
}