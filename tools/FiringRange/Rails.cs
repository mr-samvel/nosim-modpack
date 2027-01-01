using System.Linq;
using UnityEngine;

namespace NOSim.FiringRange
{
    /// <summary>Moves an aircraft on an exact path, so that all munitions launch in the same conditions. It replaces the pilot.</summary>
    internal sealed class Rails : MonoBehaviour
    {
        private const float NormalTurnRate = 0.12f; // Radians per second. This is a turn of 2.5 g at 700 km/h.
        private const float Stiffness = 4f;        // How fast the aircraft corrects its attitude
        private const float Braking = 5f;          // Meters per second, each second
        private const float CruiseThrottle = 0.6f;

        private Aircraft aircraft;
        private float speed, targetSpeed;

        private PilotBaseState[] states;

        internal float Throttle = CruiseThrottle;
        internal Vector3 Heading;
        internal float TurnRate = NormalTurnRate;

        internal static Rails Attach(Aircraft aircraft, Vector3 heading, float speed)
        {
            PilotBaseState[] states = aircraft.pilots.Select(p => p.currentState).ToArray();
            foreach (Pilot pilot in aircraft.pilots)
            {
                pilot.SwitchState(null); // The AI must not fly and must not launch.
                pilot.enabled = false;
            }
            Rails rails = aircraft.gameObject.AddComponent<Rails>();
            rails.aircraft = aircraft;
            rails.states = states;
            rails.Heading = heading;
            rails.speed = rails.targetSpeed = speed;
            return rails;
        }

        internal void Hover() => targetSpeed = 0f;

        /// <summary>From this moment, the AI pilot flies the aircraft.</summary>
        internal void GiveControlToPilot()
        {
            for (int i = 0; i < states.Length; i++)
            {
                aircraft.pilots[i].enabled = true;
                aircraft.pilots[i].SwitchState(states[i]);
            }
            Destroy(this);
        }

        private void FixedUpdate()
        {
            if (aircraft == null || aircraft.disabled)
            {
                Destroy(this);
                return;
            }
            aircraft.GetInputs().throttle = Throttle;
            speed = Mathf.MoveTowards(speed, targetSpeed, Braking * Time.fixedDeltaTime);
            Transform body = aircraft.transform;
            (Quaternion.LookRotation(Heading) * Quaternion.Inverse(body.rotation)).ToAngleAxis(out float angle, out Vector3 axis);
            if (angle > 180f) angle -= 360f;
            Vector3 turn = float.IsInfinity(axis.x) ? Vector3.zero : Vector3.ClampMagnitude(axis * (angle * Mathf.Deg2Rad * Stiffness), TurnRate);
            Vector3 velocity = body.forward * speed;
            Move(aircraft.rb, body.position, velocity, turn);
            foreach (UnitPart part in aircraft.partLookup)
                if (part != null && !part.IsDetached() && part.rb != null && part.rb != aircraft.rb) Move(part.rb, body.position, velocity, turn);
        }

        private static void Move(Rigidbody part, Vector3 center, Vector3 velocity, Vector3 turn)
        {
            part.angularVelocity = turn;
            part.linearVelocity = velocity + Vector3.Cross(turn, part.worldCenterOfMass - center);
        }
    }
}
