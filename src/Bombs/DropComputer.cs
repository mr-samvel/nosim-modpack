using System.Collections.Generic;
using NOSim.Core;
using UnityEngine;

namespace NOSim.Bombs
{
    /// <summary>
    /// The computer of one aircraft that decides when a bomb must drop (BMB-1 to BMB-6, BMB-13, BMB-16 and BMB-34).
    /// The player and the AI use the same computer.
    /// </summary>
    internal sealed class DropComputer : MonoBehaviour
    {
        internal enum DropMode
        {
            /// <summary>CCIP: the bomb drops when the pilot presses the trigger.</summary>
            Dive,
            /// <summary>CCRP: the computer drops the bomb while the pilot holds the trigger.</summary>
            Level,
            /// <summary>The bomb glides to its target, so the moment of the drop is not important.</summary>
            Glide
        }

        /// <summary>One selected target.</summary>
        internal struct Aim
        {
            internal Unit Unit;
            internal GlobalPosition Place;
            /// <summary>Meters between the target and the point where a bomb lands now, along the path and to the side of it.</summary>
            internal float Along, Side;
            internal float Distance;
            internal bool InReach;
        }

        private const float LongestFall = 120f, CalculationInterval = 0.1f, LongestDistance = 60000f;
        private const int StepSize = 3, StepsPerFrame = 120;
        private const float NewRate = 0.5f, LargestRate = 1500f; // Meters for each second. A larger rate is an error of the calculation.
        private const float OldResult = 1f;                      // Seconds
        private const float DiveStart = -10f, DiveEnd = -8f;     // Degrees of the path
        private const float FirstWait = 0.3f;     // A short press drops one bomb.
        private const float AfterLastTarget = 1f; // BMB-13: the pilot has this time to release the trigger.
        private const float NewPass = 1500f;      // Meters. The target can get one more bomb in the next pass.
        private const int BomberLoad = 24; // Bombs
        private const float AiPatience = 3.5f;    // Seconds that an AI pilot waits for the correct moment. Then the pilot of the game turns away.
        private const float SteadyTurn = 0.2f;    // Radians for each second. An AI pilot does not drop bombs in a fast turn or roll.
        private const float TurnLoad = 1.5f;      // For the distance that a glide bomb loses in a turn, in g
        private const float ShortestGlide = 800f, LongestView = 30000f, SlowestClosing = 20f;

        private static readonly Dictionary<Aircraft, DropComputer> all = new Dictionary<Aircraft, DropComputer>();

        private readonly LaunchRail rail = new LaunchRail();
        private readonly ImpactPoint impact = new ImpactPoint
        {
            Limits = new MissileFlight.Limits { Distance = LongestDistance, Time = LongestFall, StepSize = StepSize }
        };
        private readonly GlideRange glide = new GlideRange();
        private readonly LoftPlan loft = new LoftPlan();
        private readonly List<Aim> aims = new List<Aim>();
        private readonly Dictionary<Unit, int> served = new Dictionary<Unit, int>();
        private readonly Queue<(GlobalPosition Place, float Time)> storedPlaces = new Queue<(GlobalPosition, float)>();

        private Aircraft aircraft;
        private SimAircraft sim;
        private WeaponStation station;
        private BombRules rules;
        private int frame = -1;

        // The last calculation of a level drop
        private MissileFlight.Fall fall;
        private float startTime, resultTime = -1000f;
        private GlobalPosition startPlace;
        private Vector3 reach, reachRate; // From the aircraft to the impact point, on the ground
        private Vector3 endVelocity;
        private float reachAltitude, nextAltitude;
        private int nextAim = -1;

        private int droppedInPress;
        private bool lastHadTarget;
        private float lastDrop = -1000f;
        private float aiUntil = -1000f, aiError;

        internal DropMode Mode { get; private set; }
        internal ImpactPoint Impact => impact;
        internal LoftPlan Loft => loft;
        internal IReadOnlyList<Aim> Aims => aims;
        internal float FallTime { get; private set; }
        internal Vector3 EndVelocity => Mode == DropMode.Dive ? impact.EndVelocity : endVelocity;
        internal float GlideDistance => glide.Result;
        /// <summary>The place where the nose points, for a glide bomb without a target.</summary>
        internal GlobalPosition? NosePlace { get; private set; }

        internal static DropComputer Get(Aircraft aircraft)
        {
            if (all.TryGetValue(aircraft, out DropComputer computer) && computer != null) return computer;
            computer = aircraft.gameObject.AddComponent<DropComputer>();
            computer.aircraft = aircraft;
            computer.sim = SimAircraft.Get(aircraft);
            all[aircraft] = computer;
            return computer;
        }

        private void OnDestroy()
        {
            if (!ReferenceEquals(aircraft, null)) all.Remove(aircraft);
        }

        // ---- Results ----

        /// <summary>The next target on the path, if the calculation is complete.</summary>
        internal bool TryGetNext(out Aim aim)
        {
            aim = nextAim >= 0 ? aims[nextAim] : default;
            return nextAim >= 0;
        }

        internal bool HasSolution => Time.timeSinceLevelLoad - resultTime < OldResult;

        /// <summary>Seconds until the drop for this target. It is negative after the correct moment.</summary>
        internal float TimeToDrop(in Aim aim) => WayToDrop(aim) / ClosingSpeed;

        /// <summary>Meters until the drop.</summary>
        private float WayToDrop(in Aim aim) => sim.IsLocal ? aim.Along : aim.Along + aiError + DelayInRow(aim) * ClosingSpeed;

        private float ClosingSpeed => Mathf.Max(Vector3.Dot(aircraft.rb.linearVelocity + reachRate, Path), SlowestClosing);

        /// <summary>The direction of flight on the ground.</summary>
        internal Vector3 Path
        {
            get
            {
                Vector3 velocity = aircraft.rb.linearVelocity;
                velocity.y = 0f;
                return velocity.sqrMagnitude > 1f ? velocity.normalized : Vector3.ProjectOnPlane(aircraft.transform.forward, Vector3.up).normalized;
            }
        }

        /// <summary>From the aircraft to the point where a bomb lands now, on the ground.</summary>
        internal Vector3 ReachNow => reach + reachRate * (Time.timeSinceLevelLoad - resultTime);

        internal int TargetsLeft
        {
            get
            {
                int count = 0;
                foreach (Aim aim in aims) if (aim.InReach && !IsServed(aim)) count++;
                return count;
            }
        }

        /// <summary>BMB-6</summary>
        internal bool TooLow => rules != null && rules.HasImpactFuse && !rules.Glides && FallTime > 0f && FallTime < rules.ArmDelay;

        // ---- Calculation ----

        internal void Refresh(WeaponStation newStation, BombRules newRules)
        {
            if (frame == Time.frameCount) return;
            frame = Time.frameCount;
            if (station != newStation)
            {
                station = newStation;
                rules = newRules;
                served.Clear();
                glide.Reset();
                ForgetResults();
            }
            ReadTargets();
            FindMode();
            nextAim = -1;
            switch (Mode)
            {
                case DropMode.Dive:
                    impact.Update(aircraft, station);
                    FallTime = impact.Valid ? impact.Duration : 0f;
                    break;
                case DropMode.Level:
                    Calculate();
                    if (HasSolution) CompareTargets();
                    if (sim.IsLocal) loft.Update(aircraft, rail, station, rules, this);
                    break;
                case DropMode.Glide:
                    FindGlideTargets();
                    break;
            }
        }

        private void ForgetResults()
        {
            fall = null;
            resultTime = -1000f;
            FallTime = 0f;
            loft.Reset();
        }

        /// <summary>BMB-4: the datalink is sufficient.</summary>
        private void ReadTargets()
        {
            aims.Clear();
            foreach (Unit unit in aircraft.weaponManager.GetTargetList())
            {
                if (unit == null || unit.disabled || unit.NetworkHQ == aircraft.NetworkHQ || !aircraft.NetworkHQ.TryGetKnownPosition(unit, out GlobalPosition place)) continue;
                aims.Add(new Aim { Unit = unit, Place = place, Distance = FastMath.Distance(place, aircraft.GlobalPosition()) });
            }
        }

        private void FindMode()
        {
            DropMode now = DropMode.Glide;
            if (!rules.Glides)
            {
                Vector3 velocity = aircraft.rb.linearVelocity;
                float path = Mathf.Asin(Mathf.Clamp(velocity.y / Mathf.Max(velocity.magnitude, 1f), -1f, 1f)) * Mathf.Rad2Deg;
                bool dives = path < (Mode == DropMode.Dive ? DiveEnd : DiveStart) && sim.IsLocal; // An AI pilot always uses the computer.
                now = aims.Count == 0 || dives ? DropMode.Dive : DropMode.Level;
            }
            if (now == Mode) return;
            Mode = now;
            ForgetResults();
        }

        private void Calculate()
        {
            float now = Time.timeSinceLevelLoad;
            if (fall == null && now - startTime >= CalculationInterval)
            {
                if (!HasSolution) nextAltitude = aims[0].Place.y + rules.Airburst;
                startTime = now;
                startPlace = aircraft.GlobalPosition();
                fall = rules.Flight.Begin(aircraft, rail.Next(aircraft, station), new MissileFlight.Limits { Distance = LongestDistance, Time = LongestFall, StepSize = StepSize, Altitude = nextAltitude });
            }
            if (fall == null || !fall.Advance(StepsPerFrame)) return;
            if (fall.Hits)
            {
                Vector3 newReach = fall.Impact - startPlace;
                newReach.y = 0f;
                float time = startTime - resultTime;
                Vector3 rate = (newReach - reach) / Mathf.Max(time, Time.fixedDeltaTime);
                reachRate = time > OldResult || rate.magnitude > LargestRate ? Vector3.zero : Vector3.Lerp(reachRate, rate, NewRate);
                reach = newReach;
                reachAltitude = fall.Impact.y;
                endVelocity = fall.EndVelocity;
                FallTime = fall.Duration;
                resultTime = startTime;
            }
            fall = null;
        }

        private void CompareTargets()
        {
            Vector3 path = Path, side = new Vector3(path.z, 0f, -path.x), point = ReachNow;
            Vector3 fallOfEnd = endVelocity / Mathf.Max(-endVelocity.y, 1f); // Meters to the side for each meter down
            fallOfEnd.y = 0f;
            float best = float.MaxValue, bestSide = float.MaxValue;
            int nearestSide = -1;
            GlobalPosition own = aircraft.GlobalPosition();
            for (int i = 0; i < aims.Count; i++)
            {
                Aim aim = aims[i];
                Vector3 way = aim.Place - own - point + fallOfEnd * (aim.Place.y + rules.Airburst - reachAltitude);
                aim.Along = Vector3.Dot(way, path);
                aim.Side = Vector3.Dot(way, side);
                aim.InReach = Mathf.Abs(aim.Side) <= rules.SideLimit;
                aims[i] = aim;
                if (aim.Along > NewPass) served.Remove(aim.Unit);
                if (IsServed(aim) || IsTooLate(WayToDrop(aim))) continue;
                if (aim.InReach && aim.Along < best)
                {
                    best = aim.Along;
                    nextAim = i;
                }
                if (Mathf.Abs(aim.Side) >= bestSide) continue;
                bestSide = Mathf.Abs(aim.Side);
                nearestSide = i;
            }
            if (nextAim < 0) nextAim = nearestSide; // The pilot can still turn to this target.
            if (nextAim >= 0) nextAltitude = aims[nextAim].Place.y + rules.Airburst;
        }

        // ---- Glide bombs ----

        private void FindGlideTargets()
        {
            float altitude = 0f;
            if (aims.Count > 0) altitude = aims[0].Place.y;
            else
            {
                FindNosePlace();
                if (NosePlace.HasValue) altitude = NosePlace.Value.y;
            }
            glide.Update(rules.Flight, aircraft, altitude);
            bool oldAttack = Time.timeSinceLevelLoad - lastDrop > AiPatience;
            for (int i = 0; i < aims.Count; i++)
            {
                Aim aim = aims[i];
                aim.InReach = CanGlideTo(aim.Place);
                aims[i] = aim;
                if (oldAttack) served.Remove(aim.Unit);
                if (aim.InReach && nextAim < 0 && !IsServed(aim)) nextAim = i;
            }
        }

        internal bool CanGlideTo(GlobalPosition place)
        {
            Vector3 way = place - aircraft.GlobalPosition();
            way.y = 0f;
            float distance = way.magnitude, speed = aircraft.speed;
            float turn = Vector3.Angle(way, Path) * Mathf.Deg2Rad * speed * speed / (TurnLoad * -Physics.gravity.y);
            return distance > ShortestGlide && distance + turn < glide.Result;
        }

        private void FindNosePlace()
        {
            Vector3 nose = aircraft.transform.forward, start = aircraft.transform.position + nose * MissileFlight.ClearOfAircraft;
            NosePlace = Physics.Raycast(start, nose, out RaycastHit hit, LongestView, PhysicsLayers.StaticsMask) ? hit.point.ToGlobalPosition() : (GlobalPosition?)null;
        }

        // ---- Trigger ----

        internal void Pull(WeaponStation newStation, BombRules newRules, in TriggerPull pull)
        {
            if (!sim.IsLocal)
            {
                StartAiAttack(newStation, newRules);
                return;
            }
            Refresh(newStation, newRules);
            if (pull.Starts) droppedInPress = 0;
            if (pull.Held < rules.HoldTime || (droppedInPress > 0 && !rules.Ripples) || !station.Ready()) return;
            float wait = Time.timeSinceLevelLoad - lastDrop;
            bool ripple = droppedInPress > 0 && pull.Held > FirstWait && wait >= rules.Interval;
            switch (Mode)
            {
                case DropMode.Dive:
                    if (droppedInPress == 0 || ripple) DropInDive();
                    break;
                case DropMode.Level:
                    if (DropIfDue()) break;
                    if (ripple && TargetsLeft == 0 && wait >= (lastHadTarget ? AfterLastTarget : rules.Interval)) Drop(null, null);
                    break;
                case DropMode.Glide:
                    if (droppedInPress == 0 || ripple) DropGlide();
                    break;
            }
        }

        private void DropInDive()
        {
            GlobalPosition? place = impact.Valid ? impact.PositionFrom(aircraft).ToGlobalPosition() : (GlobalPosition?)null;
            Unit target = null;
            // The seeker of a PAB looks at the selection itself. The other bombs need their target now.
            bool needsTarget = rules.Type == BombType.Laser || rules.Type == BombType.Stored;
            if (needsTarget && aims.Count > 0 && place.HasValue && FastMath.InRange(aims[0].Place, place.Value, rules.SideLimit * 2f))
            {
                target = aims[0].Unit;
                place = aims[0].Place;
            }
            Drop(target, place);
        }

        private bool DropIfDue()
        {
            if (!TryGetNext(out Aim aim) || !aim.InReach || !IsDue(aim)) return false;
            DropAt(aim);
            return true;
        }

        private bool IsDue(in Aim aim)
        {
            float way = WayToDrop(aim);
            return way <= ClosingSpeed * Time.deltaTime / 2f && !IsTooLate(way);
        }

        /// <summary>The bomb cannot correct a larger error.</summary>
        private bool IsTooLate(float wayToDrop) => wayToDrop < -rules.SideLimit;

        /// <summary>If an AI pilot wants some bombs for one target, the middle of the row falls on the target.</summary>
        private float DelayInRow(in Aim aim)
        {
            served.TryGetValue(aim.Unit, out int dropped);
            return (dropped - (AiBombsFor(aim.Unit) - 1) / 2f) * rules.Interval;
        }

        /// <summary>BMB-33: an AI pilot drops a row, because it also makes errors. The list of the game can contain a target more than one time.</summary>
        private int AiBombsFor(Unit unit)
        {
            int count = 0;
            foreach (Aim aim in aims) if (aim.Unit == unit) count++;
            return rules.Ripples && !rules.Glides ? Mathf.Max(count, station.FullAmmo >= BomberLoad ? BombsPlugin.AiLongRow.Value : BombsPlugin.AiRow.Value) : count;
        }

        private void DropAt(in Aim aim)
        {
            served[aim.Unit] = served.TryGetValue(aim.Unit, out int count) ? count + 1 : 1;
            Drop(aim.Unit, aim.Place);
        }

        private bool IsServed(in Aim aim)
        {
            // An AI pilot of the game selects a full group, also with a bomb for one target.
            if (!sim.IsLocal && !rules.Ripples && served.Count > 0) return true;
            return served.TryGetValue(aim.Unit, out int count) && (sim.IsLocal || count >= AiBombsFor(aim.Unit));
        }

        private void DropGlide()
        {
            if (TryGetNext(out Aim aim)) DropAt(aim);
            else if (aims.Count == 0 && NosePlace.HasValue && CanGlideTo(NosePlace.Value)) Drop(null, NosePlace);
        }

        private void Drop(Unit target, GlobalPosition? place)
        {
            lastDrop = Time.timeSinceLevelLoad;
            lastHadTarget = target != null;
            droppedInPress++;
            if (rules.IsStored) storedPlaces.Enqueue((place ?? aircraft.GlobalPosition() + ReachNow, lastDrop));
            sim.Launch(station, 1, target);
        }

        /// <summary>BMB-14: the position that the computer gave to the next bomb. The bombs leave the aircraft in the sequence of the drops.</summary>
        internal bool TakeStoredPlace(out GlobalPosition place)
        {
            const float longestDelay = 10f; // A bomb that did not leave the aircraft must not change the next ones.
            while (storedPlaces.Count > 0)
            {
                (GlobalPosition stored, float time) = storedPlaces.Dequeue();
                if (Time.timeSinceLevelLoad - time > longestDelay) continue;
                place = stored;
                return true;
            }
            place = default;
            return false;
        }

        // ---- AI pilots ----

        /// <summary>BMB-31 and BMB-36: the AI pilot of the game wants to drop now. The computer waits for the correct moment, and adds an error.</summary>
        private void StartAiAttack(WeaponStation newStation, BombRules newRules)
        {
            Refresh(newStation, newRules);
            if (Time.timeSinceLevelLoad < aiUntil) return;
            served.Clear(); // A new attack
            aiUntil = Time.timeSinceLevelLoad + AiPatience;
            aiError = AiAim.RandomError(aircraft, BombsPlugin.AiError.Value);
        }

        private void Update()
        {
            if (sim == null || sim.IsLocal || Time.timeSinceLevelLoad > aiUntil || aircraft.disabled) return;
            if (aircraft.weaponManager.currentWeaponStation != station || station.Ammo <= 0)
            {
                aiUntil = -1000f;
                return;
            }
            Refresh(station, rules);
            if (!station.Ready() || Time.timeSinceLevelLoad - lastDrop < rules.Interval || !AiCanGuide()) return;
            if (Mode == DropMode.Glide) DropGlide();
            else if (aircraft.rb.angularVelocity.magnitude < SteadyTurn) DropIfDue();
        }

        /// <summary>BMB-32</summary>
        private bool AiCanGuide() => rules.Type != BombType.Laser || aircraft.GetLaserDesignator() != null || (aims.Count > 0 && aircraft.NetworkHQ.IsTargetLased(aims[0].Unit));
    }
}
