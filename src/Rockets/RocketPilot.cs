using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using NOSim.Core;
using UnityEngine;

namespace NOSim.Rockets
{
    /// <summary>
    /// How an AI pilot attacks with rockets (RKT-16 to RKT-18). It replaces one attack mode of the game.
    /// The game calls it in each physics step, and one time per second to examine the attack.
    /// </summary>
    internal sealed class RocketPilot : MonoBehaviour
    {
        private enum Attack { None, Guided, Area, Away }

        private const float GroupRadius = 100f;
        private const float AimingAngle = 20f;       // Above this angle, the pilot first turns to the target and follows the terrain.
        private const float LongestAreaError = 12f;  // Meters between the impact point and the center of the group, at the first launch
        private const float ContinueFactor = 2.5f;   // After the first launch, a larger error does not stop the ripple.
        private const float AimDistance = 1300f;     // The pilot starts the dive before the ripple, and uses this distance to aim.
        private const float AreaDive = 0.23f;        // Height / distance at the start of the dive: 13 degrees
        private const float ClimbStep = 200f;
        private const float LongestWait = 3f;        // Seconds without the conditions for the next guided rocket
        private const float ShortestStart = 2000f, AwayUntil = 5000f; // The pilot does not start an attack too near the target.
        private const float AwayDistance = 5000f, LargestTurn = 80f;
        private const float CorrectionSpeed = 0.4f, LargestCorrection = 0.05f, CorrectionAngle = 3f;

        private static readonly List<Unit> nearby = new List<Unit>();

        private readonly ImpactPoint impact = new ImpactPoint();
        private Aircraft aircraft;
        private SimAircraft sim;

        private Attack attack;
        private Unit target;
        private int rocketsLeft;
        private bool launched;
        private float lastReady;
        private GlobalPosition groupCenter;
        private Vector3 correction; // The autopilot stays some degrees below its aim point.

        internal static RocketPilot Of(Aircraft aircraft)
        {
            if (aircraft.TryGetComponent(out RocketPilot pilot)) return pilot;
            pilot = aircraft.gameObject.AddComponent<RocketPilot>();
            pilot.aircraft = aircraft;
            pilot.sim = SimAircraft.Get(aircraft);
            return pilot;
        }

        internal void Reset()
        {
            attack = Attack.None;
            launched = false;
        }

        internal void Run(ref AiFlight flight, RocketRules rules, Unit currentTarget, bool examine)
        {
            WeaponStation station = aircraft.weaponManager.currentWeaponStation;
            if (currentTarget != target)
            {
                target = currentTarget;
                Reset();
            }
            bool waiting = attack == Attack.Guided && launched && flight.RocketsInFlight;
            if (examine && !waiting && (target == null || target.disabled || station.Ammo <= 0))
            {
                Reset();
                flight.CanChangeTarget = true;
                flight.StopAttack = true;
                return;
            }
            if (target == null || !aircraft.NetworkHQ.TryGetKnownPosition(target, out GlobalPosition known)) return;

            flight.Throttle = 1f;
            flight.AimWithPath = false;
            if (attack == Attack.None) Select(rules, station, FastMath.Distance(known, aircraft.GlobalPosition()));
            switch (attack)
            {
                case Attack.Guided: AttackTarget(ref flight, station, known); break;
                case Attack.Area: AttackArea(ref flight, rules, station); break;
                case Attack.Away:
                    FlyAway(ref flight, known);
                    if (!FastMath.InRange(known, aircraft.GlobalPosition(), AwayUntil)) Reset();
                    break;
            }
            TurnToSide(ref flight);
        }

        /// <summary>If the destination is directly behind the aircraft, the autopilot does not find a side for the turn and flies straight. Thus we select the side.</summary>
        private void TurnToSide(ref AiFlight flight)
        {
            Vector3 heading = Vector3.ProjectOnPlane(aircraft.transform.forward, Vector3.up).normalized;
            Vector3 course = Vector3.ProjectOnPlane(flight.Destination - aircraft.GlobalPosition(), Vector3.up);
            float turn = Vector3.SignedAngle(heading, course, Vector3.up);
            if (Mathf.Abs(turn) <= LargestTurn) return;
            // An aircraft that already turns to one side continues to that side.
            if (Mathf.Abs(turn) > 180f - LargestTurn / 2f) turn = aircraft.transform.right.y > 0f ? -LargestTurn : LargestTurn;
            flight.Destination = aircraft.GlobalPosition() + Quaternion.AngleAxis(Mathf.Clamp(turn, -LargestTurn, LargestTurn), Vector3.up) * heading * AwayDistance;
        }

        private void FlyAway(ref AiFlight flight, GlobalPosition known)
        {
            Vector3 away = Vector3.ProjectOnPlane(aircraft.GlobalPosition() - known, Vector3.up).normalized;
            flight.Destination = aircraft.GlobalPosition() + away * AwayDistance;
            flight.FollowTerrain = true;
            flight.AimWithPath = true;
            flight.CanChangeTarget = false;
        }

        /// <summary>RKT-18: an unguided ripple for a group with little armor, or if the aircraft has no laser.</summary>
        private void Select(RocketRules rules, WeaponStation station, float distance)
        {
            launched = false;
            correction = Vector3.zero;
            if (distance < ShortestStart)
            {
                attack = Attack.Away;
                return;
            }
            lastReady = Time.timeSinceLevelLoad;
            int group = FindGroup(rules);
            if (!rules.Guided || group >= RocketsPlugin.AiGroup.Value || (group > 0 && aircraft.GetLaserDesignator() == null))
            {
                attack = Attack.Area;
                groupCenter += AiAim.RandomOffset(aircraft, RocketsPlugin.AiError.Value); // CORE-46
                rocketsLeft = rules.AiSalvo.Value;
                return;
            }
            attack = Attack.Guided;
            rocketsLeft = Mathf.Max(Mathf.FloorToInt(station.WeaponInfo.CalcAttacksNeeded(target)), 1); // The quantity of the original game
        }

        /// <summary>Returns the number of area targets near the target, and sets their center. It is 0 if the target itself is not an area target.</summary>
        private int FindGroup(RocketRules rules)
        {
            if (!aircraft.NetworkHQ.TryGetKnownPosition(target, out GlobalPosition start)) return 0;
            groupCenter = start;
            if (!rules.IsAreaTarget(target)) return 0;
            int count = 0;
            Vector3 sum = Vector3.zero;
            BattlefieldGrid.GetUnitsInRangeNonAlloc(start, GroupRadius, nearby);
            foreach (Unit unit in nearby)
            {
                if (unit == null || unit.disabled || unit.NetworkHQ != target.NetworkHQ || !rules.IsAreaTarget(unit)) continue;
                if (!aircraft.NetworkHQ.TryGetKnownPosition(unit, out GlobalPosition known) || !FastMath.InRange(known, start, GroupRadius)) continue;
                count++;
                sum += known - start;
            }
            nearby.Clear();
            if (count > 0) groupCenter = start + sum / count;
            return count;
        }

        // ---- Guided ----

        private void AttackTarget(ref AiFlight flight, WeaponStation station, GlobalPosition known)
        {
            float now = Time.timeSinceLevelLoad;
            if (launched && (rocketsLeft <= 0 || station.Ammo <= 0 || now - lastReady > LongestWait))
            {
                // RKT-17: the pilot turns away, but the laser stays on the target until the last impact.
                if (flight.RocketsInFlight)
                {
                    FlyAway(ref flight, known);
                    return;
                }
                Reset();
                flight.CanChangeTarget = true;
                return;
            }
            if (!launched && FastMath.InRange(known, aircraft.GlobalPosition(), ShortestStart / 2f))
            {
                attack = Attack.Away;
                return;
            }

            flight.Destination = known;
            flight.FollowTerrain = Vector3.Angle(known - aircraft.GlobalPosition(), aircraft.transform.forward) > AimingAngle;
            SelectTarget(target);
            sim.UpdateLock(target);
            if (!sim.Ready) return;
            lastReady = now;
            if (!Fire(ref flight, station)) return;
            flight.CanChangeTarget = false;
        }

        // ---- Unguided ----

        private void AttackArea(ref AiFlight flight, RocketRules rules, WeaponStation station)
        {
            float distance = FastMath.Distance(groupCenter, aircraft.GlobalPosition());
            if (rocketsLeft <= 0 || station.Ammo <= 0 || distance < RocketsPlugin.AiAreaNear.Value * Units.MetersPerKilometer)
            {
                attack = Attack.Away;
                return;
            }

            SelectTarget(null); // RKT-1: without a selected target, the launch is unguided.
            Vector3 toGroup = groupCenter - aircraft.GlobalPosition();
            float launchDistance = RocketsPlugin.AiAreaFar.Value * Units.MetersPerKilometer, diveDistance = launchDistance + AimDistance;
            bool far = distance > diveDistance;
            // Rockets that arrive at a flat angle land too far from each other. Thus the pilot climbs before the dive.
            float missing = diveDistance * AreaDive + toGroup.y;
            if (far && missing > 0f)
            {
                flight.Destination = aircraft.GlobalPosition() + Vector3.ProjectOnPlane(toGroup, Vector3.up).normalized * (ClimbStep * 5f) + Vector3.up * Mathf.Min(missing, ClimbStep);
                flight.FollowTerrain = false;
                return;
            }
            flight.FollowTerrain = far || Vector3.Angle(toGroup, aircraft.transform.forward) > AimingAngle;
            impact.Update(aircraft, station);
            if (!impact.Valid)
            {
                flight.Destination = groupCenter;
                return;
            }
            // The pilot points the nose so that the impact point, and not the nose, is on the group.
            Vector3 impactDirection = impact.DirectionFrom(aircraft), groupDirection = toGroup.normalized;
            float angle = Vector3.Angle(impactDirection, groupDirection);
            if (angle < CorrectionAngle)
                correction = Vector3.ClampMagnitude(correction + (groupDirection - impactDirection) * (CorrectionSpeed * Time.fixedDeltaTime), LargestCorrection);
            Vector3 aim = Quaternion.FromToRotation(impactDirection, aircraft.transform.forward) * groupDirection + correction;
            flight.Destination = aircraft.GlobalPosition() + aim * distance;
            float largestError = (LongestAreaError + rules.CircleAngle / 2f * distance) * (launched ? ContinueFactor : 1f);
            if (distance < launchDistance && angle * Mathf.Deg2Rad * distance < largestError) Fire(ref flight, station);
        }

        // ---- Both ----

        private bool Fire(ref AiFlight flight, WeaponStation station)
        {
            int before = station.Ammo;
            flight.Pilot.Fire(); // Core examines the interval between two launches.
            int count = before - station.Ammo;
            rocketsLeft -= count;
            launched |= count > 0;
            return count > 0;
        }

        private void SelectTarget(Unit unit)
        {
            List<Unit> targets = aircraft.weaponManager.GetTargetList();
            if (unit == null ? targets.Count == 0 : targets.Count == 1 && targets[0] == unit) return;
            targets.Clear();
            if (unit != null) targets.Add(unit);
            aircraft.weaponManager.TargetListChanged();
        }
    }


    /// <summary>What the AI pilot of the game must do now.</summary>
    internal struct AiFlight
    {
        internal Pilot Pilot;
        internal bool RocketsInFlight;
        internal GlobalPosition Destination;
        internal bool FollowTerrain, AimWithPath, CanChangeTarget;
        internal float Throttle;
        internal bool StopAttack;
    }

    [HarmonyPatch(typeof(AIPilotCombatModes), PrivateMethod)]
    internal static class ReplaceLaserAttack
    {
        // Names of private members of the game. The compiler cannot examine them.
        private const string PrivateMethod = "UseLaserGuided", SetCombatMode = "SetCombatMode", NoTarget = "NoTarget";

        private static readonly MethodInfo setCombatMode = AccessTools.Method(typeof(AIPilotCombatModes), SetCombatMode);
        private static readonly object[] noTarget = { Enum.Parse(setCombatMode.GetParameters()[0].ParameterType, NoTarget) };

        private const float AimEffort = 1f;

        private static bool Prefix(AIPilotCombatModes __instance, bool enterMode, bool checkMode, Aircraft ___aircraft, Pilot ___pilot, ControlInputs ___controlInputs,
            Unit ___currentTarget, List<Missile> ___activeLaserGuidedMissiles, ref GlobalPosition ___destination, ref bool ___followTerrain, ref bool ___aimVelocity,
            ref bool ___allowTargetAssessment, ref float ___aimEffort)
        {
            if (!(Weapons.Get(___aircraft.weaponManager.currentWeaponStation) is RocketRules rules)) return true;
            RocketPilot rocketPilot = RocketPilot.Of(___aircraft);
            if (enterMode)
            {
                rocketPilot.Reset();
                return false;
            }
            AiFlight flight = new AiFlight
            {
                Pilot = ___pilot, RocketsInFlight = ___activeLaserGuidedMissiles.Count > 0, Destination = ___destination,
                FollowTerrain = ___followTerrain, AimWithPath = ___aimVelocity, CanChangeTarget = ___allowTargetAssessment, Throttle = ___controlInputs.throttle
            };
            rocketPilot.Run(ref flight, rules, ___currentTarget, checkMode);
            ___destination = flight.Destination;
            ___followTerrain = flight.FollowTerrain;
            ___aimVelocity = flight.AimWithPath;
            ___allowTargetAssessment = flight.CanChangeTarget;
            ___controlInputs.throttle = flight.Throttle;

            ___aimEffort = AimEffort;
            if (flight.StopAttack) setCombatMode.Invoke(__instance, noTarget);
            return false;
        }
    }
}
