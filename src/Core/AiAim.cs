using UnityEngine;

namespace NOSim.Core
{
    /// <summary>CORE-46: AI pilots make errors when they aim unguided weapons, as a person does.</summary>
    public static class AiAim
    {
        private const float LeastSkill = 0.3f; // Without a limit, the error of a bad pilot has no end.

        /// <summary>A random error on the ground, in all directions.</summary>
        /// <param name="averageError">The average size in meters, for a pilot with full skill.</param>
        public static Vector3 RandomOffset(Aircraft aircraft, float averageError)
        {
            float distance = Mathf.Abs(RandomError(aircraft, averageError)), angle = Random.value * 2f * Mathf.PI;
            return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;
        }

        /// <summary>A random error with a normal distribution, in the unit of "averageError".</summary>
        /// <param name="averageError">The average size of the error of a pilot with full skill.</param>
        public static float RandomError(Aircraft aircraft, float averageError)
        {
            const float deviationOfAverage = 1.2533f; // Of a normal distribution
            float typicalError = averageError * deviationOfAverage;
            float size = Mathf.Sqrt(-2f * Mathf.Log(1f - Random.value * 0.999f));
            return size * Mathf.Cos(Random.value * 2f * Mathf.PI) * typicalError / Mathf.Max(aircraft.skill, LeastSkill);
        }
    }
}
