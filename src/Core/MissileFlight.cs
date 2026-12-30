using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace NOSim.Core
{
    /// <summary>
    /// The flight of an unguided rocket or bomb (RKT-8 and BMB-7), and the calculation of the point where it lands (RKT-11 and BMB-5).
    /// The calculation does the same steps as the flight of a missile in the game (Missile.FixedUpdate).
    /// The method for the terrain comes from the bomb sight of the game (PhysicalHUDBombingState).
    /// </summary>
    public sealed class MissileFlight
    {
        private const float FinTime = 0.25f;        // In this time, the fins remove most of the angle between the nose and the direction of flight.
        private const float SlowestFinSpeed = 30f;  // Below this speed the fins have no effect.
        public const float ClearOfAircraft = 20f; // Nearer weapons do not hit the launch aircraft. This is the original value of LaserSeeker.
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

        private static readonly Dictionary<WeaponInfo, MissileFlight> all = new Dictionary<WeaponInfo, MissileFlight>();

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

        public static MissileFlight Of(WeaponInfo info)
        {
            if (!all.TryGetValue(info, out MissileFlight flight)) all[info] = flight = new MissileFlight(info.weaponPrefab);
            return flight;
        }

        private MissileFlight(GameObject prefab)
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
            slowest = prefab.TryGetComponent(out LaserSeeker seeker) ? selfDestructAtSpeed(seeker) : 0f;
        }

        // The motor of a missile is a private type of the game. The compiler cannot examine these names.
        private const string MotorThrust = "thrust", MotorBurnTime = "burnTime", MotorFuel = "fuelMass";

        private static IEnumerable<Traverse> MotorsOf(Missile missile) =>
            ((Array)AccessTools.Field(typeof(Missile), nameof(motors)).GetValue(missile)).Cast<object>().Select(Traverse.Create);

        private static Motor[] ReadMotors(Missile missile) => MotorsOf(missile)
            .Select(motor => new Motor(motor.Field<float>(MotorThrust).Value, motor.Field<float>(MotorBurnTime).Value, motor.Field<float>(MotorFuel).Value)).ToArray();

        /// <summary>RKT-20: changes the data of all rockets of this type, before the first one launches.</summary>
        public static void ChangeRocket(GameObject prefab, float burnTime, float push, float drag, float slowestSpeed)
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

        /// <summary>BMB-17: changes the drag that the wings have when the nose points into the direction of flight.</summary>
        public static void ChangeDrag(GameObject prefab, float smallestDrag)
        {
            Missile missile = prefab.GetComponent<Missile>();
            Keyframe[] keys = dragCurve(missile).keys;
            keys[0].value = smallestDrag;
            dragCurve(missile) = new AnimationCurve(keys);
        }

        // ---- Forces, for the guidance of a weapon and for the range of a glide bomb ----

        public float Mass => startMass;

        private const float LargestAngle = 0.5f; // Radians
        private const int TableSize = 100;
        private float[] liftTable, dragTable; // The curves of the game need more time.
        private int strongest;
        private float bestGlideAngle;

        /// <summary>The angle with the largest lift.</summary>
        public float StrongestAngle
        {
            get
            {
                FillTables();
                return AngleOf(strongest);
            }
        }

        /// <summary>The angle with the most lift for its drag. With it, a weapon glides farthest.</summary>
        public float BestGlideAngle
        {
            get
            {
                FillTables();
                return bestGlideAngle;
            }
        }

        private static float AngleOf(float index) => index * LargestAngle / TableSize;

        private void FillTables()
        {
            if (liftTable != null) return;
            liftTable = new float[TableSize + 1];
            dragTable = new float[TableSize + 1];
            float best = 0f;
            for (int i = 0; i <= TableSize; i++)
            {
                liftTable[i] = lift.Evaluate(AngleOf(i));
                dragTable[i] = drag.Evaluate(AngleOf(i));
                if (liftTable[i] > liftTable[strongest]) strongest = i;
                if (liftTable[i] <= best * dragTable[i]) continue;
                best = liftTable[i] / dragTable[i];
                bestGlideAngle = AngleOf(i);
            }
        }

        private float Pressure(float speed, float altitude) =>
            GameAssets.i.airDensityAltitude.Evaluate(altitude / Units.MetersPerKilometer) * 0.5f * finArea * speed * speed;

        /// <summary>The lift and the drag in newtons, for an angle between the nose and the direction of flight in radians.</summary>
        public void Forces(float angle, float speed, float altitude, out float liftForce, out float dragForce)
        {
            FillTables();
            float pressure = Pressure(speed, altitude), index = Mathf.Clamp(angle / LargestAngle * TableSize, 0f, TableSize - 0.001f);
            int low = (int)index;
            liftForce = Mathf.Lerp(liftTable[low], liftTable[low + 1], index - low) * pressure;
            dragForce = Mathf.Lerp(dragTable[low], dragTable[low + 1], index - low) * pressure * SoundFactor(speed, altitude);
        }

        /// <summary>The smallest angle that gives this lift, or the strongest angle if that is not possible.</summary>
        public float AngleFor(float liftForce, float speed, float altitude)
        {
            FillTables();
            float wanted = liftForce / Mathf.Max(Pressure(speed, altitude), 0.001f);
            if (wanted >= liftTable[strongest]) return AngleOf(strongest);
            int low = 0, high = strongest;
            while (high - low > 1)
            {
                int middle = (low + high) / 2;
                if (liftTable[middle] < wanted) low = middle;
                else high = middle;
            }
            return AngleOf(low + Mathf.InverseLerp(liftTable[low], liftTable[high], wanted));
        }

        /// <summary>The fins turn the nose into the direction of flight, as on an arrow.</summary>
        public static Quaternion TurnToPath(Quaternion attitude, Vector3 velocity, float time)
        {
            if (velocity.sqrMagnitude < SlowestFinSpeed * SlowestFinSpeed) return attitude;
            Quaternion path = Quaternion.LookRotation(velocity, attitude * Vector3.up);
            return Quaternion.Slerp(attitude, path, PartOfTurn(time));
        }

        private static float PartOfTurn(float time) => 1f - Mathf.Exp(-time / FinTime);

        /// <summary>When a calculation stops.</summary>
        public struct Limits
        {
            public float Distance, Time;
            /// <summary>The game steps that one step of the calculation replaces. A bomb falls smoothly, so it does not need all of them.</summary>
            public int StepSize;
            /// <summary>The altitude of the target. The calculation then ignores the terrain. Null: the calculation looks for terrain and objects.</summary>
            public float? Altitude;
        }

        /// <summary>
        /// One calculation. It continues over many frames, because all steps in one frame can cause a stutter.
        /// The positions are relative to the start, because the game can move the origin of the world between two frames.
        /// </summary>
        public sealed class Fall
        {
            private readonly MissileFlight flight;
            private readonly Aircraft aircraft;
            private readonly GlobalPosition start;
            private readonly Limits limits;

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
            /// <summary>Until the impact, in seconds.</summary>
            public float Duration => time;
            public Vector3 EndVelocity => velocity;

            internal Fall(MissileFlight flight, Aircraft aircraft, Vector3 start, Quaternion attitude, Vector3 velocity, in Limits limits)
            {
                this.flight = flight;
                this.aircraft = aircraft;
                this.start = start.ToGlobalPosition();
                nose = attitude * Vector3.forward;
                this.velocity = velocity;
                this.limits = limits;
                weight = flight.startMass;
                fuel = flight.motors.Length > 0 ? flight.motors[0].Fuel : 0f;
            }

            /// <summary>Does some steps. Returns true when the calculation is complete.</summary>
            public bool Advance(int steps)
            {
                float step = Time.fixedDeltaTime * limits.StepSize;
                LevelInfo level = NetworkSceneSingleton<LevelInfo>.i;
                float turn = PartOfTurn(step);
                Vector3 origin = start.ToLocalPosition();
                for (int i = 0; i < steps; i++, time += step)
                {
                    Steps++;
                    if (time > limits.Time || !Move(level, step, turn)) return true;
                    if (limits.Altitude.HasValue)
                    {
                        if (!IsBelow(limits.Altitude.Value)) continue;
                        return true;
                    }
                    bool underSea = origin.y + position.y < Datum.LocalSeaY;
                    if (time < nextTerrain && !underSea) continue;
                    nextTerrain += TerrainInterval;
                    if (HitsSomething(origin, underSea) || position.magnitude > limits.Distance) return true;
                    chunkStart = position;
                }
                return false;
            }

            private bool IsBelow(float altitude)
            {
                float height = start.y + position.y - altitude;
                if (height > 0f || velocity.y >= 0f) return false;
                float late = height / velocity.y; // The last step went below the altitude.
                Impact = start + (position - velocity * late);
                time -= late;
                Hits = true;
                return true;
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
                Vector3 last = velocity;
                velocity += (force / weight + Physics.gravity) * step;
                velocity *= 1f - flight.damping * step;
                // The same place as after many small steps of the game
                position += last * step + (velocity - last) * ((step + Time.fixedDeltaTime) / 2f);
                return true;
            }

            /// <summary>The air changes slowly on the path of the rocket, so it is not necessary to do this in each step.</summary>
            private void ExamineAir(LevelInfo level, float speed)
            {
                airSteps = AirInterval / limits.StepSize - 1;
                GlobalPosition place = start + position;
                wind = level.GetWind(place);
                float angle = Vector3.Angle(nose, velocity - wind) * Mathf.Deg2Rad;
                float pressure = GameAssets.i.airDensityAltitude.Evaluate(place.y / Units.MetersPerKilometer) * 0.5f * flight.finArea;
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
                Hits = FastMath.InRange(origin, impact, limits.Distance);
                return true;
            }
        }

        public Fall Begin(Aircraft aircraft, in LaunchState launch, in Limits limits) =>
            new Fall(this, aircraft, launch.Position, launch.Attitude, launch.Velocity, limits);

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
                from += direction * ClearOfAircraft;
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
