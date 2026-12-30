using UnityEngine;

namespace NOSim.Core
{
    /// <summary>
    /// The point where an unguided rocket or bomb lands if the aircraft launches it now (RKT-11 and BMB-1).
    /// We keep it relative to the aircraft. Thus it does not stay behind when the aircraft turns between two calculations.
    /// </summary>
    public sealed class ImpactPoint
    {
        private const float Interval = 0.1f; // We spread the steps of one calculation over this time.
        private const int UsualSteps = 300;  // A flight of 5 seconds. A short calculation must not make the next one slow.
        private const int MostSteps = 40;    // For each frame. With few frames per second, the calculation takes more time, but it does not make them slower.
        private const float Smoothing = 12f; // A larger value follows the calculation more quickly.

        // A result is some tenths of a second old when the HUD shows it, and the impact point moves up while the aircraft flies nearer.
        // Without a correction, the rockets land beyond the sight, and most of all in a shallow dive. Thus we continue the last movement.
        private const float NewRate = 0.5f; // The part of the last movement in the average
        private const float LargestRate = 0.03f, LargestDistanceRate = 800f; // For each second. A faster movement is a jump, for example from a hill to the ground behind it.

        private const float RocketTime = 40f;

        private readonly LaunchRail rail = new LaunchRail();
        private WeaponStation station;

        private MissileFlight.Fall fall;
        private int steps = UsualSteps; // Of the last calculation
        private float lastStart = -1000f;
        private GlobalPosition startPosition;
        private Quaternion startAttitude;
        private Vector3 newDirection, direction, directionRate;
        private float newDistance, distanceRate, resultTime;

        /// <summary>False if the rocket does not land in the maximum launch range (RKT-14).</summary>
        public bool Valid { get; private set; }
        /// <summary>The last calculation is complete, and the rocket flies too far.</summary>
        public bool TooFar { get; private set; }
        public float Distance { get; private set; }
        /// <summary>The time of flight until the impact, in seconds.</summary>
        public float Duration { get; private set; }
        /// <summary>The speed at the impact.</summary>
        public Vector3 EndVelocity { get; private set; }

        /// <summary>Null: the maximum launch range of the weapon, for rockets.</summary>
        public MissileFlight.Limits? Limits { get; set; }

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
            float age = Time.timeSinceLevelLoad - resultTime + 1f / Smoothing; // The smoothing also has a delay.
            direction = Vector3.Slerp(direction, (newDirection + directionRate * age).normalized, part);
            Distance = Mathf.Lerp(Distance, newDistance + distanceRate * age, part);
        }

        private void Begin(Aircraft aircraft)
        {
            lastStart = Time.timeSinceLevelLoad;
            Transform frame = aircraft.transform;
            startPosition = frame.position.ToGlobalPosition();
            startAttitude = frame.rotation;
            fall = MissileFlight.Of(station.WeaponInfo).Begin(aircraft, rail.Next(aircraft, station), Limits ?? new MissileFlight.Limits
            {
                Distance = station.WeaponInfo.targetRequirements.maxRange, Time = RocketTime, StepSize = 1
            });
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
                Vector3 lastDirection = newDirection;
                float lastDistance = newDistance, time = lastStart - resultTime;
                newDirection = Quaternion.Inverse(startAttitude) * way.normalized;
                newDistance = way.magnitude;
                Duration = fall.Duration;
                EndVelocity = fall.EndVelocity;
                resultTime = lastStart;
                if (wasValid) FindRates((newDirection - lastDirection) / time, (newDistance - lastDistance) / time);
                else
                {
                    direction = newDirection;
                    Distance = newDistance;
                    directionRate = Vector3.zero;
                    distanceRate = 0f;
                }
            }
            fall = null;
        }

        private void FindRates(Vector3 newRate, float newDistanceRate)
        {
            bool jump = newRate.magnitude > LargestRate || Mathf.Abs(newDistanceRate) > LargestDistanceRate;
            directionRate = jump ? Vector3.zero : Vector3.Lerp(directionRate, newRate, NewRate);
            distanceRate = jump ? 0f : Mathf.Lerp(distanceRate, newDistanceRate, NewRate);
        }
    }
}
