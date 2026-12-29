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
        private const float TerrainInterval = 0.5f; // In this time, the path is almost a straight line.
        private const int MostObjectsInTheWay = 8;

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

            motors = ReadMotors(missile);

            lift = liftCurve(missile);
            drag = dragCurve(missile);
            startMass = mass(missile);
            finArea = missile.GetFinArea();

            soundDrag = supersonicDrag(missile);
            damping = prefab.GetComponent<Rigidbody>().linearDamping;
            slowest = selfDestructAtSpeed(prefab.GetComponent<LaserSeeker>());
        }

        /// <summary>The motor of a missile is a private type of the game.</summary>
        private static Motor[] ReadMotors(Missile missile)
        {
            const string thrust = "thrust", burnTime = "burnTime", fuelMass = "fuelMass";
            Array all = (Array)AccessTools.Field(typeof(Missile), nameof(motors)).GetValue(missile);
            return all.Cast<object>().Select(Traverse.Create)
                .Select(motor => new Motor(motor.Field<float>(thrust).Value, motor.Field<float>(burnTime).Value, motor.Field<float>(fuelMass).Value)).ToArray();
        }

        /// <summary>The fins turn the nose into the direction of flight, as on an arrow.</summary>
        internal static Quaternion TurnToPath(Quaternion attitude, Vector3 velocity, float time)
        {
            if (velocity.sqrMagnitude < SlowestFinSpeed * SlowestFinSpeed) return attitude;
            Quaternion path = Quaternion.LookRotation(velocity, attitude * Vector3.up);
            return Quaternion.Slerp(attitude, path, 1f - Mathf.Exp(-time / FinTime));
        }

        /// <summary>Returns false if the rocket does not hit something in the maximum distance.</summary>
        public bool FindImpact(Aircraft aircraft, Vector3 start, Quaternion attitude, Vector3 velocity, float maximumDistance, out Vector3 impact, out float time)
        {
            float step = Time.fixedDeltaTime;
            Vector3 position = start, chunkStart = start;
            LevelInfo level = NetworkSceneSingleton<LevelInfo>.i;
            float weight = startMass, fuel = motors.Length > 0 ? motors[0].Fuel : 0f, nextTerrain = TerrainInterval;
            int stage = 0;

            impact = default;

            for (time = 0f; time < LongestTime; time += step)
            {
                float altitude = position.GlobalY(), speed = velocity.magnitude;
                Vector3 force = Vector3.zero;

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
                        force = attitude * Vector3.forward * motors[stage].Thrust;
                    }
                }
                else if (speed < slowest) return false; // The rocket destroys itself.

                attitude = TurnToPath(attitude, velocity, step);
                Vector3 nose = attitude * Vector3.forward;

                // Air
                Vector3 air = velocity - level.GetWind(position.ToGlobalPosition());
                float angle = Vector3.Angle(nose, air) * Mathf.Deg2Rad;
                float pressure = GameAssets.i.airDensityAltitude.Evaluate(altitude / Core.Units.MetersPerKilometer) * air.sqrMagnitude * 0.5f * finArea;
                Vector3 side = Vector3.Cross(Vector3.Cross(nose, air), air).normalized;
                force -= air.normalized * (drag.Evaluate(angle) * pressure * SoundFactor(speed, altitude)) + side * (lift.Evaluate(angle) * pressure);

                // Movement
                velocity += (force / weight + Physics.gravity) * step;
                velocity *= 1f - damping * step;
                position += velocity * step;

                bool underSea = position.y < Datum.LocalSeaY;
                if (time < nextTerrain && !underSea) continue;
                nextTerrain += TerrainInterval;
                bool hit = HitsObject(aircraft, start, chunkStart, position, out impact);
                if (!hit && underSea)
                {
                    impact = Vector3.Lerp(chunkStart, position, Mathf.InverseLerp(chunkStart.y, position.y, Datum.LocalSeaY));
                    hit = true;
                }
                if (hit)
                {
                    time -= Vector3.Distance(impact, position) / Mathf.Max(velocity.magnitude, 1f);
                    return FastMath.InRange(start, impact, maximumDistance);
                }
                if (!FastMath.InRange(start, position, maximumDistance)) return false;
                chunkStart = position;
            }
            return false;
        }

        private float SoundFactor(float speed, float altitude)
        {
            if (soundDrag <= 0f) return 1f;
            float sound = LevelInfo.GetSpeedOfSound(altitude);
            if (speed > (1f + SoundWidth) * sound) return 1f + soundDrag;
            if (speed <= (1f - SoundWidth) * sound) return 1f;
            float near = (SoundWidth - Mathf.Min(Mathf.Abs((sound - speed) / sound), SoundWidth)) / SoundWidth;
            return 1f + near * near * near * (soundDrag + SoundPeak);
        }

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
                Unit unit = hit.collider.GetComponentInParent<Unit>();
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
