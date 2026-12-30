using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace NOSim.Rockets
{
    /// <summary>
    /// The fall of an unguided rocket (RKT-8), and the calculation of the point where it lands (RKT-11).
    /// The calculation does the same steps as the flight of a missile in the game (Missile.FixedUpdate).
    /// The method for the terrain comes from the bomb sight of the game (PhysicalHUDBombingState).
    /// </summary>
    public sealed class RocketFlight
    {
        private const float FinTime = 0.25f;        // In this time, the fins remove most of the angle between the nose and the direction of flight.
        private const float SlowestFinSpeed = 30f;  // Below this speed the fins have no effect.
        private const float LongestTime = 40f;
        private const float TerrainInterval = 0.25f; // In this time, the path is almost a straight line.
        private const int MostObjectsInTheWay = 8;
        private const int AirInterval = 5; // Steps

        // The original values of Missile.ApplyAero
        private const float SoundWidth = 0.1f, SoundPeak = 0.15f;

        private static readonly AccessTools.FieldRef<Missile, float> mass = AccessTools.FieldRefAccess<Missile, float>(nameof(mass));
        private static readonly AccessTools.FieldRef<Missile, float> supersonicDrag = AccessTools.FieldRefAccess<Missile, float>(nameof(supersonicDrag));
        private static readonly AccessTools.FieldRef<Missile, AnimationCurve> liftCurve = AccessTools.FieldRefAccess<Missile, AnimationCurve>(nameof(liftCurve));
        private static readonly AccessTools.FieldRef<Missile, AnimationCurve> dragCurve = AccessTools.FieldRefAccess<Missile, AnimationCurve>(nameof(dragCurve));
        private static readonly AccessTools.FieldRef<LaserSeeker, float> selfDestructAtSpeed = AccessTools.FieldRefAccess<LaserSeeker, float>(nameof(selfDestructAtSpeed));

        private static readonly Dictionary<WeaponInfo, RocketFlight> all = new Dictionary<WeaponInfo, RocketFlight>();

        private readonly struct Motor
        {
            public readonly float Thrust, BurnTime, Fuel;

            public Motor(float thrust, float burnTime, float fuel)
            {
                Thrust = thrust;
                BurnTime = burnTime;
                Fuel = fuel;
            }
        }

        private readonly Motor[] motors;
        private readonly AnimationCurve lift, drag;
        private readonly float startMass, finArea, soundDrag, damping, slowest;

        public static RocketFlight Of(WeaponInfo info)
        {
            if (!all.TryGetValue(info, out RocketFlight flight)) all[info] = flight = new RocketFlight(info.weaponPrefab);
            return flight;
        }

        private RocketFlight(GameObject prefab)
        {
            Missile missile = prefab.GetComponent<Missile>();
            UnitOf(missile); // The first search is slow.
            motors = ReadMotors(missile);
            lift = liftCurve(missile);
            drag = dragCurve(missile);
            startMass = mass(missile);
            finArea = missile.GetFinArea();
            soundDrag = supersonicDrag(missile);
            damping = prefab.GetComponent<Rigidbody>().linearDamping;
            slowest = selfDestructAtSpeed(prefab.GetComponent<LaserSeeker>());
        }

        // The motor of a missile is a private type of the game. The compiler cannot examine these names.
        private const string MotorThrust = "thrust", MotorBurnTime = "burnTime", MotorFuel = "fuelMass";

        private static IEnumerable<Traverse> MotorsOf(Missile missile) =>
            ((Array)AccessTools.Field(typeof(Missile), nameof(motors)).GetValue(missile)).Cast<object>().Select(Traverse.Create);

        private static Motor[] ReadMotors(Missile missile) => MotorsOf(missile)
            .Select(motor => new Motor(motor.Field<float>(MotorThrust).Value, motor.Field<float>(MotorBurnTime).Value, motor.Field<float>(MotorFuel).Value)).ToArray();

        /// <summary>RKT-20: changes the data of all rockets of this type, before the first one launches.</summary>
        internal static void ChangeRocket(GameObject prefab, float burnTime, float push, float drag, float slowestSpeed)
        {
            Missile missile = prefab.GetComponent<Missile>();
            // The motor burns in complete physics steps. Half a step less gives a clear number of steps.
            float steps = Mathf.Max(Mathf.Round(burnTime / Time.fixedDeltaTime), 1f);
            foreach (Traverse motor in MotorsOf(missile))
            {
                Traverse<float> thrust = motor.Field<float>(MotorThrust), time = motor.Field<float>(MotorBurnTime);
                thrust.Value *= push * time.Value / (steps * Time.fixedDeltaTime);
                time.Value = (steps - 0.5f) * Time.fixedDeltaTime;
            }
            AnimationCurve curve = dragCurve(missile);
            dragCurve(missile) = new AnimationCurve(Array.ConvertAll(curve.keys, key =>
                new Keyframe(key.time, key.value * drag, key.inTangent * drag, key.outTangent * drag, key.inWeight, key.outWeight) { weightedMode = key.weightedMode }));
            selfDestructAtSpeed(prefab.GetComponent<LaserSeeker>()) = slowestSpeed;
        }

        /// <summary>The fins turn the nose into the direction of flight, as on an arrow.</summary>
        internal static Quaternion TurnToPath(Quaternion attitude, Vector3 velocity, float time)
        {
            if (velocity.sqrMagnitude < SlowestFinSpeed * SlowestFinSpeed) return attitude;
            Quaternion path = Quaternion.LookRotation(velocity, attitude * Vector3.up);
            return Quaternion.Slerp(attitude, path, PartOfTurn(time));
        }

        private static float PartOfTurn(float time) => 1f - Mathf.Exp(-time / FinTime);

        /// <summary>
        /// One calculation. It continues over many frames, because all steps in one frame can cause a stutter.
        /// The positions are relative to the start, because the game can move the origin of the world between two frames.
        /// </summary>
        public sealed class Fall
        {
            private readonly RocketFlight flight;
            private readonly Aircraft aircraft;
            private readonly GlobalPosition start;
            private readonly float maximumDistance;

            private Vector3 position, chunkStart, velocity, nose;
            private Vector3 wind;
            private float dragFactor, liftFactor; // Force / square of the speed
            private int airSteps;
            private float time, weight, fuel, nextTerrain = TerrainInterval;
            private int stage;

            public int Steps { get; private set; }
            /// <summary>False if the rocket does not hit something in the maximum distance.</summary>
            public bool Hits { get; private set; }
            public GlobalPosition Impact { get; private set; }

            internal Fall(RocketFlight flight, Aircraft aircraft, Vector3 start, Quaternion attitude, Vector3 velocity, float maximumDistance)
            {
                this.flight = flight;
                this.aircraft = aircraft;
                this.start = start.ToGlobalPosition();
                nose = attitude * Vector3.forward;
                this.velocity = velocity;
                this.maximumDistance = maximumDistance;
                weight = flight.startMass;
                fuel = flight.motors.Length > 0 ? flight.motors[0].Fuel : 0f;
            }

            /// <summary>Does some steps. Returns true when the calculation is complete.</summary>
            public bool Advance(int steps)
            {
                float step = Time.fixedDeltaTime;
                LevelInfo level = NetworkSceneSingleton<LevelInfo>.i;
                float turn = PartOfTurn(step);
                Vector3 origin = start.ToLocalPosition();
                for (int i = 0; i < steps; i++, time += step)
                {
                    Steps++;
                    if (time > LongestTime || !Move(level, step, turn)) return true;
                    bool underSea = origin.y + position.y < Datum.LocalSeaY;
                    if (time < nextTerrain && !underSea) continue;
                    nextTerrain += TerrainInterval;
                    if (HitsSomething(origin, underSea) || position.magnitude > maximumDistance) return true;
                    chunkStart = position;
                }
                return false;
            }

            /// <summary>Returns false if the rocket destroys itself.</summary>
            private bool Move(LevelInfo level, float step, float turn)
            {
                float speed = velocity.magnitude;
                Vector3 force = Vector3.zero;
                Motor[] motors = flight.motors;
                if (stage < motors.Length)
                {
                    if (fuel <= 0f)
                    {
                        stage++;
                        if (stage < motors.Length) fuel = motors[stage].Fuel;
                    }
                    else
                    {
                        float burned = motors[stage].Fuel / motors[stage].BurnTime * step;
                        fuel -= burned;
                        weight -= burned;
                        force = nose * motors[stage].Thrust;
                        airSteps = 0; // The speed changes quickly.
                    }
                }
                else if (speed < flight.slowest) return false;

                // The same turn as TurnToPath. The roll has no effect on the path.
                if (speed >= SlowestFinSpeed) nose = Vector3.LerpUnclamped(nose, velocity / speed, turn).normalized;
                if (airSteps-- <= 0) ExamineAir(level, speed);
                Vector3 air = velocity - wind;
                force -= air * (air.magnitude * dragFactor) + Vector3.Cross(Vector3.Cross(nose, air), air).normalized * (air.sqrMagnitude * liftFactor);
                velocity += (force / weight + Physics.gravity) * step;
                velocity *= 1f - flight.damping * step;
                position += velocity * step;
                return true;
            }

            /// <summary>The air changes slowly on the path of the rocket, so it is not necessary to do this in each step.</summary>
            private void ExamineAir(LevelInfo level, float speed)
            {
                airSteps = AirInterval - 1;
                GlobalPosition place = start + position;
                wind = level.GetWind(place);
                float angle = Vector3.Angle(nose, velocity - wind) * Mathf.Deg2Rad;
                float pressure = GameAssets.i.airDensityAltitude.Evaluate(place.y / Core.Units.MetersPerKilometer) * 0.5f * flight.finArea;
                dragFactor = flight.drag.Evaluate(angle) * pressure * flight.SoundFactor(speed, place.y);
                liftFactor = flight.lift.Evaluate(angle) * pressure;
            }

            private bool HitsSomething(Vector3 origin, bool underSea)
            {
                Vector3 from = origin + chunkStart, to = origin + position;
                bool hit = HitsObject(aircraft, origin, from, to, out Vector3 impact);
                if (!hit && underSea)
                {
                    impact = Vector3.Lerp(from, to, Mathf.InverseLerp(from.y, to.y, Datum.LocalSeaY));
                    hit = true;
                }
                if (!hit) return false;
                Impact = impact.ToGlobalPosition();
                Hits = FastMath.InRange(origin, impact, maximumDistance);
                return true;
            }
        }

        public Fall Begin(Aircraft aircraft, Vector3 start, Quaternion attitude, Vector3 velocity, float maximumDistance) =>
            new Fall(this, aircraft, start, attitude, velocity, maximumDistance);

        private float SoundFactor(float speed, float altitude)
        {
            if (soundDrag <= 0f) return 1f;
            float sound = LevelInfo.GetSpeedOfSound(altitude);
            if (speed > (1f + SoundWidth) * sound) return 1f + soundDrag;
            if (speed <= (1f - SoundWidth) * sound) return 1f;
            float near = (SoundWidth - Mathf.Min(Mathf.Abs((sound - speed) / sound), SoundWidth)) / SoundWidth;
            return 1f + near * near * near * (soundDrag + SoundPeak);
        }

        private static Unit UnitOf(Component part) => part.GetComponentInParent<Unit>();

        /// <summary>The launch aircraft and other missiles are not obstacles.</summary>
        private static bool HitsObject(Aircraft aircraft, Vector3 start, Vector3 from, Vector3 to, out Vector3 impact)
        {
            Vector3 direction = (to - from).normalized;
            if (from == start)
            {
                // As in the game, only the terrain can stop a rocket that is near its launch aircraft.
                from += direction * RocketGuidance.ClearOfAircraft;
                if (Physics.Linecast(start, from, out RaycastHit terrain, PhysicsLayers.StaticsMask))
                {
                    impact = terrain.point;
                    return true;
                }
            }
            for (int i = 0; i < MostObjectsInTheWay && Physics.Linecast(from, to, out RaycastHit hit, PhysicsLayers.OnlySolid); i++)
            {
                Unit unit = UnitOf(hit.collider);
                if (unit == null || (unit != aircraft && !(unit is Missile)))
                {
                    impact = hit.point;
                    return true;
                }
                from = hit.point + direction;
                if (Vector3.Dot(to - from, direction) <= 0f) break;
            }
            impact = default;
            return false;
        }
    }
}
