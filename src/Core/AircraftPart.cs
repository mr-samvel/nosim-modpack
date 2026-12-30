using UnityEngine;

namespace NOSim.Core
{
    /// <summary>A part of our code that each aircraft has one time, for example the drop computer. It is made at its first use.</summary>
    public abstract class AircraftPart : MonoBehaviour
    {
        public Aircraft Aircraft { get; private set; }

        /// <summary>The lock and the trigger of the same aircraft.</summary>
        protected SimAircraft Sim { get; private set; }

        protected static T Of<T>(Aircraft aircraft) where T : AircraftPart
        {
            if (aircraft.TryGetComponent(out T part)) return part;
            part = aircraft.gameObject.AddComponent<T>();
            part.Aircraft = aircraft;
            part.Sim = part as SimAircraft ?? SimAircraft.Get(aircraft);
            return part;
        }
    }
}
