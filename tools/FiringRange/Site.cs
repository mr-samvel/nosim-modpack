using System.Collections.Generic;
using NOSim.Tools;
using UnityEngine;

namespace NOSim.FiringRange
{
    /// <summary>A flat place with a clear view from the attack direction. All cases use the same sites.</summary>
    internal sealed class Site
    {
        internal const float DefenseDistance = 300f; // Meters in front of the target
        internal const float Spacing = 40f;          // Meters between two units of a formation

        private const float Grid = 4000f, Separation = 7000f, HalfWidth = 2.5f * Spacing, TargetHeight = 3f;

        private const float OpenSea = 12000f, SeaStep = 500f, LaunchDistance = 32000f, CorridorWidth = 2500f;
        private const float LowestApproach = 2000f, FarthestHelicopter = 7000f, FreeAir = 100f; // The ground under a helicopter must be low.

        // Distance and height of the aircraft where the view to the target must be clear.
        private static readonly Vector2[] viewpoints =
        {
            new Vector2(12000f, 2000f), new Vector2(8000f, 2000f), new Vector2(4000f, 2000f), new Vector2(6400f, 200f), new Vector2(5000f, 150f), new Vector2(3200f, 100f), new Vector2(1500f, 50f)
        };

        private readonly GlobalPosition center;
        internal readonly int Number;
        internal readonly Vector3 Forward, Right; // Forward is the flight direction of the attacker.

        /// <summary>The game moves its origin, so the position is new each time.</summary>
        internal Vector3 Center => center.ToLocalPosition();

        private Site(int number, Vector3 center, Vector3 forward)
        {
            Number = number;
            this.center = center.ToGlobalPosition();
            Forward = forward;
            Right = Vector3.Cross(Vector3.up, forward);
        }

        /// <summary>The search always uses the same sequence, so each run finds the same sites.</summary>
        internal static List<Site> Find(int count, bool atSea, bool longFlights)
        {
            List<Site> sites = new List<Site>();
            float half = NetworkSceneSingleton<LevelInfo>.i.mapSize / 2f;
            for (float x = -half; x <= half; x += Grid)
                for (float z = -half; z <= half; z += Grid)
                {
                    if (sites.Count == count) return sites;
                    Vector3 point = new GlobalPosition(x, 0f, z).ToLocalPosition();
                    Vector3 place = point;
                    if (!(atSea ? Land.IsDeepSea(point) : Land.TryFlatPlace(point, out place)) || sites.Exists(s => Vector3.Distance(s.Center, place) < Separation)) continue;
                    if (TryDirection(place, atSea, longFlights ? sites : new List<Site>(), out Vector3 forward)) sites.Add(new Site(sites.Count + 1, place, forward));
                }
            return sites;
        }

        private static bool TryDirection(Vector3 place, bool atSea, List<Site> others, out Vector3 forward)
        {
            for (float bearing = 0f; bearing < 360f; bearing += 15f)
            {
                forward = Quaternion.Euler(0f, bearing, 0f) * Vector3.forward;
                if (!(atSea ? HasOpenSea(place, forward) : HasClearView(place, forward) && HasRoom(place, forward) && HasRoom(place - forward * DefenseDistance, forward))) continue;
                Vector3 direction = forward;
                if (!others.Exists(o => IsInCorridor(o.Center, place, direction) || IsInCorridor(place, o.Center, o.Forward))) return true;
            }
            forward = default;
            return false;
        }

        /// <summary>A missile that flies low can hit the target of a different site.</summary>
        private static bool IsInCorridor(Vector3 point, Vector3 target, Vector3 forward)
        {
            Vector3 path = target - point;
            float along = Vector3.Dot(path, forward);
            return along > -CorridorWidth && along < LaunchDistance && (path - forward * along).magnitude < CorridorWidth;
        }

        /// <summary>The ships and the last part of the flight need open sea. The launch must be in the map.</summary>
        private static bool HasOpenSea(Vector3 place, Vector3 forward)
        {
            Vector3 launch = (place - forward * LaunchDistance).ToGlobalPosition().AsVector3();
            float half = NetworkSceneSingleton<LevelInfo>.i.mapSize / 2f;
            if (Mathf.Abs(launch.x) > half || Mathf.Abs(launch.z) > half) return false;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            for (float distance = 0f; distance <= OpenSea; distance += SeaStep)
                foreach (float side in new[] { -SeaStep, 0f, SeaStep })
                    if (!Land.IsDeepSea(place - forward * distance + right * side)) return false;
            return true;
        }
        private static bool HasClearView(Vector3 place, Vector3 forward)
        {
            foreach (Vector2 point in viewpoints)
                if (!Land.InView(place - forward * point.x + Vector3.up * point.y, place + Vector3.up * TargetHeight)) return false;
            for (float distance = LowestApproach; distance <= FarthestHelicopter; distance += FreeAir)
                if (Land.GroundAt(place - forward * distance).y > place.y + FreeAir) return false;
            return true;
        }

        private static bool HasRoom(Vector3 middle, Vector3 forward)
        {
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            for (float side = -HalfWidth; side <= HalfWidth; side += Spacing)
            {
                if (!Land.TryFlatPlace(middle + right * side, out Vector3 place) || Mathf.Abs(place.y - middle.y) > DefenseDistance / 10f) return false;
                if (Physics.CheckSphere(place + Vector3.up * 8f, 6f, PhysicsLayers.StaticsMask)) return false;
            }
            return true;
        }
    }
}
