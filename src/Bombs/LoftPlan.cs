using NOSim.Core;
using UnityEngine;

namespace NOSim.Bombs
{
    /// <summary>BMB-34: tells the player when to pull up, so that the bomb reaches the target from far away.</summary>
    internal sealed class LoftPlan
    {
        internal enum LoftState
        {
            None,
            /// <summary>The pull-up starts in some seconds.</summary>
            Ready,
            Pull,
            /// <summary>The climb angle is correct.</summary>
            InGate
        }

        private const float Load = 4f; // The pull-up, in g
        private const float Interval = 0.3f, LongestFall = 120f;
        private const int StepSize = 3, StepsPerFrame = 80;
        private const float Warning = 2f;  // Seconds before the pull-up
        private const float Patience = 5f; // Seconds. If the pilot does not pull up, the cues go away.
        private const float ClimbStarted = 5f, GateSize = 4f; // Degrees
        private const float SmallestGain = 1.5f; // Loft range / level range. At high altitude, a loft has no advantage.

        private MissileFlight.Fall fall;
        private GlobalPosition fallStart;
        private float startTime = -1000f, range, pullDistance, nextPullDistance;
        private float pullStart = -1f;
        private bool ignored;

        internal LoftState State { get; private set; }
        /// <summary>Seconds until the pull-up.</summary>
        internal float Seconds { get; private set; }

        internal void Reset()
        {
            State = LoftState.None;
            fall = null;
            range = 0f;
            pullStart = -1f;
            ignored = false;
        }

        internal void Update(Aircraft aircraft, LaunchRail rail, WeaponStation station, BombRules rules, DropComputer computer)
        {
            if (!computer.TryGetNext(out DropComputer.Aim aim) || !computer.HasSolution)
            {
                State = LoftState.None;
                pullStart = -1f;
                return;
            }
            Vector3 velocity = aircraft.rb.linearVelocity;
            float speed = Mathf.Max(velocity.magnitude, 1f), climb = Mathf.Asin(Mathf.Clamp(velocity.y / speed, -1f, 1f)) * Mathf.Rad2Deg;
            if (pullStart >= 0f)
            {
                ContinuePull(climb, computer.TimeToDrop(aim));
                return;
            }
            Calculate(aircraft, rail, station, rules, aim, speed);
            Vector3 way = aim.Place - aircraft.GlobalPosition();
            Seconds = (Vector3.Dot(way, computer.Path) - range - pullDistance) / speed;
            if (Seconds > Warning * 2f) ignored = false; // A new pass

            bool useful = range > computer.ReachNow.magnitude * SmallestGain && aim.InReach && Mathf.Abs(climb) < ClimbStarted * 2f;
            LoftState last = State;
            State = LoftState.None;
            if (!useful || ignored || Seconds > Warning) return;
            if (Seconds > 0f) State = LoftState.Ready;
            else if (last != LoftState.Ready) ignored = true; // The pilot selected the target too late for a loft.
            else
            {
                pullStart = Time.timeSinceLevelLoad;
                State = LoftState.Pull;
            }
        }

        private void ContinuePull(float climb, float timeToDrop)
        {
            const float after = -0.5f;
            bool waitsTooLong = Time.timeSinceLevelLoad - pullStart > Patience && climb < ClimbStarted;
            if (waitsTooLong || timeToDrop < after)
            {
                ignored = true;
                pullStart = -1f;
                State = LoftState.None;
                return;
            }
            State = climb > BombsPlugin.LoftAngle.Value - GateSize ? LoftState.InGate : LoftState.Pull;
        }

        /// <summary>The flight of a bomb that drops at the end of the pull-up.</summary>
        private void Calculate(Aircraft aircraft, LaunchRail rail, WeaponStation station, BombRules rules, in DropComputer.Aim aim, float speed)
        {
            if (fall == null && Time.timeSinceLevelLoad - startTime > Interval)
            {
                startTime = Time.timeSinceLevelLoad;
                float gravity = -Physics.gravity.y, angle = BombsPlugin.LoftAngle.Value * Mathf.Deg2Rad, radius = speed * speed / ((Load - 1f) * gravity);
                float up = radius * (1f - Mathf.Cos(angle));
                nextPullDistance = radius * Mathf.Sin(angle);
                Vector3 path = aircraft.rb.linearVelocity;
                path.y = 0f;
                Vector3 direction = path.normalized * Mathf.Cos(angle) + Vector3.up * Mathf.Sin(angle);
                LaunchState launch = rail.Next(aircraft, station);
                launch.Position += Vector3.up * up;
                launch.Velocity = direction * Mathf.Sqrt(Mathf.Max(speed * speed - 2f * gravity * up, 1f));
                launch.Attitude = Quaternion.LookRotation(direction);
                fallStart = launch.Position.ToGlobalPosition();
                fall = rules.Flight.Begin(aircraft, launch, new MissileFlight.Limits { Distance = float.MaxValue, Time = LongestFall, StepSize = StepSize, Altitude = aim.Place.y + rules.Airburst });
            }
            if (fall == null || !fall.Advance(StepsPerFrame)) return;
            if (fall.Hits)
            {
                Vector3 way = fall.Impact - fallStart;
                way.y = 0f;
                range = way.magnitude;
                pullDistance = nextPullDistance;
            }
            fall = null;
        }
    }
}
