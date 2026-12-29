using HarmonyLib;
using UnityEngine;

namespace NOSim.Rockets
{
    /// <summary>
    /// The point where an unguided rocket lands if the aircraft launches it now (RKT-11).
    /// We keep it relative to the aircraft. Thus it does not stay behind when the aircraft turns between two calculations.
    /// </summary>
    public sealed class ImpactPoint
    {
        private const float Interval = 0.1f; // We spread the steps of one calculation over this time.
        private const int UsualSteps = 300;  // A flight of 5 seconds. A short calculation must not make the next one slow.
        private const int MostSteps = 40;    // For each frame. With few frames per second, the calculation takes more time, but it does not make them slower.
        private const float Smoothing = 12f; // A larger value follows the calculation more quickly.

        private static readonly AccessTools.FieldRef<MountedMissile, float> railSpeed = AccessTools.FieldRefAccess<MountedMissile, float>(nameof(railSpeed));
        private static readonly AccessTools.FieldRef<MountedMissile, float> railLength = AccessTools.FieldRefAccess<MountedMissile, float>(nameof(railLength));

        private WeaponStation station;
        private MountedMissile rocket;
        private Vector3 podPosition, podDirection; // Relative to the aircraft
        private float podSpeed, podDelay; // The rocket needs some time to leave its rail.

        private RocketFlight.Fall fall;
        private int steps = UsualSteps; // Of the last calculation
        private float lastStart = -1000f;
        private GlobalPosition startPosition;
        private Quaternion startAttitude;
        private Vector3 newDirection, direction;
        private float newDistance;

        /// <summary>False if the rocket does not land in the maximum launch range (RKT-14).</summary>
        public bool Valid { get; private set; }
        /// <summary>The last calculation is complete, and the rocket flies too far.</summary>
        public bool TooFar { get; private set; }
        public float Distance { get; private set; }

        public Vector3 DirectionFrom(Aircraft aircraft) => aircraft.transform.TransformDirection(direction);

        public Vector3 PositionFrom(Aircraft aircraft) => aircraft.transform.position + DirectionFrom(aircraft) * Distance;

        public void Update(Aircraft aircraft, WeaponStation weaponStation)
        {
            if (station != weaponStation)
            {
                station = weaponStation;
                fall = null;
                Valid = TooFar = false;
            }
            if (fall == null && Time.timeSinceLevelLoad - lastStart >= Interval) Begin(aircraft);
            if (fall != null && fall.Advance(Mathf.Clamp(Mathf.CeilToInt(steps * Time.deltaTime / Interval), 1, MostSteps))) End();
            if (!Valid) return;
            float part = 1f - Mathf.Exp(-Smoothing * Time.deltaTime);
            direction = Vector3.Slerp(direction, newDirection, part);
            Distance = Mathf.Lerp(Distance, newDistance, part);
        }

        /// <summary>The pods of some aircraft do not point in the same direction. We use the pod of the next rocket.</summary>
        private void FindPod(Aircraft aircraft)
        {
            if (!(station.Weapons.Find(weapon => weapon != null && weapon.ammo > 0) is MountedMissile next) || next == rocket) return;
            rocket = next;
            Transform frame = aircraft.transform;
            podPosition = frame.InverseTransformPoint(rocket.transform.position);
            podDirection = frame.InverseTransformDirection(rocket.transform.forward);
            // The rockets come from the left and from the right. The sight stays between them.
            podPosition.x = podDirection.x = 0f;
            bool hasRail = railLength(rocket) > 0f && railSpeed(rocket) > 0f;
            podSpeed = hasRail ? railSpeed(rocket) : 0f;
            podDelay = hasRail ? railLength(rocket) / railSpeed(rocket) : 0f;
        }

        private void Begin(Aircraft aircraft)
        {
            lastStart = Time.timeSinceLevelLoad;
            FindPod(aircraft);
            Transform frame = aircraft.transform;
            startPosition = frame.position.ToGlobalPosition();
            startAttitude = frame.rotation;
            Vector3 turnRate = aircraft.rb.angularVelocity;
            Quaternion turn = Quaternion.AngleAxis(turnRate.magnitude * podDelay * Mathf.Rad2Deg, turnRate); // Until the rocket leaves its rail
            Vector3 nose = turn * frame.TransformDirection(podDirection).normalized;
            Vector3 velocity = turn * aircraft.rb.linearVelocity;
            fall = RocketFlight.Of(station.WeaponInfo).Begin(aircraft, frame.TransformPoint(podPosition) + velocity * podDelay, Quaternion.LookRotation(nose, frame.up),
                velocity + nose * podSpeed, station.WeaponInfo.targetRequirements.maxRange);
        }

        private void End()
        {
            bool wasValid = Valid;
            steps = Mathf.Max(fall.Steps, UsualSteps);
            Valid = fall.Hits;
            TooFar = !Valid;
            if (Valid)
            {
                Vector3 way = fall.Impact - startPosition;
                newDirection = Quaternion.Inverse(startAttitude) * way.normalized;
                newDistance = way.magnitude;
                if (!wasValid)
                {
                    direction = newDirection;
                    Distance = newDistance;
                }
            }
            fall = null;
        }
    }
}
