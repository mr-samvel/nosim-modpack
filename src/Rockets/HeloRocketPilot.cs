using HarmonyLib;
using NOSim.Core;
using UnityEngine;

namespace NOSim.Rockets
{
    /// <summary>How the AI pilot of a helicopter does a run with unguided rockets (RKT-29 to RKT-31).</summary>
    internal sealed class HeloRocketPilot : AircraftPart
    {
        private enum Phase { None, Approach, FirstPairs, WatchImpacts, Ripple, Away }

        private const float ClimbBeforeLaunch = 2000f, AimDistance = 800f;
        private const float LastTolerance = 4f;
        private const float SteepestSlope = 0.2f;
        private const float NearestStart = 0.75f; // The part of the launch distance
        private const float ClimbForView = 10f, LargestClimbForView = 200f; // Meters for each second, and in total
        private const float ViewHeight = 5f, ViewFactor = 5f; // The same values as in the combat code of the game
        private const float SearchInterval = 1f;
        private const float ClimbAtLowHeight = 3f;
        private const float SafeHeight = 40f, HeightForTurn = 90f; // Meters. A helicopter sinks in a hard turn.
        private const float HardTurn = 45f, LargestStartAngle = 30f;
        private const float HeightPart = 0.6f; // The attack can start with this part of the planned height.

        private RocketRun run;
        private Phase phase;
        private float impactTime, extraHeight, nextSearch;

        internal static HeloRocketPilot Get(Aircraft aircraft) => Of<HeloRocketPilot>(aircraft);

        /// <summary>During an attack, the pilot does not look for a different target or weapon.</summary>
        internal bool IsAttacking => phase > Phase.Approach;

        internal void Stop() => phase = Phase.None;

        /// <summary>Returns false if the pilot of the game must fly.</summary>
        internal bool Fly(Pilot pilot, Unit target)
        {
            WeaponStation station = Aircraft.weaponManager.currentWeaponStation;
            if (!(Weapons.Get(station) is RocketRules rules) || (phase <= Phase.Approach && (station.Ammo <= 0 || target == null || target.disabled)))
            {
                Stop();
                return false;
            }
            if (run == null) run = new RocketRun(Aircraft, new RunValues
            {
                Start = 4500f, Launch = RocketsPlugin.HeloFar.Value, Break = RocketsPlugin.HeloNear.Value, DiveSlope = 0.11f, // 6 degrees
                CorrectsInRun = true, LargestError = 3f, CirclePart = 0.15f, CorrectionSpeed = 1.4f // The path is flat: one degree is more than 100 m on the ground.
            });
            if (phase == Phase.None && !Begin(rules, target, station.Ammo)) return false;
            float now = Time.timeSinceLevelLoad;
            if (phase == Phase.Approach && now >= nextSearch)
            {
                nextSearch = now + SearchInterval;
                if (run.FindGroup(rules, target) == 0 && rules.Guided)
                {
                    Stop();
                    return false;
                }
            }
            RocketRun.SelectTarget(Aircraft, null);

            float distance = run.ToAimPoint.magnitude, launchDistance = run.LaunchDistance;
            switch (phase)
            {
                case Phase.Approach:
                    Approach(target, distance, launchDistance);
                    if (distance < launchDistance * NearestStart) GoAway(run.MoveAway);
                    else if (distance < launchDistance + AimDistance && IsLinedUp(distance) && HasView(target)) phase = run.FirstRockets > 0 ? Phase.FirstPairs : Phase.Ripple;
                    break;
                case Phase.Away:
                    FlyLow(run.Entry);
                    if (run.CanStartNextRun) Stop();
                    break;
                default:
                    Attack(pilot, rules, station, distance, launchDistance);
                    break;
            }
            return true;
        }

        private bool Begin(RocketRules rules, Unit target, int ammo)
        {
            int group = run.FindGroup(rules, target);
            if (rules.Guided && group < RocketsPlugin.AiGroup.Value) return false; // One guided rocket is better. The game does this attack.
            if (run.LeavesPlace) return false;
            run.Begin(rules, group, ammo);
            run.Prepare(run.FirstRockets > 0 ? run.FirstRockets : run.RippleRockets);
            extraHeight = 0f;
            phase = Phase.Approach;
            if (run.ToAimPoint.magnitude < run.LaunchDistance * NearestStart) GoAway(run.MoveAway);
            return true;
        }

        private void GoAway(System.Action choosePlace)
        {
            choosePlace();
            phase = Phase.Away;
        }

        private float LowHeight => Mathf.Max(Aircraft.GetAircraftParameters().minimumRadarAlt, SafeHeight);

        private void FlyLow(GlobalPosition destination)
        {
            float turn = Vector3.Angle(Vector3.ProjectOnPlane(destination - Aircraft.GlobalPosition(), Vector3.up), Vector3.ProjectOnPlane(Aircraft.rb.linearVelocity, Vector3.up));
            Fly(destination, turn > HardTurn ? HeightForTurn : LowHeight);
        }

        private void Fly(GlobalPosition destination, float height) =>
            Aircraft.autopilot.AutoAim(destination, height, Vector3.zero, Vector3.zero, followTerrain: true);

        /// <summary>RKT-29: low until the pilot must see the target.</summary>
        private void Approach(Unit target, float distance, float launchDistance)
        {
            if (distance > launchDistance + ClimbBeforeLaunch)
            {
                FlyLow(run.AimPoint);
                return;
            }
            if (distance < launchDistance + AimDistance && !HasView(target))
                extraHeight = Mathf.Min(extraHeight + ClimbForView * Time.fixedDeltaTime, LargestClimbForView);
            float groundUnderAircraft = Aircraft.GlobalPosition().y - Aircraft.radarAlt;
            float height = run.AimPoint.y + launchDistance * run.DiveSlope + extraHeight - groundUnderAircraft;
            Fly(run.AimPoint, Mathf.Max(height, LowHeight));
        }

        private bool IsLinedUp(float distance) =>
            -run.ToAimPoint.y > distance * run.DiveSlope * HeightPart && Vector3.Angle(run.ToAimPoint, Aircraft.transform.forward) < LargestStartAngle;

        private bool HasView(Unit target) => target.LineOfSight(Aircraft.transform.position - Vector3.up * ViewHeight, ViewFactor);

        /// <summary>RKT-30: some rockets to see where they land, a correction, then the ripple.</summary>
        private void Attack(Pilot pilot, RocketRules rules, WeaponStation station, float distance, float launchDistance)
        {
            Vector3 aim = run.Aim(station);
            FlyDive(aim, distance);
            float near = run.BreakDistance;
            if (distance < near)
            {
                GoAway(run.Break); // RKT-31
                return;
            }
            float now = Time.timeSinceLevelLoad;
            if (phase == Phase.WatchImpacts)
            {
                if (now < impactTime) return;
                run.ImpactsSeen();
                run.Prepare(run.RippleRockets);
                phase = Phase.Ripple;
            }
            // Near the end of the launch zone, the pilot launches also with a larger error.
            float tolerance = Mathf.Lerp(LastTolerance, 1f, Mathf.InverseLerp(near, launchDistance, distance));
            if (distance > launchDistance || !run.IsOnTarget(rules, tolerance)) return;
            run.Fire(pilot, station);
            if (run.RocketsLeft > 0 && station.Ammo > 0) return;
            if (phase == Phase.Ripple || station.Ammo <= 0) GoAway(run.Break);
            else
            {
                impactTime = now + run.Impact.Duration + run.ReactionTime;
                phase = Phase.WatchImpacts;
            }
        }

        /// <summary>The nose aims the rockets, and the path goes down to the target. The autopilot of the game moves the path to the nose, thus we correct the height.</summary>
        private void FlyDive(Vector3 aim, float distance)
        {
            float height = -run.ToAimPoint.y, speed = Aircraft.speed;
            float climb = Aircraft.radarAlt < LowHeight ? ClimbAtLowHeight : -speed * Mathf.Clamp(height / Mathf.Max(distance, 1f), 0f, SteepestSlope);
            Aircraft.autopilot.BoresightAim(Aircraft.GlobalPosition() + aim.normalized * distance, Aircraft.radarAlt - aim.normalized.y * speed + climb);
        }
    }

    [HarmonyPatch(typeof(AIHeloCombatState), nameof(AIHeloCombatState.FixedUpdateState))]
    internal static class FlyHeloRocketRun
    {
        private static bool Prefix(Pilot pilot, Aircraft ___aircraft, Unit ___currentTarget, Missile ___reactingToMissiles, float ___missileReactTime)
        {
            HeloRocketPilot rockets = HeloRocketPilot.Get(___aircraft);
            if (___reactingToMissiles == null || ___missileReactTime > 0f) return !rockets.Fly(pilot, ___currentTarget);
            rockets.Stop(); // The pilot of the game evades the missile.
            return true;
        }
    }

    [HarmonyPatch(typeof(AIHeloCombatState), PrivateMethod)]
    internal static class KeepTargetInRocketRun
    {
        private const string PrivateMethod = "AssessHQTargets"; // The compiler cannot examine this name.

        private static bool Prefix(Aircraft ___aircraft) => !HeloRocketPilot.Get(___aircraft).IsAttacking;
    }
}
