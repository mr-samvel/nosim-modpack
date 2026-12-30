using UnityEngine;

namespace NOSim.Bombs
{
    /// <summary>The curve from level flight to the climb angle, at the start of a loft.</summary>
    internal readonly struct PullUp
    {
        private const float Load = 4f; // In g

        /// <summary>The climb angle at the end, in radians.</summary>
        internal readonly float Angle;
        /// <summary>Meters up and forward during the curve.</summary>
        internal readonly float Up, Forward;
        /// <summary>The speed at the end.</summary>
        internal readonly float Speed;

        internal PullUp(float speed)
        {
            float gravity = -Physics.gravity.y, radius = speed * speed / ((Load - 1f) * gravity);
            Angle = BombsPlugin.LoftAngle.Value * Mathf.Deg2Rad;
            Up = radius * (1f - Mathf.Cos(Angle));
            Forward = radius * Mathf.Sin(Angle);
            Speed = Mathf.Sqrt(Mathf.Max(speed * speed - 2f * gravity * Up, 1f));
        }
    }
}
