using HarmonyLib;
using NOSim.Core;
using UnityEngine;

namespace NOSim.Rockets
{
    /// <summary>How the AI pilot of a helicopter does a run with unguided rockets (RKT-29 to RKT-31, RKT-39).</summary>
    internal sealed class HeloRocketPilot : AircraftPart
    {
        private enum Phase { None, Approach, FirstPairs, WatchImpacts, Ripple, Bump, Away }

        private const float ClimbBeforeLaunch = 2000f, AimDistance = 800f;
        private const float LastTolerance = 4f;
        private const float SteepestSlope = 0.2f;
        private const float NearestStart = 0.75f; // The part of the launch distance
        private const float ClimbForView = 10f, LargestClimbForView = 200f; // Meters for each second, and in total
        private const float ViewHeight = 5f, ViewFactor = 5f; // The same values as in the combat code of the game
        // Bump attack
        private const float BumpStart = 300f, CalmStart = 900f; // Meters before the launch point. The climb needs this distance.
        private const float BumpSlope = 0.06f;      // The smallest height / distance for a launch
        private const float BumpClimb = 12f, BumpSink = -2f; // Meters for each second
        private const float LongestHiddenClimb = 9f, LongestAim = 2.5f; // Seconds, and the multiple of the usual aim time
        private const float StillNose = 0.03f, AimHold = 0.4f; // Radians for each second, and seconds
        private const float RaiseNose = 3.3f; // Seconds before the launch point
        private const float LongestApproach = 900f; // Meters from the launch point to the latest break
        private const float BumpTolerance = 3f, CalmTolerance = 1.8f;
        private const float SearchInterval = 1f;
        private const float ClimbAtLowHeight = 3f;
        private const float SafeHeight = 45f, HeightForTurn = 90f; // Meters. A helicopter sinks in a hard turn.
        // Low flight: the autopilot of the game flies 100 m higher than we ask, so we control the height.
        private const float TurnPoint = 1500f, StopSink = 30f; // Meters
        private const float FlatTurn = 25f, LowFlightPitch = 0.14f, LowFlightSpeed = 75f, BumpSpeed = 60f; // Degrees, the slope of the nose, meters for each second
        private const float LookAhead = 15f, GroundInterval = 0.25f, HeightGain = 0.3f, FastestSink = -10f, FastestClimb = 22f, NoseUpInClimb = 0.05f, EasyClimb = 4f;
        private const int GroundPoints = 10;
        private const float ObstacleDistance = 20f, SlowFlight = 30f, SteepClimb = 12f; // Meters, and meters for each second
        private static readonly float[] detours = { 0f, 15f, -15f, 30f, -30f, 50f, -50f, 75f, -75f };
        private const float HardTurn = 45f, LargestStartAngle = 30f;
        private const float HeightPart = 0.6f; // The attack can start with this part of the planned height.

        private static readonly AccessTools.FieldRef<AutopilotHelo, GlobalPosition> waypoint = AccessTools.FieldRefAccess<AutopilotHelo, GlobalPosition>(nameof(waypoint));
        private static readonly AccessTools.FieldRef<AutopilotHelo, Vector3> smoothedWaypoint = AccessTools.FieldRefAccess<AutopilotHelo, Vector3>(nameof(smoothedWaypoint));
        private static readonly AccessTools.FieldRef<AutopilotHelo, Vector3> waypointSmoothingVel = AccessTools.FieldRefAccess<AutopilotHelo, Vector3>(nameof(waypointSmoothingVel));

        private bool fliesPath;
        private RocketRun run;
        private Phase phase;
        private float impactTime, extraHeight, nextSearch, bumpStart, viewStart, nextGround, climbForGround, aimStart, nextWay, detour;

        internal static HeloRocketPilot Get(Aircraft aircraft) => Of<HeloRocketPilot>(aircraft);

        /// <summary>During an attack, the pilot does not look for a different target or weapon.</summary>
        internal bool IsAttacking => phase > Phase.Approach;

        internal void Stop()
        {
            phase = Phase.None;
            GiveToAutopilot();
        }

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
                CorrectsInRun = true, RangePart = 0.03f, LargestError = 3f, CirclePart = 0.15f, CorrectionSpeed = 1.4f // The path is flat: one degree is more than 100 m on the ground.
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
                case Phase.Approach when run.IsBump:
                    FlyLow(run.AimPoint);
                    if (distance < launchDistance * NearestStart) GoAway(run.MoveAway);
                    else if (distance < launchDistance + (run.StaysOutside ? CalmStart : BumpStart) && Vector3.Angle(run.ToAimPoint, Aircraft.transform.forward) < LargestStartAngle) StartBump();
                    break;
                case Phase.Bump:
                    Bump(pilot, target, rules, station, distance);
                    break;
                case Phase.Approach:
                    Approach(target, distance, launchDistance);
                    if (distance < launchDistance * NearestStart) GoAway(run.MoveAway);
                    else if (distance < launchDistance + AimDistance && IsLinedUp(distance) && HasView(target)) phase = run.FirstRockets > 0 ? Phase.FirstPairs : Phase.Ripple;
                    break;
                case Phase.Away:
                    FlyLow(run.WayToEntry());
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
            Vector3 way = Vector3.ProjectOnPlane(destination - Aircraft.GlobalPosition(), Vector3.up).normalized;
            if (run.IsBump) way = FindFreeWay(way);
            float turn = Vector3.Angle(way, Vector3.ProjectOnPlane(Aircraft.rb.linearVelocity, Vector3.up));
            if (!run.IsBump)
            {
                Fly(destination, turn > HardTurn ? HeightForTurn : LowHeight); // Without air defenses, the autopilot of the game is sufficient.
                return;
            }
            if (turn > FlatTurn || Vector3.Angle(way, Vector3.ProjectOnPlane(Aircraft.transform.forward, Vector3.up)) > FlatTurn)
            {
                // With a far destination, the autopilot of the game flies around hills, and this can lead it into the defenses. Thus it gets a near one for the turn.
                float height = turn > HardTurn ? HeightForTurn : LowHeight;
                if (Aircraft.rb.linearVelocity.y < FastestSink) height = Mathf.Max(height, Aircraft.radarAlt + StopSink); // A slow helicopter sinks too fast in a turn.
                Fly(Aircraft.GlobalPosition() + way * TurnPoint, height);
                return;
            }
            float needed = ClimbForGround;
            // Before a steep hill, the pilot lifts the nose and becomes slower.
            float nose = NoseForSpeed(LowFlightPitch, LowFlightSpeed) + Mathf.Clamp((needed - EasyClimb) * NoseUpInClimb, 0f, 2.5f * LowFlightPitch);
            FlyPath(way + Vector3.up * nose, HeightForTurn * 10f, Mathf.Max(needed, FastestSink));
        }

        /// <summary>
        /// The climb, in meters for each second, that brings the aircraft over each hill and bridge of the next seconds at the low height.
        /// It is negative if the aircraft is higher than necessary.
        /// </summary>
        private float ClimbForGround
        {
            get
            {
                if (Time.timeSinceLevelLoad < nextGround) return climbForGround;
                nextGround = Time.timeSinceLevelLoad + GroundInterval;
                const float step = LookAhead / GroundPoints;
                Vector3 path = Vector3.ProjectOnPlane(Aircraft.rb.linearVelocity, Vector3.up) * step;
                climbForGround = ClimbOverObstacle(Aircraft.rb.linearVelocity.normalized);
                for (int i = 0; i <= GroundPoints; i++)
                    climbForGround = Mathf.Max(climbForGround, ClimbOver(Aircraft.transform.position + path * i, step * i));
                return climbForGround;
            }
        }

        private float ClimbOver(Vector3 place, float seconds)
        {
            const float shortest = 2.5f;
            return (GroundView.GroundAt(place) + LowHeight - Aircraft.transform.position.y) / Mathf.Max(seconds, shortest);
        }

        /// <summary>The same for the first object in this direction. The points on the ground do not show a narrow object, for example a bridge or a tower.</summary>
        private float ClimbOverObstacle(Vector3 direction)
        {
            float speed = Mathf.Max(Aircraft.speed, SlowFlight);
            if (!Physics.SphereCast(Aircraft.transform.position, ObstacleDistance, direction, out RaycastHit hit, speed * LookAhead, PhysicsLayers.StaticsMask)) return float.MinValue;
            return ClimbOver(hit.point + Vector3.ProjectOnPlane(direction, Vector3.up).normalized, hit.distance / speed);
        }

        /// <summary>The pilot flies around an object that is too steep to fly over.</summary>
        private Vector3 FindFreeWay(Vector3 way)
        {
            if (Time.timeSinceLevelLoad >= nextWay)
            {
                nextWay = Time.timeSinceLevelLoad + GroundInterval;
                float lastSide = detour < 0f ? -1f : 1f;
                detour = 0f;
                foreach (float angle in detours)
                {
                    if (ClimbOverObstacle(Quaternion.AngleAxis(angle * lastSide, Vector3.up) * way) > SteepClimb) continue;
                    detour = angle * lastSide;
                    break;
                }
            }
            return Quaternion.AngleAxis(detour, Vector3.up) * way;
        }

        private void Fly(GlobalPosition destination, float height)
        {
            GiveToAutopilot();
            Aircraft.autopilot.AutoAim(destination, height, Vector3.zero, Vector3.zero, followTerrain: true);
        }

        /// <summary>The autopilot of the game remembers its last waypoint. After a part that we flew, this point is old and possibly far below, and the aircraft dives to it.</summary>
        private void GiveToAutopilot()
        {
            if (!fliesPath || !(Aircraft.autopilot is AutopilotHelo autopilot)) return;
            fliesPath = false;
            const float ahead = 700f, higher = 30f;
            GlobalPosition next = Aircraft.GlobalPosition() + Vector3.ProjectOnPlane(Aircraft.rb.linearVelocity, Vector3.up).normalized * ahead + Vector3.up * higher;
            waypoint(autopilot) = next;
            smoothedWaypoint(autopilot) = next.AsVector3();
            waypointSmoothingVel(autopilot) = Vector3.zero;
        }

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

        // ---- Bump attack ----

        private void StartBump()
        {
            phase = Phase.Bump;
            bumpStart = Time.timeSinceLevelLoad;
            viewStart = -1f;
            aimStart = bumpStart;
        }

        private void Bump(Pilot pilot, Unit target, RocketRules rules, WeaponStation station, float distance)
        {
            float now = Time.timeSinceLevelLoad;
            if (ClimbForGround > SteepClimb)
            {
                GoAway(run.Break); // A tower or a steep hill is in the way.
                return;
            }
            if (distance > run.LaunchDistance + RaiseNose * Aircraft.speed)
            {
                // The pilot keeps the speed, and aims as late as possible. For a long shot, the rockets also need this speed.
                bumpStart = now; // The time for the climb starts at the launch point.
                if (run.StaysOutside) FlyToView(distance, Mathf.Clamp((distance * BumpSlope + run.ToAimPoint.y) * HeightGain, BumpSink, BumpClimb));
                else FlyLow(run.AimPoint);
                return;
            }
            Vector3 aim = run.Aim(station);
            bool sees = viewStart >= 0f || target == null || HasView(target) || (run.StaysOutside && !run.IsBlocked);
            bool high = sees && Aircraft.radarAlt > LowHeight;
            if (sees && viewStart < 0f && distance < run.LaunchDistance) viewStart = now; // The time counts only in launch range.
            if (sees) FlyPath(aim, distance, high ? 0f : BumpClimb);
            else FlyToView(distance, BumpClimb); // A hill hides the target.

            float aimed = viewStart < 0f ? 0f : now - viewStart;
            bool late = viewStart < 0f ? now - bumpStart > LongestHiddenClimb : aimed > run.BumpAim * LongestAim;
            if (distance < Mathf.Max(run.BreakDistance, run.LaunchDistance - LongestApproach) || (run.StaysOutside && !run.Launched && run.IsInRangeOfDefense) || (late && !run.Launched))
            {
                GoAway(run.Break);
                return;
            }
            float tolerance = Mathf.Lerp(1f, run.StaysOutside ? CalmTolerance : BumpTolerance, aimed / run.BumpAim - 0.5f);
            if (viewStart < 0f || distance > run.LaunchDistance || !(run.Launched || HoldsAim(run.IsOnTarget(rules, tolerance), now))) return;
            run.Fire(pilot, station);
            if (run.RocketsLeft <= 0 || station.Ammo <= 0) GoAway(run.Break);
        }

        /// <summary>The nose must be still for a moment. If not, the rockets land far from each other.</summary>
        private bool HoldsAim(bool onTarget, float now)
        {
            if (!onTarget || Aircraft.rb.angularVelocity.magnitude > StillNose) aimStart = now;
            return now - aimStart >= AimHold;
        }

        /// <summary>The slope of the nose that holds this speed. The nose is lower if the aircraft is slower.</summary>
        private float NoseForSpeed(float usualPitch, float speed) => -usualPitch * Mathf.Clamp(1f + (speed - Aircraft.speed) * 0.05f, -0.5f, 1.5f);

        /// <summary>Straight to the group with a moderate speed, until the pilot sees it. A fast helicopter has too little time to aim.</summary>
        private void FlyToView(float distance, float climb) =>
            FlyPath(Vector3.ProjectOnPlane(run.ToAimPoint, Vector3.up).normalized + Vector3.up * NoseForSpeed(LowFlightPitch / 2f, BumpSpeed), distance, climb);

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
            FlyPath(aim, distance, Aircraft.radarAlt < LowHeight ? ClimbAtLowHeight : -speed * Mathf.Clamp(height / Mathf.Max(distance, 1f), 0f, SteepestSlope));
        }

        /// <param name="climb">Meters for each second. Hills ahead can make it larger.</param>
        private void FlyPath(Vector3 aim, float distance, float climb)
        {
            fliesPath = true;
            Aircraft.autopilot.BoresightAim(Aircraft.GlobalPosition() + aim.normalized * distance, Aircraft.radarAlt - aim.normalized.y * Aircraft.speed + Mathf.Clamp(Mathf.Max(climb, ClimbForGround), FastestSink, FastestClimb));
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
