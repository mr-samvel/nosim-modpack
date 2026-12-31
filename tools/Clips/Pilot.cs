using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace NOSim.Clips
{
    /// <summary>Flies the aircraft of the player and presses its real trigger.</summary>
    internal sealed class Pilot : MonoBehaviour
    {
        private const float AimDistance = 3000f;              // Meters from the aircraft to the point that the autopilot flies to
        private const float HeightGain = 0.0008f, SteepestCorrection = 0.12f;
        private const float UsualBank = 50f, HardBank = 65f;  // Degrees
        private const float UsualLead = 8f, HardLead = 10f;   // Degrees between the path and the new course. A larger value gives a harder turn.
        private const float ClimbLoad = 3f;                   // The pull-up, in g
        private const float FineAim = 4f, FineAimGain = 1.2f, LargestTrim = 5f; // Degrees, and how quickly the pilot removes the last error
        private const float OrbitGain = 0.05f, OrbitCorrection = 60f;           // Degrees for each meter, and degrees
        private const float CruiseThrottle = 0.75f, ThrottleGain = 0.02f;
        private const float Wander = 0.6f, WanderSpeed = 0.35f; // Degrees, and changes for each second: a hand does not hold a course exactly.
        private const float Aligned = 3f, ExpectedDrop = 0.08f, RollInLead = 16f, AimBeyond = 0.17f; // Degrees, and the part of the distance that the pilot aims above the target during the roll-in
        private const float NearTeammate = 15000f, Battle = 20000f; // Meters. The map has more units, far from the clip.
        private const float LogInterval = 1f;
        private const float WidestLook = 125f, ForwardLook = 35f, LowestForward = -16f, LowestSide = -26f; // Degrees: what the pilot can see out of the cockpit
        private const float LookTime = 4f, CheckTime = 1.6f; // Seconds: at the target, then forward to the instruments

        private static readonly AccessTools.FieldRef<CameraCockpitState, float> panView = AccessTools.FieldRefAccess<CameraCockpitState, float>(nameof(panView));
        private static readonly AccessTools.FieldRef<CameraCockpitState, float> tiltView = AccessTools.FieldRefAccess<CameraCockpitState, float>(nameof(tiltView));

        private static Pilot current;
        private Aircraft aircraft;
        private Sight sight;
        private Func<Vector3> course; // The direction for the nose
        private float speed, height, climb, nextLog;
        private float bank = UsualBank;
        private bool aimsNose; // If not, the pilot steers the flight path.
        private Unit aimedAt;
        private readonly List<Missile> weapons = new List<Missile>();

        internal bool HasMod { get; private set; }
        internal bool Trigger { get; set; }
        internal int Launched { get; private set; }
        /// <summary>The part of the clip that runs now.</summary>
        internal int Part { get; set; }
        internal IEnumerable<Missile> InFlight => weapons.Where(w => w != null && !w.disabled);
        /// <summary>Degrees between the sight and the target, for AimAt.</summary>
        internal float AimError { get; private set; } = float.MaxValue;

        internal static Pilot Take(Aircraft aircraft, bool hasMod)
        {
            current = Make(aircraft);
            current.HasMod = hasMod;
            current.sight = hasMod ? MakeModSight() : new BaseSight();
            return current;
        }

        /// <summary>A teammate. It replaces the AI pilot, so the teammate does only what the clip needs.</summary>
        internal static Pilot TakeTeammate(Aircraft aircraft)
        {
            foreach (global::Pilot ai in aircraft.pilots) ai.SwitchState(null);
            return Make(aircraft);
        }

        private static Pilot Make(Aircraft aircraft)
        {
            Pilot pilot = aircraft.gameObject.AddComponent<Pilot>();
            pilot.aircraft = aircraft;
            pilot.speed = aircraft.speed;
            aircraft.onRegisterMissile += pilot.Count;
            return pilot;
        }

        /// <summary>The keys of the mod: they select the next target in a direction on the screen.</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal void PressTargetKey(Vector2 direction) => ModKeys.Select(direction);

        internal Aircraft FindTeammate() => UnitRegistry.allAircraft.FirstOrDefault(a => a != null && a != aircraft && !a.disabled && a.NetworkHQ == aircraft.NetworkHQ && a.Player == null
            && (a.transform.position - aircraft.transform.position).magnitude < NearTeammate);

        /// <summary>A separate function: the base game must not load Core.</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static Sight MakeModSight() => new ModSight();

        // ---- Work of the pilot ----

        internal List<Unit> Enemies(string type) => UnitRegistry.allUnits
            .Where(u => u != null && !u.disabled && u.definition.unitName == type && u.NetworkHQ != aircraft.NetworkHQ && DistanceTo(u) < Battle)
            .OrderBy(DistanceTo).ToList();

        internal Vector3 Middle(ICollection<Unit> units) => units.Aggregate(Vector3.zero, (sum, u) => sum + u.transform.position) / units.Count;

        internal float DistanceTo(Unit unit) => (unit.transform.position - aircraft.transform.position).magnitude;

        /// <summary>The first selected target, or null.</summary>
        internal Unit Selected => aircraft.weaponManager.GetTargetList().FirstOrDefault(u => u != null && !u.disabled);

        internal void Select(params Unit[] units)
        {
            aircraft.weaponManager.GetTargetList().Clear();
            foreach (Unit unit in units) aircraft.weaponManager.AddTargetList(unit);
            aircraft.weaponManager.TargetListChanged();
        }

        /// <summary>Holds the trigger for some seconds.</summary>
        internal IEnumerator Press(float seconds)
        {
            Trigger = true;
            yield return new WaitForSeconds(seconds);
            Trigger = false;
            const float release = 0.8f; // A weapon needs some time to leave the aircraft. The pilot keeps the course until then.
            yield return new WaitForSeconds(release);
        }

        /// <summary>The HUD of the mod tells the pilot to pull up.</summary>
        internal bool LoftStarts => ModLoft.IsPulling(aircraft);

        /// <summary>True if the HUD shows this text. Only full words count: LOCK is not LOCKING.</summary>
        internal bool HudShows(string text) => FindObjectsByType<TextMeshPro>(FindObjectsSortMode.None).Any(t => t.enabled && Regex.IsMatch(t.text, $@"\b{text}\b"));

        /// <summary>The same calculation as in the original sight for a level drop.</summary>
        internal float TimeToDrop(Vector3 target)
        {
            Vector3 way = target - aircraft.transform.position, velocity = aircraft.rb.linearVelocity;
            return Flat(way).magnitude / Flat(velocity).magnitude - Kinematics.FallTime(-way.y, velocity.y);
        }

        internal IEnumerator WaitForWeapons(float longest)
        {
            float end = Time.time + longest;
            while (InFlight.Any() && Time.time < end) yield return null;
        }

        // ---- View ----

        /// <summary>The pilot turns the head to this unit when it is in view, and frequently looks forward.</summary>
        internal Unit LooksAt
        {
            private get => looksAt;
            set
            {
                looksAt = value;
                lookStart = Time.time;
            }
        }

        private Unit looksAt;
        private float lookStart;

        private void TurnHead()
        {
            Vector2 look = Vector2.zero;
            if (LooksAt != null && Mathf.Repeat(Time.time - lookStart, LookTime + CheckTime) < LookTime)
            {
                Vector3 way = aircraft.transform.InverseTransformPoint(LooksAt.transform.position).normalized;
                float side = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, up = Mathf.Asin(way.y) * Mathf.Rad2Deg;
                if (Mathf.Abs(side) < WidestLook && up > (Mathf.Abs(side) < ForwardLook ? LowestForward : LowestSide)) look = new Vector2(side, -up);
            }
            CameraCockpitState view = SceneSingleton<CameraStateManager>.i.cockpitState;
            panView(view) = look.x;
            tiltView(view) = look.y;
        }

        // ---- Course ----

        private void Steer(Func<Vector3> newCourse, bool aim = false, float largestBank = UsualBank)
        {
            course = newCourse;
            aimsNose = aim;
            bank = largestBank;
        }

        private Vector3 Heading => Flat(aircraft.rb.linearVelocity).normalized;

        /// <summary>A direction on the map, at the height that the pilot holds.</summary>
        private Vector3 Level(Vector3 way) => Quaternion.Euler(0f, Drift(0f), 0f) * Vector3.RotateTowards(Heading, Flat(way).normalized, UsualLead * Mathf.Deg2Rad, 0f)
            + Vector3.up * (Mathf.Clamp((height - aircraft.GlobalPosition().y) * HeightGain, -SteepestCorrection, SteepestCorrection) + Drift(100f) * Mathf.Deg2Rad);

        private static float Drift(float row) => (Mathf.PerlinNoise(Time.time * WanderSpeed, row) - 0.5f) * 2f * Wander;

        internal void HoldCourse()
        {
            height = aircraft.GlobalPosition().y;
            Vector3 heading = Heading;
            Steer(() => Level(heading));
        }

        /// <summary>Flies to the unit at the same height. After it, the aircraft continues straight on.</summary>
        internal void FlyLevel(Vector3 to)
        {
            GlobalPosition place = to.ToGlobalPosition();
            height = aircraft.GlobalPosition().y;
            Vector3 last = Heading;
            Steer(() =>
            {
                Vector3 way = Flat(place.ToLocalPosition() - aircraft.transform.position);
                if (way.magnitude > aircraft.speed * 3f && Vector3.Dot(way, Heading) > 0f) last = way;
                return Level(last);
            });
        }

        /// <summary>First turns the flight path to the unit. Then holds the sight of the weapon on it: small corrections with the wings almost level.</summary>
        internal void AimAt(Unit unit)
        {
            Quaternion trim = Quaternion.identity;
            bool aligned = false;
            aimedAt = unit;
            Steer(() =>
            {
                Vector3 way = (unit.transform.position - aircraft.transform.position).normalized;
                aligned |= Mathf.Abs(Vector3.SignedAngle(Heading, Flat(way), Vector3.up)) < Aligned;
                aimsNose = aligned;
                if (!aligned) return Vector3.RotateTowards(aircraft.rb.linearVelocity.normalized, (way + Vector3.up * ExpectedDrop).normalized, RollInLead * Mathf.Deg2Rad, 0f);
                if (!sight.TryGetDirection(aircraft, out Vector3 impact)) return way;
                Quaternion error = Quaternion.FromToRotation(impact, way);
                AimError = Quaternion.Angle(error, Quaternion.identity);
                if (sight.FollowsPath)
                {
                    // This sight has a delay, so the pilot does not follow it. The pilot holds a steady dive to a point beyond the target, and the sight moves up to the target.
                    aimsNose = false;
                    AimError = Mathf.Max(Slope(way) - Slope(impact), 0f);
                    return Flat(way).normalized * way.magnitude + Vector3.up * (way.y + AimBeyond);
                }
                if (AimError < FineAim) trim = Quaternion.RotateTowards(Quaternion.identity, Quaternion.Slerp(Quaternion.identity, error, Time.fixedDeltaTime * FineAimGain) * trim, LargestTrim);
                return trim * error * aircraft.transform.forward;
            }, false, HardBank);
        }

        /// <summary>Flies level past the target at one side, then rolls in when the target is far enough below.</summary>
        internal IEnumerator RollIn(Unit unit, float side, float depression)
        {
            Vector3 way = Flat(unit.transform.position - aircraft.transform.position);
            FlyLevel(unit.transform.position + Vector3.Cross(Vector3.up, way.normalized) * side);
            yield return new WaitUntil(() =>
            {
                Vector3 now = unit.transform.position - aircraft.transform.position;
                return -now.y > Flat(now).magnitude * Mathf.Tan(depression * Mathf.Deg2Rad);
            });
            AimAt(unit);
        }

        /// <summary>Points the nose at the unit, for guided weapons.</summary>
        internal void PointAt(Unit unit) => Steer(() => (unit.transform.position - aircraft.transform.position).normalized, true);

        internal void Climb(Unit unit, float degrees)
        {
            climb = 0f;
            aimedAt = unit;
            Steer(() =>
            {
                climb = Mathf.Min(climb + ClimbLoad * Physics.gravity.magnitude / aircraft.speed * Mathf.Rad2Deg * Time.fixedDeltaTime, degrees);
                return Flat(unit.transform.position - aircraft.transform.position).normalized + Vector3.up * Mathf.Tan(climb * Mathf.Deg2Rad);
            });
        }

        /// <summary>Turns to a side and climbs or descends, as after an attack.</summary>
        /// <param name="slope">Height / distance</param>
        internal void Break(float degrees, float slope)
        {
            Vector3 goal = Quaternion.Euler(0f, degrees, 0f) * Heading;
            Steer(() => Vector3.RotateTowards(Heading, goal, HardLead * Mathf.Deg2Rad, 0f) + Vector3.up * slope, false, HardBank);
        }

        /// <summary>Turns away from the unit only so far that the pilot still sees it at the side.</summary>
        /// <param name="degrees">Positive: the unit is at the left.</param>
        /// <param name="climb">Meters</param>
        internal void KeepInView(Unit unit, float degrees, float climb = 0f)
        {
            height = aircraft.GlobalPosition().y + climb;
            GlobalPosition place = unit.GlobalPosition(); // The unit can be destroyed.
            Steer(() => Level(Quaternion.Euler(0f, degrees, 0f) * Flat(place.ToLocalPosition() - aircraft.transform.position)));
        }

        /// <summary>Flies around the unit, with the unit at the left or at the right side.</summary>
        internal void Orbit(Unit unit, float radius, bool left)
        {
            height = aircraft.GlobalPosition().y;
            GlobalPosition center = unit.GlobalPosition(); // The unit can be destroyed.
            Steer(() =>
            {
                Vector3 way = Flat(center.ToLocalPosition() - aircraft.transform.position);
                float side = left ? 90f : -90f, correction = Mathf.Clamp((way.magnitude - radius) * OrbitGain, -OrbitCorrection, OrbitCorrection);
                return Level(Quaternion.Euler(0f, side - Mathf.Sign(side) * correction, 0f) * way);
            });
        }

        /// <summary>Degrees above the horizon</summary>
        private static float Slope(Vector3 way) => Mathf.Asin(way.normalized.y) * Mathf.Rad2Deg;

        private static Vector3 Flat(Vector3 way) => Vector3.ProjectOnPlane(way, Vector3.up);

        // ---- Aircraft ----

        private void Count(Missile weapon)
        {
            Launched++;
            weapons.Add(weapon);
            Vector3 heading = Heading;
            if (aimedAt != null) weapon.onDisableUnit += w => Report(w, heading);
        }

        /// <summary>Shows in the log if the pilot aims correctly.</summary>
        private void Report(Unit weapon, Vector3 forward)
        {
            Vector3 miss = Flat(weapon.transform.position - aimedAt.transform.position);
            Debug.Log($"{nameof(Pilot)}: impact {Vector3.Dot(miss, forward):0} m too far, {Vector3.Dot(miss, Vector3.Cross(Vector3.up, forward)):0} m to the right");
        }

        private void Update()
        {
            if (this != current) return;
            sight.Update(aircraft);
            TurnHead();
            if (Trigger) aircraft.weaponManager.Fire();
        }

        private void FixedUpdate()
        {
            if (this != current && course != null && !aircraft.disabled) Fly(); // For the player, the game calls it.
        }

        /// <summary>The autopilot of the game moves the stick. The aircraft flies with its usual flight model.</summary>
        private void Fly()
        {
            aircraft.GetInputs().throttle = Mathf.Clamp01(CruiseThrottle + (speed - aircraft.speed) * ThrottleGain);
            Vector3 way = course().normalized;
            aircraft.autopilot.AutoAim(aircraft.GlobalPosition() + way * AimDistance, !aimsNose, aimsNose, false, 1f, bank, false, 0f, Vector3.zero);
            if (this != current || Time.time < nextLog) return;
            nextLog = Time.time + LogInterval;
            Transform body = aircraft.transform;
            Debug.Log($"{nameof(Pilot)}: flight {Time.timeSinceLevelLoad:0} s, bank {Vector3.SignedAngle(Vector3.ProjectOnPlane(Vector3.up, body.forward), body.up, -body.forward):0}, climb {Mathf.Asin(aircraft.rb.linearVelocity.normalized.y) * Mathf.Rad2Deg:0}, {aircraft.gForce:0.0} g, {aircraft.speed:0} m/s, height {aircraft.radarAlt:0}, off {Vector3.Angle(way, aimsNose ? body.forward : aircraft.rb.linearVelocity):0.0}, sight {(AimError < 99f ? AimError : 0f):0.0}");
        }

        [HarmonyPatch(typeof(PilotPlayerState), nameof(PilotPlayerState.FixedUpdateState))]
        private static class Stick
        {
            private static bool Prefix(global::Pilot pilot)
            {
                if (current == null || current.course == null || pilot.aircraft != current.aircraft) return true;
                current.Fly();
                return false;
            }
        }

        [HarmonyPatch(typeof(PilotPlayerState), PrivateMethod)]
        private static class Throttle
        {
            private const string PrivateMethod = "PlayerThrottleAxis1Controls"; // The compiler cannot examine this name.

            private static bool Prefix() => current == null || current.course == null;
        }

        [HarmonyPatch(typeof(Rewired.Player), nameof(Rewired.Player.GetButton), typeof(string))]
        private static class Button
        {
            private const string Fire = "Fire"; // The name of the action in the game

            private static bool Prefix(string actionName, ref bool __result)
            {
                if (actionName != Fire || current == null) return true;
                __result = current.Trigger;
                return false;
            }
        }
    }
}