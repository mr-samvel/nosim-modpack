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
    internal sealed class RocketPilot : AircraftPart
    {
        private enum Attack { None, Guided, Area, Away, NextRun }

        private const float AimingAngle = 20f;       // Above this angle, the pilot first turns to the target and follows the terrain.
        private const float AimDistance = 1300f;     // The pilot starts the dive before the ripple, and uses this distance to aim.
        private const float LowDive = 0.23f, HighDive = 0.42f; // Height / distance at the start of the dive: 13 and 23 degrees (RKT-33)
        private const float DangerForLowFlight = 0.1f, TooLate = 1.5f; // The part of the break distance
        private const float ClimbSlope = 0.45f;      // 24 degrees
        private const float LongestWait = 3f;        // Seconds without the conditions for the next guided rocket
        private const float ShortestStart = 2000f;   // The pilot does not start an attack too near the target.
        private const float AwayUntil = 5000f;       // For guided attacks
        private const float AwayDistance = 5000f, LargestTurn = 80f;

        private RocketRun run;
        private Attack attack;
        private Unit target;
        private int rocketsLeft;
        private bool launched;
        private float lastReady;

        internal static RocketPilot Get(Aircraft aircraft) => Of<RocketPilot>(aircraft);

        internal void Reset()
        {
            attack = Attack.None;
            launched = false;
        }

        internal void Run(ref AiFlight flight, RocketRules rules, Unit currentTarget, bool examine)
        {
            WeaponStation station = Aircraft.weaponManager.currentWeaponStation;
            if (run == null) run = new RocketRun(Aircraft, new RunValues
            {
                Start = 7000f, Launch = RocketsPlugin.AiAreaFar.Value, Break = RocketsPlugin.AiAreaNear.Value, DiveSlope = 1f, // Two dives, see Slope
                LargestError = 12f, CirclePart = 0.5f, CorrectionSpeed = 0.45f
            });
            if (attack == Attack.Area && station.Ammo <= 0) BreakAway();
            if (attack == Attack.NextRun)
            {
                FlyToNextRun(ref flight); // Also if the last ripple destroyed the target
                TurnToSide(ref flight);
                return;
            }
            if (currentTarget != target)
            {
                target = currentTarget;
                Reset();
            }
            if (attack == Attack.None && station.Ammo <= 0)
            {
                flight.CanChangeTarget = true;
                flight.StopAttack = true;
                return;
            }
            bool waiting = attack == Attack.Guided && launched && flight.RocketsInFlight;
            if (examine && !waiting && (target == null || target.disabled || station.Ammo <= 0))
            {
                Reset();
                flight.CanChangeTarget = true;
                flight.StopAttack = true;
                return;
            }
            if (target == null || !Aircraft.NetworkHQ.TryGetKnownPosition(target, out GlobalPosition known)) return;

            flight.Throttle = 1f;
            flight.AimWithPath = false;
            if (attack == Attack.None) Select(rules, station, FastMath.Distance(known, Aircraft.GlobalPosition()));
            if (attack == Attack.None) // RKT-37: the pilot leaves this place.
            {
                flight.CanChangeTarget = true;
                flight.StopAttack = true;
                return;
            }
            switch (attack)
            {
                case Attack.Guided: AttackTarget(ref flight, station, known); break;
                case Attack.Area: AttackArea(ref flight, rules, station); break;
                case Attack.Away:
                    FlyAway(ref flight, known);
                    if (!FastMath.InRange(known, Aircraft.GlobalPosition(), AwayUntil)) Reset();
                    break;
            }
            TurnToSide(ref flight);
        }

        /// <summary>If the destination is directly behind the aircraft, the autopilot does not find a side for the turn and flies straight. Thus we select the side.</summary>
        private void TurnToSide(ref AiFlight flight)
        {
            Vector3 heading = Vector3.ProjectOnPlane(Aircraft.transform.forward, Vector3.up).normalized;
            Vector3 course = Vector3.ProjectOnPlane(flight.Destination - Aircraft.GlobalPosition(), Vector3.up);
            float turn = Vector3.SignedAngle(heading, course, Vector3.up);
            if (Mathf.Abs(turn) <= LargestTurn) return;
            // An aircraft that already turns to one side continues to that side.
            if (Mathf.Abs(turn) > 180f - LargestTurn / 2f) turn = Aircraft.transform.right.y > 0f ? -LargestTurn : LargestTurn;
            flight.Destination = Aircraft.GlobalPosition() + Quaternion.AngleAxis(Mathf.Clamp(turn, -LargestTurn, LargestTurn), Vector3.up) * heading * AwayDistance;
        }

        private void FlyAway(ref AiFlight flight, GlobalPosition known)
        {
            Vector3 away = Vector3.ProjectOnPlane(Aircraft.GlobalPosition() - known, Vector3.up).normalized;
            flight.Destination = Aircraft.GlobalPosition() + away * AwayDistance;
            flight.FollowTerrain = true;
            flight.AimWithPath = true;
            flight.CanChangeTarget = false;
        }

        /// <summary>RKT-18: an unguided run for a group with little armor, or if the aircraft has no laser.</summary>
        private void Select(RocketRules rules, WeaponStation station, float distance)
        {
            launched = false;
            int group = run.FindGroup(rules, target);
            bool unguided = !rules.Guided || group >= RocketsPlugin.AiGroup.Value || (group > 0 && Aircraft.GetLaserDesignator() == null);
            if (distance < ShortestStart)
            {
                run.MoveAway();
                attack = unguided ? Attack.NextRun : Attack.Away;
                return;
            }
            lastReady = Time.timeSinceLevelLoad;
            if (unguided)
            {
                if (run.LeavesPlace) return;
                attack = Attack.Area;
                run.Begin(rules, group, station.Ammo);
                run.Prepare(run.RippleRockets); // RKT-32
                return;
            }
            attack = Attack.Guided;
            rocketsLeft = Mathf.Max(Mathf.FloorToInt(station.WeaponInfo.CalcAttacksNeeded(target)), 1); // The quantity of the original game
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
            if (!launched && FastMath.InRange(known, Aircraft.GlobalPosition(), ShortestStart / 2f))
            {
                attack = Attack.Away;
                return;
            }

            flight.Destination = known;
            flight.FollowTerrain = Vector3.Angle(known - Aircraft.GlobalPosition(), Aircraft.transform.forward) > AimingAngle;
            RocketRun.SelectTarget(Aircraft, target);
            Sim.UpdateLock(target);
            if (!Sim.Ready) return;
            lastReady = now;
            if (!Fire(ref flight, station)) return;
            flight.CanChangeTarget = false;
        }

        // ---- Unguided ----

        /// <summary>RKT-33</summary>
        private bool FliesLow => run.Danger > DangerForLowFlight;
        private float Slope => (FliesLow ? LowDive : HighDive) * run.DiveSlope;

        private void AttackArea(ref AiFlight flight, RocketRules rules, WeaponStation station)
        {
            Vector3 toGroup = run.ToAimPoint;
            float distance = toGroup.magnitude;
            if (run.RocketsLeft <= 0 || station.Ammo <= 0 || distance < run.BreakDistance * (run.Launched ? 1f : TooLate))
            {
                BreakAway();
                return;
            }

            RocketRun.SelectTarget(Aircraft, null);
            float launchDistance = run.LaunchDistance, diveDistance = launchDistance + AimDistance;
            bool far = distance > diveDistance;
            flight.CanChangeTarget = far;
            // Rockets that arrive at a flat angle land too far from each other. Thus the pilot climbs before the dive.
            float missing = diveDistance * Slope + toGroup.y;
            bool mustClimb = !FliesLow || distance < diveDistance + missing / ClimbSlope; // RKT-33: near defenses, the pilot climbs as late as possible.
            if (far && missing > 0f && mustClimb)
            {
                Climb(ref flight, toGroup, missing);
                return;
            }
            flight.FollowTerrain = far || Vector3.Angle(toGroup, Aircraft.transform.forward) > AimingAngle;
            flight.Destination = far ? run.AimPoint : Aircraft.GlobalPosition() + run.Aim(station) * distance;
            if (distance < launchDistance && run.IsOnTarget(rules)) run.Fire(flight.Pilot, station);
        }

        /// <summary>RKT-26: also after the last rocket, the pilot does not fly over the target.</summary>
        private void BreakAway()
        {
            run.Break();
            attack = Attack.NextRun;
        }

        private void FlyToNextRun(ref AiFlight flight)
        {
            flight.AimWithPath = true;
            flight.CanChangeTarget = false;
            flight.FollowTerrain = true;
            flight.Destination = run.Entry;
            if (!FliesLow) Climb(ref flight, run.Entry - Aircraft.GlobalPosition(), (run.LaunchDistance + AimDistance) * Slope + run.ToAimPoint.y);
            if (!run.CanStartNextRun) return;
            Reset();
            flight.CanChangeTarget = true;
        }

        private void Climb(ref AiFlight flight, Vector3 way, float missing)
        {
            const float ahead = 1000f;
            flight.Destination = Aircraft.GlobalPosition() + Vector3.ProjectOnPlane(way, Vector3.up).normalized * ahead + Vector3.up * Mathf.Clamp(missing, 0f, ahead * ClimbSlope);
            flight.FollowTerrain = false;
        }

        private bool Fire(ref AiFlight flight, WeaponStation station)
        {
            int before = station.Ammo;
            flight.Pilot.Fire(); // Core examines the interval between two launches.
            int count = before - station.Ammo;
            rocketsLeft -= count;
            launched |= count > 0;
            return count > 0;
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
            RocketPilot rocketPilot = RocketPilot.Get(___aircraft);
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
