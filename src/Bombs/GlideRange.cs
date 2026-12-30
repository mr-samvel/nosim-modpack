using NOSim.Core;
using UnityEngine;

namespace NOSim.Bombs
{
    /// <summary>
    /// How far a glide bomb flies if the aircraft drops it now (BMB-17), or after a pull-up (BMB-43).
    /// It uses the same rules as the flight of the bomb: level until the best glide angle, then this angle until the ground.
    /// </summary>
    internal sealed class GlideRange
    {
        private const float Step = 0.5f, LongestTime = 1500f, SlowestSpeed = 60f;
        private const int StepsPerFrame = 60;

        private MissileFlight flight;
        private float distance, height, speed, climb, time;
        private float end; // The altitude of the target
        private bool busy;

        /// <summary>Meters, or 0 before the first result.</summary>
        internal float Result { get; private set; }

        internal void Reset()
        {
            busy = false;
            Result = 0f;
        }

        /// <param name="afterPullUp">The aircraft pulls up first. The result includes the distance of the pull-up.</param>
        internal void Update(MissileFlight bomb, Aircraft aircraft, float targetAltitude, bool afterPullUp = false)
        {
            if (!busy)
            {
                flight = bomb;
                Vector3 velocity = aircraft.rb.linearVelocity;
                distance = time = 0f;
                height = aircraft.GlobalPosition().y;
                speed = Mathf.Max(velocity.magnitude, SlowestSpeed);
                climb = Mathf.Asin(Mathf.Clamp(velocity.y / speed, -1f, 1f));
                end = targetAltitude;
                if (afterPullUp)
                {
                    PullUp pull = new PullUp(speed);
                    distance = pull.Forward;
                    height += pull.Up;
                    speed = Mathf.Max(pull.Speed, SlowestSpeed);
                    climb = pull.Angle;
                }
                busy = true;
            }
            for (int i = 0; i < StepsPerFrame; i++)
            {
                if (Move()) continue;
                busy = false;
                Result = distance;
                return;
            }
        }

        /// <summary>Returns false at the end.</summary>
        private bool Move()
        {
            if (height <= end || time > LongestTime || speed < SlowestSpeed) return false;
            float gravity = -Physics.gravity.y, weight = flight.Mass * gravity * Mathf.Cos(climb), lift = 0f, drag;
            if (climb > 0f) flight.Forces(0f, speed, height, out _, out drag); // In a climb, the bomb uses no lift.
            else flight.Forces(Mathf.Min(flight.AngleFor(weight, speed, height), flight.BestGlideAngle), speed, height, out lift, out drag);
            speed += (-drag / flight.Mass - gravity * Mathf.Sin(climb)) * Step;
            climb += (lift - weight) / (flight.Mass * speed) * Step;
            distance += speed * Mathf.Cos(climb) * Step;
            height += speed * Mathf.Sin(climb) * Step;
            time += Step;
            return true;
        }
    }
}
