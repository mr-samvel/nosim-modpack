using System.Collections.Generic;
using NOSim.Core;
using UnityEngine;

namespace NOSim.Rockets
{
    /// <summary>The usual values of one aircraft type for a run. The plan of each run changes them.</summary>
    internal struct RunValues
    {
        internal float Start;           // Meters from the group to the start of a run
        internal float Launch, Break;   // Kilometers
        internal float DiveSlope;       // Height / distance at the first launch
        internal float LargestError;    // Meters between the impact point and the aim point, at the first launch
        internal float CirclePart;      // The limit also includes this part of the circle of the impact sight.
        internal float RangePart;       // For a launch from outside the range of the defenses: the largest error, as a part of the distance
        internal bool CorrectsInRun;    // RKT-30 and RKT-32: the aircraft is slow enough to see the impacts and correct in the same run.
        internal float CorrectionSpeed; // How quickly the pilot removes a constant aim error. The part for each second.
    }

    /// <summary>
    /// The common part of all unguided attacks of AI pilots (RKT-26 to RKT-28, RKT-34 to RKT-38): the group, the plan, the aim, and the direction of the next run.
    /// The pilot of the airplane or the helicopter does the flight.
    /// </summary>
    internal sealed class RocketRun
    {
        private const float GroupRadius = 100f, SamePlace = 300f;
        private const float ContinueFactor = 2.5f;  // After the first launch, a larger error does not stop the ripple.
        private const float ErrorAfterImpacts = 0.4f;
        private const float DifferentDirection = 45f; // Degrees between two runs
        private const float UsualGroup = 5f, SmallestPart = 0.5f, LargestPart = 1.8f; // For the size of the ripple
        private const float FartherInDanger = 0.35f, NearerIfSafe = 0.2f, EarlierBreak = 0.5f, LaterBreak = 0.15f;
        private const float AccurateRun = 8f; // Meters
        private const float FarthestLaunch = 4700f, FreePart = 0.85f, VeryBrave = 0.85f, BeforeLaunch = 2000f;
        private const float DangerForBump = 0.3f, DangerForOneRun = 0.3f, AvoidedRadius = 1500f, AvoidedTime = 240f;
        private const float LeastWander = 0.05f, SkillWander = 0.3f, WanderSpeed = 0.6f; // Degrees, and changes for each second

        private const float LowFlight = 50f; // Meters above the ground

        private static readonly float[] turns = { 60f, 80f, 100f, 120f };
        private static readonly float[] pathParts = { 1f, 0.8f, 0.6f };
        private const float EntryPart = 0.8f;       // The next run can start at this part of its full distance.
        private const float LargestCorrection = 0.05f, CorrectionAngle = 3f;

        private static readonly List<Unit> nearby = new List<Unit>();

        private readonly Aircraft aircraft;
        private readonly ImpactPoint impact = new ImpactPoint();
        private readonly RunValues values;
        private readonly AiStyle style;
        private readonly float wanderStart = Random.value * 1000f;

        private GlobalPosition center, lastCenter, entry;
        private Vector3 error, correction; // The autopilot stays some degrees below its aim point.
        private Vector3? lastHeading;
        private bool knowsPlace, newImpacts, aimsFar;
        private float nose, side; // Degrees

        internal RocketRun(Aircraft aircraft, RunValues values)
        {
            this.aircraft = aircraft;
            this.values = values;
            style = AiStyle.Get(aircraft);
        }

        /// <summary>The middle of the group, with the error of the pilot.</summary>
        internal GlobalPosition AimPoint => center + error;
        internal Vector3 ToAimPoint => AimPoint - aircraft.GlobalPosition();
        /// <summary>Where the next run starts (RKT-27).</summary>
        internal GlobalPosition Entry => entry;
        internal ImpactPoint Impact => impact;
        internal bool Launched { get; private set; }
        internal int RocketsLeft { get; private set; }

        // The plan of this run
        internal float LaunchDistance { get; private set; }
        internal float BreakDistance { get; private set; }
        internal float DiveSlope { get; private set; }
        /// <summary>From 0 to 1.</summary>
        internal float Danger { get; private set; }
        /// <summary>RKT-35: 0 if the pilot launches the ripple immediately.</summary>
        internal int FirstRockets { get; private set; }
        internal int RippleRockets { get; private set; }
        /// <summary>RKT-39: a helicopter shows itself for some seconds only.</summary>
        internal bool IsBump => Danger > DangerForBump;
        /// <summary>A helicopter can launch from a low height with a raised nose.</summary>
        private bool AimsByDistance => values.CorrectsInRun && IsBump;
        /// <summary>Seconds that the pilot aims in a bump attack, before a larger error is sufficient.</summary>
        internal float BumpAim { get; private set; }
        /// <summary>The pilot launches from outside the range of the air defenses, and does not enter it.</summary>
        internal bool StaysOutside { get; private set; }
        /// <summary>Meters from the group to the start of this run.</summary>
        private float StartDistance => Mathf.Max(values.Start, LaunchDistance + BeforeLaunch);

        /// <summary>RKT-37: the pilot made one run here, and that is enough.</summary>
        internal bool LeavesPlace => style.Avoids(center);

        /// <summary>Returns the number of area targets near the target, and sets their center. It is 0 if the target itself is not an area target.</summary>
        internal int FindGroup(RocketRules rules, Unit target)
        {
            if (!aircraft.NetworkHQ.TryGetKnownPosition(target, out GlobalPosition start)) return 0;
            center = start;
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
            if (count > 0) center = start + sum / count;
            return count;
        }

        /// <summary>Starts a run at the group of the last search. At the same place, the pilot saw the impacts of the last run.</summary>
        internal void Begin(RocketRules rules, int group, int ammo)
        {
            bool accurate = false;
            if (!knowsPlace || !FastMath.InRange(center, lastCenter, SamePlace))
            {
                error = AiAim.RandomOffset(aircraft, RocketsPlugin.AiError.Value); // CORE-46
                lastHeading = null;
                newImpacts = false;
            }
            else
            {
                accurate = newImpacts;
                ImpactsSeen();
                accurate &= error.magnitude < AccurateRun;
            }
            knowsPlace = true;
            lastCenter = center;
            correction = Vector3.zero;
            aimsFar = false;
            MakePlan(rules, group, ammo, accurate);
        }

        /// <summary>RKT-34 to RKT-36: the situation and the person decide the values.</summary>
        private void MakePlan(RocketRules rules, int group, int ammo, bool accurate)
        {
            const float usual = 0.06f, slope = 0.1f, size = 0.12f, BumpAimTime = 2.5f, CalmAimTime = 7f;
            Danger = style.DangerAt(center);
            float careful = Danger * (1.4f - style.Bravery), bold = (1f - Danger) * style.Bravery;
            LaunchDistance = AiStyle.Vary(values.Launch * (1f + FartherInDanger * careful - NearerIfSafe * bold), usual) * Units.MetersPerKilometer;
            // RKT-34: if the rockets reach farther than the defenses, a careful pilot launches from outside their range.
            float safe = 0f;
            StaysOutside = values.CorrectsInRun && Danger > DangerForBump && style.Bravery < VeryBrave && FindSafeLaunch(out safe);
            if (StaysOutside) LaunchDistance = safe + Random.Range(100f, 250f); // The helicopter flies some hundred meters while it aims.
            BumpAim = AiStyle.Vary((StaysOutside ? CalmAimTime : BumpAimTime) * (0.7f + 0.6f * style.Bravery), size) / style.Skill;
            BreakDistance = AiStyle.Vary(values.Break * (1f + EarlierBreak * careful - LaterBreak * bold), usual) * Units.MetersPerKilometer;
            DiveSlope = AiStyle.Vary(values.DiveSlope, slope);

            float part = Mathf.Clamp(Mathf.Max(group, 1) / UsualGroup, SmallestPart, LargestPart) * (1f + style.Habit * size * 2f);
            RippleRockets = rules.WholeLaunches(AiStyle.Vary(rules.AiSalvo.Value * part, size));
            FirstRockets = !values.CorrectsInRun || accurate || IsBump ? 0 : rules.AiFirstRockets.Value;
            // A few last rockets are not worth one more run.
            if (ammo - FirstRockets - RippleRockets < rules.AiSalvo.Value / 2) RippleRockets = Mathf.Max(ammo - FirstRockets, 1);
        }

        /// <summary>The nearest point on the way to the group where no known air defense can shoot at the aircraft, if the rockets reach the group from there.</summary>
        private bool FindSafeLaunch(out float distance)
        {
            const float step = 150f;
            Vector3 way = Vector3.ProjectOnPlane(aircraft.GlobalPosition() - center, Vector3.up).normalized;
            for (distance = LaunchDistance; distance <= FarthestLaunch; distance += step)
                if (style.IsOutOfRange(center + way * distance)) return true;
            return false;
        }

        internal bool IsInRangeOfDefense => !style.IsOutOfRange(aircraft.GlobalPosition());

        /// <summary>A hill between the aircraft and the group stops the rockets.</summary>
        internal bool IsBlocked => impact.Valid && impact.Distance < ToAimPoint.magnitude * FreePart && Vector3.Angle(impact.DirectionFrom(aircraft), ToAimPoint) < CorrectionAngle;

        /// <summary>Seconds that the pilot needs from the impacts to the correction.</summary>
        internal float ReactionTime => Random.Range(0.4f, 1.2f) / style.Skill;

        /// <summary>The next ripple of the same run.</summary>
        internal void Prepare(int rockets)
        {
            RocketsLeft = rockets;
            Launched = false;
        }

        /// <summary>RKT-28</summary>
        internal void ImpactsSeen()
        {
            if (newImpacts) error *= ErrorAfterImpacts;
            newImpacts = false;
        }

        /// <summary>The direction for the nose, so that the impact point, and not the nose, is on the group.</summary>
        internal Vector3 Aim(WeaponStation station)
        {
            impact.Update(aircraft, station);
            if (AimsByDistance) return AimByDistance();
            Vector3 direction = Wander(ToAimPoint.normalized);
            if (!impact.Valid) return direction;
            Vector3 impactDirection = impact.DirectionFrom(aircraft);
            if (Vector3.Angle(impactDirection, direction) < CorrectionAngle)
                correction = Vector3.ClampMagnitude(correction + (direction - impactDirection) * (values.CorrectionSpeed * style.Skill * Time.fixedDeltaTime), LargestCorrection);
            return Quaternion.FromToRotation(impactDirection, aircraft.transform.forward) * direction + correction;
        }

        /// <summary>
        /// For a long shot with a raised nose. On such a flat view, the angle does not show if the rockets land too short.
        /// Thus the pilot raises the nose if the impact is too near, and lowers it if the impact is too far.
        /// </summary>
        private Vector3 AimByDistance()
        {
            const float noseForMeter = 0.0032f, flatShot = 2000f, lowestNose = -5f, highestNose = 16f, flat = 260f, lofted = 110f, gain = 0.9f, fastest = 4f; // Degrees, and degrees for each second
            Vector3 way = Vector3.ProjectOnPlane(ToAimPoint, Vector3.up), course = way.normalized;
            float metersForDegree = Mathf.Lerp(flat, lofted, Mathf.InverseLerp(flatShot, FarthestLaunch, way.magnitude)); // On a flat path, a small change of the nose is a large distance.
            if (!aimsFar)
            {
                aimsFar = true;
                nose = Mathf.Max(0f, (way.magnitude - flatShot) * noseForMeter);
                side = 0f;
            }
            if (impact.Valid || impact.TooFar)
            {
                float missing = impact.TooFar ? -metersForDegree * fastest : way.magnitude - ImpactWay.magnitude;
                nose = Mathf.Clamp(nose + Mathf.Clamp(missing / metersForDegree * gain, -fastest, fastest) * Time.fixedDeltaTime, lowestNose, highestNose);
                if (impact.Valid) side = Mathf.Clamp(side - Vector3.SignedAngle(course, ImpactWay, Vector3.up) * gain * Time.fixedDeltaTime, -fastest, fastest);
            }
            Vector3 level = Quaternion.AngleAxis(side, Vector3.up) * course;
            return Wander(Quaternion.AngleAxis(-nose, Vector3.Cross(Vector3.up, level)) * level);
        }

        private Vector3 ImpactWay => Vector3.ProjectOnPlane(impact.DirectionFrom(aircraft) * impact.Distance, Vector3.up);

        /// <summary>RKT-38: no person holds the nose completely still.</summary>
        private Vector3 Wander(Vector3 direction)
        {
            float size = 2f * (LeastWander + SkillWander * (1f - style.Skill)), time = wanderStart + Time.timeSinceLevelLoad * WanderSpeed;
            float up = (Mathf.PerlinNoise(time, 0f) - 0.5f) * size, side = (Mathf.PerlinNoise(0f, time) - 0.5f) * size;
            return Quaternion.AngleAxis(side, Vector3.up) * Quaternion.AngleAxis(up, Vector3.Cross(Vector3.up, direction)) * direction;
        }

        /// <param name="tolerance">1 is the usual limit.</param>
        internal bool IsOnTarget(RocketRules rules, float tolerance = 1f)
        {
            if (!impact.Valid) return false;
            Vector3 way = ToAimPoint;
            if (AimsByDistance)
            {
                float most = way.magnitude * values.RangePart * Mathf.Max(tolerance, Launched ? ContinueFactor : 1f);
                return (Vector3.ProjectOnPlane(way, Vector3.up) - ImpactWay).magnitude < most;
            }
            float limit = (values.LargestError + rules.CircleAngle * values.CirclePart * way.magnitude) * Mathf.Max(tolerance, Launched ? ContinueFactor : 1f);
            return Vector3.Angle(impact.DirectionFrom(aircraft), way) * Mathf.Deg2Rad * way.magnitude < limit;
        }

        internal void Fire(Pilot pilot, WeaponStation station)
        {
            int before = station.Ammo;
            pilot.Fire(); // Core examines the interval between two launches.
            int count = before - station.Ammo;
            RocketsLeft -= count;
            Launched |= count > 0;
            newImpacts |= count > 0;
        }

        /// <summary>The pilot turns away. The next run comes from a different direction. Near strong defenses, there is often no next run (RKT-37).</summary>
        internal void Break()
        {
            Vector3 heading = Vector3.ProjectOnPlane(ToAimPoint, Vector3.up).normalized;
            entry = FindEntry(heading);
            lastHeading = heading;
            if (Launched && Danger > DangerForOneRun && Random.value < Danger * (1.3f - style.Bravery)) style.Avoid(center, AvoidedRadius, AvoidedTime);
        }

        /// <summary>RKT-36: the best direction has few defenses, and hills that hide the approach. The pilot must see the group from the launch distance.</summary>
        private GlobalPosition FindEntry(Vector3 heading)
        {
            const float exposed = 0.5f, noView = 1f, longWay = 0.3f, chance = 0.25f, jitter = 10f, usualTurn = 80f;
            GlobalPosition best = center;
            float bestScore = float.MaxValue;
            foreach (float size in turns)
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 way = Quaternion.AngleAxis((size + Random.Range(-jitter, jitter)) * side, Vector3.up) * -heading;
                    float score = Random.value * chance + Mathf.Abs(size - usualTurn) / 180f * longWay;
                    foreach (float part in pathParts)
                    {
                        GlobalPosition point = center + way * (StartDistance * part);
                        score += (style.DangerAt(point) + (GroundView.CanSee(point, LowFlight, center) ? exposed : 0f)) / pathParts.Length;
                    }
                    if (!GroundView.CanSee(center + way * LaunchDistance, LaunchDistance * DiveSlope, center)) score += noView;
                    if (score >= bestScore) continue;
                    bestScore = score;
                    best = center + way * StartDistance;
                }
            return best;
        }

        /// <summary>
        /// The way to the next run. Near air defenses, the pilot first leaves their range on the shortest way, and then flies around it.
        /// </summary>
        internal GlobalPosition WayToEntry()
        {
            const float step = 30f;
            Vector3 fromCenter = Vector3.ProjectOnPlane(aircraft.GlobalPosition() - center, Vector3.up);
            if (Danger < DangerForBump) return entry;
            if (IsInRangeOfDefense) return center + fromCenter.normalized * (StartDistance * 2f);
            Vector3 toEntry = Vector3.ProjectOnPlane(entry - center, Vector3.up);
            return center + Vector3.RotateTowards(fromCenter.normalized, toEntry.normalized, step * Mathf.Deg2Rad, 0f) * StartDistance;
        }

        /// <summary>The aircraft is too near for a run. It flies straight away from the group.</summary>
        internal void MoveAway()
        {
            entry = center - Vector3.ProjectOnPlane(center - aircraft.GlobalPosition(), Vector3.up).normalized * StartDistance;
            lastHeading = null;
        }

        internal bool CanStartNextRun
        {
            get
            {
                Vector3 way = Vector3.ProjectOnPlane(center - aircraft.GlobalPosition(), Vector3.up);
                return way.magnitude > StartDistance * EntryPart && (lastHeading == null || Vector3.Angle(way, lastHeading.Value) > DifferentDirection);
            }
        }

        /// <summary>RKT-1: without a selected target, the launch is unguided.</summary>
        internal static void SelectTarget(Aircraft aircraft, Unit unit)
        {
            List<Unit> targets = aircraft.weaponManager.GetTargetList();
            if (unit == null ? targets.Count == 0 : targets.Count == 1 && targets[0] == unit) return;
            targets.Clear();
            if (unit != null) targets.Add(unit);
            aircraft.weaponManager.TargetListChanged();
        }
    }
}
