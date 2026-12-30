using NOSim.Core;
using UnityEngine;

namespace NOSim.Bombs
{
    /// <summary>How far a bomb without wings goes if the pilot starts a loft now.</summary>
    internal sealed class LoftFall
    {
        private const float Interval = 0.3f, LongestFall = 120f;
        private const int StepSize = 3, StepsPerFrame = 80;

        private MissileFlight.Fall fall;
        private GlobalPosition start;
        private float startTime = -1000f, forward;

        /// <summary>Meters on the ground from the start of the pull-up, or 0 before the first result.</summary>
        internal float Result { get; private set; }

        internal void Reset()
        {
            fall = null;
            Result = 0f;
        }

        internal void Update(Aircraft aircraft, LaunchRail rail, WeaponStation station, BombRules rules, float altitude)
        {
            if (fall == null && Time.timeSinceLevelLoad - startTime > Interval) Begin(aircraft, rail, station, rules, altitude);
            if (fall == null || !fall.Advance(StepsPerFrame)) return;
            if (fall.Hits)
            {
                Vector3 way = fall.Impact - start;
                way.y = 0f;
                Result = way.magnitude + forward;
            }
            fall = null;
        }

        private void Begin(Aircraft aircraft, LaunchRail rail, WeaponStation station, BombRules rules, float altitude)
        {
            startTime = Time.timeSinceLevelLoad;
            Vector3 path = aircraft.rb.linearVelocity;
            PullUp pull = new PullUp(path.magnitude);
            forward = pull.Forward;
            path.y = 0f;
            Vector3 direction = path.normalized * Mathf.Cos(pull.Angle) + Vector3.up * Mathf.Sin(pull.Angle);
            LaunchState launch = rail.Next(aircraft, station);
            launch.Position += Vector3.up * pull.Up;
            launch.Velocity = direction * pull.Speed;
            launch.Attitude = Quaternion.LookRotation(direction);
            start = launch.Position.ToGlobalPosition();
            fall = rules.Flight.Begin(aircraft, launch, new MissileFlight.Limits { Distance = float.MaxValue, Time = LongestFall, StepSize = StepSize, Altitude = altitude });
        }
    }
}
