using System.Collections.Generic;
using NOSim.Core;
using UnityEngine;

namespace NOSim.Bombs
{
    /// <summary>
    /// The computer of one aircraft that decides when a bomb must drop (BMB-1 to BMB-6, BMB-13, BMB-16 and BMB-34).
    /// The player and the AI use the same computer.
    /// </summary>
    internal sealed class DropComputer : AircraftPart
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

        /// <summary>How the aircraft flies to its next target (BMB-40 and BMB-41).</summary>
        internal struct Approach
        {
            internal bool Valid;
            internal Aim Aim;
            /// <summary>The bomb can reach the target if the aircraft continues on this course.</summary>
            internal bool OnCourse;
            /// <summary>The drop is near, or a glide bomb can reach the target now.</summary>
            internal bool InWindow;
            internal bool TooClose;
            /// <summary>Degrees to the target. Positive is to the right.</summary>
            internal float Turn;
            /// <summary>Meters to the target, and meters until the drop is possible.</summary>
            internal float Distance, Missing;
            /// <summary>Meters to the nearest and to the farthest target that did not get a bomb.</summary>
            internal float Nearest, Farthest;
        }

        private const float CourseTolerance = 5f, GlideTolerance = 15f; // Degrees
        private const float SmallestGlideGain = 1.15f, KeepLoft = 0.97f; // BMB-43

        private const float LongestFall = 120f, CalculationInterval = 0.1f, LongestDistance = 60000f;
        private const int StepSize = 3, StepsPerFrame = 120;
        private const float NewRate = 0.5f, LargestRate = 1500f; // Meters for each second. A larger rate is an error of the calculation.
        private const float OldResult = 1f;                      // Seconds
        private const float DiveStart = -10f, DiveEnd = -8f;     // Degrees of the path
        private const float FirstWait = 0.3f;     // A short press drops one bomb.
        private const float NewPass = 1500f;      // Meters. The target can get one more bomb in the next pass.
        private const int BomberLoad = 24; // Bombs
        private const float AiPatience = 3.5f;    // Seconds that an AI pilot waits for the correct moment. Then the pilot of the game turns away.
        private const float SteadyTurn = 0.2f;    // Radians for each second. An AI pilot does not drop bombs in a fast turn or roll.
        private const float TurnLoad = 1.5f;      // For the distance that a glide bomb loses in a turn, in g
        internal const float ShortestGlide = 800f;
        private const float LongestView = 30000f, SlowestClosing = 20f;

        private readonly LaunchRail rail = new LaunchRail();
        private readonly ImpactPoint impact = new ImpactPoint
        {
            Limits = new MissileFlight.Limits { Distance = LongestDistance, Time = LongestFall, StepSize = StepSize }
        };
        private readonly GlideRange glide = new GlideRange();
        private readonly LoftPlan loft = new LoftPlan();
        private readonly LoftFall loftFall = new LoftFall();
        private readonly GlideRange loftGlide = new GlideRange();
        private readonly List<Aim> aims = new List<Aim>();
        private readonly Dictionary<Unit, int> served = new Dictionary<Unit, int>();
        private readonly Queue<(GlobalPosition Place, float Time)> storedPlaces = new Queue<(GlobalPosition, float)>();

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

        private const float PressEnds = 0.1f; // Seconds without a call from the trigger
        private float lastPull = -1000f;
        private int lastPullFrame = -1000;
        private DropMode pressMode; // BMB-39
        private bool pressIsLoft;   // BMB-42
        private Approach approach;
        private float levelWindow; // Meters. Nearer than this, the player can drop without a loft.

        private int droppedInPress;
        private float lastDrop = -1000f;
        private float aiUntil = -1000f, aiError;

        internal DropMode Mode { get; private set; }
        internal ImpactPoint Impact => impact;
        internal LoftPlan Loft => loft;
        internal IReadOnlyList<Aim> Aims => aims;
        internal float FallTime { get; private set; }
        internal Vector3 EndVelocity => Mode == DropMode.Dive ? impact.EndVelocity : endVelocity;
        internal ref readonly Approach Next => ref approach;
        /// <summary>Meters on the ground that a bomb reaches if it drops now.</summary>
        internal float Reach => Mode == DropMode.Glide ? glide.Result : ReachNow.magnitude;
        /// <summary>The same with a loft, or 0 if a loft does not help.</summary>
        internal float LoftReach { get; private set; }
        /// <summary>The place where the nose points, for a glide bomb without a target.</summary>
        internal GlobalPosition? NosePlace { get; private set; }

        internal static DropComputer Get(Aircraft aircraft) => Of<DropComputer>(aircraft);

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
        private float WayToDrop(in Aim aim) => Sim.IsLocal ? aim.Along : aim.Along + aiError + DelayInRow(aim) * ClosingSpeed;

        private float ClosingSpeed => Mathf.Max(Vector3.Dot(Aircraft.rb.linearVelocity + reachRate, Path), SlowestClosing);

        /// <summary>The direction of flight on the ground.</summary>
        internal Vector3 Path
        {
            get
            {
                Vector3 velocity = Aircraft.rb.linearVelocity;
                velocity.y = 0f;
                return velocity.sqrMagnitude > 1f ? velocity.normalized : Vector3.ProjectOnPlane(Aircraft.transform.forward, Vector3.up).normalized;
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
        internal bool TooLow => FuseMargin < 0f;

        /// <summary>HUD-9: how much longer than its arming time the bomb falls, in seconds. In a dive, this is also approximately the time until the bomb is too low.</summary>
        internal float FuseMargin => rules != null && rules.HasImpactFuse && !rules.Glides && FallTime > 0f ? FallTime - rules.ArmDelay : float.MaxValue;

        /// <summary>HUD-3: a loft is possible now, or in the same time in which the HUD shows a level drop.</summary>
        internal bool CanLoft => approach.OnCourse && LoftReach > 0f && loft.Seconds <= BombsPlugin.FullTime.Value;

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
                loftGlide.Reset();
                ForgetResults();
            }
            ReadTargets();
            FindMode();
            nextAim = -1;
            switch (Mode)
            {
                case DropMode.Dive:
                    impact.Update(Aircraft, station);
                    FallTime = impact.Valid ? impact.Duration : 0f;
                    break;
                case DropMode.Level:
                    Calculate();
                    if (HasSolution) CompareTargets();
                    break;
                case DropMode.Glide:
                    FindGlideTargets();
                    break;
            }
            if (!Sim.IsLocal) return;
            FindApproach();
            UpdateLoft();
        }

        private void ForgetResults()
        {
            fall = null;
            resultTime = -1000f;
            FallTime = 0f;
            loft.Reset();
            loftFall.Reset();
            LoftReach = 0f;
        }

        /// <summary>BMB-4: the datalink is sufficient.</summary>
        private void ReadTargets()
        {
            aims.Clear();
            foreach (Unit unit in Aircraft.weaponManager.GetTargetList())
            {
                if (!TargetSearch.IsPossible(unit, Aircraft.NetworkHQ) || !Aircraft.NetworkHQ.TryGetKnownPosition(unit, out GlobalPosition place)) continue;
                aims.Add(new Aim { Unit = unit, Place = place, Distance = FastMath.Distance(place, Aircraft.GlobalPosition()) });
            }
        }

        private void FindMode()
        {
            DropMode now = DropMode.Glide;
            if (!rules.Glides)
            {
                Vector3 velocity = Aircraft.rb.linearVelocity;
                float path = Mathf.Asin(Mathf.Clamp(velocity.y / Mathf.Max(velocity.magnitude, 1f), -1f, 1f)) * Mathf.Rad2Deg;
                bool dives = path < (Mode == DropMode.Dive ? DiveEnd : DiveStart) && Sim.IsLocal; // An AI pilot always uses the computer.
                now = aims.Count == 0 || dives ? DropMode.Dive : DropMode.Level;
            }
            if (now == Mode || (IsPressed && !rules.Glides && (Mode == DropMode.Dive || aims.Count > 0))) return;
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
                startPlace = Aircraft.GlobalPosition();
                fall = rules.Flight.Begin(Aircraft, rail.Next(Aircraft, station), new MissileFlight.Limits { Distance = LongestDistance, Time = LongestFall, StepSize = StepSize, Altitude = nextAltitude });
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
            GlobalPosition own = Aircraft.GlobalPosition();
            for (int i = 0; i < aims.Count; i++)
            {
                Aim aim = aims[i];
                Vector3 way = aim.Place - own - point + fallOfEnd * (aim.Place.y + rules.Airburst - reachAltitude);
                aim.Along = Vector3.Dot(way, path);
                aim.Side = Vector3.Dot(way, side);
                aim.InReach = Mathf.Abs(aim.Side) <= rules.SideLimit;
                aims[i] = aim;
                if (aim.Along > NewPass && !IsPressed) served.Remove(aim.Unit);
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

        // ---- Approach and loft ----

        private void FindApproach()
        {
            approach = default;
            if (Mode == DropMode.Dive || (Mode == DropMode.Level && !HasSolution)) return;
            int index = nextAim >= 0 ? nextAim : NearestAim();
            if (index < 0) return;
            approach.Valid = true;
            Aim aim = approach.Aim = aims[index];
            Vector3 way = aim.Place - Aircraft.GlobalPosition();
            way.y = 0f;
            approach.Distance = way.magnitude;
            FindTargetSpan();
            approach.Turn = Vector3.SignedAngle(Path, way, Vector3.up);
            if (Mode == DropMode.Glide)
            {
                approach.InWindow = aim.InReach;
                approach.TooClose = approach.Distance <= ShortestGlide;
                approach.OnCourse = aim.InReach || Mathf.Abs(approach.Turn) <= GlideTolerance;
                approach.Missing = approach.Distance + TurnLoss(way) - glide.Result;
                return;
            }
            if (nextAim < 0) return; // The aircraft already passed the target.
            approach.Turn = Mathf.Atan2(aim.Side, Mathf.Max(approach.Distance, 1f)) * Mathf.Rad2Deg; // With the wind
            approach.OnCourse = Mathf.Abs(aim.Side) <= rules.SideLimit + Mathf.Max(aim.Along, 0f) * Mathf.Tan(CourseTolerance * Mathf.Deg2Rad);
            approach.InWindow = approach.OnCourse && TimeToDrop(aim) <= BombsPlugin.FullTime.Value;
            approach.Missing = aim.Along;
        }

        private void FindTargetSpan()
        {
            approach.Nearest = approach.Farthest = approach.Distance;
            foreach (Aim aim in aims)
            {
                if (IsServed(aim)) continue;
                Vector3 way = aim.Place - Aircraft.GlobalPosition();
                way.y = 0f;
                approach.Nearest = Mathf.Min(approach.Nearest, way.magnitude);
                approach.Farthest = Mathf.Max(approach.Farthest, way.magnitude);
            }
        }

        private int NearestAim()
        {
            int nearest = -1;
            for (int i = 0; i < aims.Count; i++)
                if (!IsServed(aims[i]) && (nearest < 0 || aims[i].Distance < aims[nearest].Distance)) nearest = i;
            return nearest;
        }

        private void UpdateLoft()
        {
            Vector3 velocity = Aircraft.rb.linearVelocity;
            float speed = Mathf.Max(velocity.magnitude, 1f), climb = Mathf.Asin(Mathf.Clamp(velocity.y / speed, -1f, 1f)) * Mathf.Rad2Deg;
            if (!approach.Valid) LoftReach = 0f;
            else if (!loft.IsPulling)
            {
                levelWindow = Reach + (Mode == DropMode.Level ? BombsPlugin.FullTime.Value * speed : 0f);
                FindLoftReach(speed);
            }
            bool wanted = pressIsLoft && IsPressed && droppedInPress == 0 && LoftReach > 0f && approach.OnCourse;
            loft.Update(wanted, (approach.Distance - LoftReach) / speed, climb, approach.Distance < levelWindow);
        }

        /// <summary>A loft helps if the pull-up starts before the window for a level drop, or if a glide bomb goes much farther.</summary>
        private void FindLoftReach(float speed)
        {
            float altitude = approach.Aim.Place.y + rules.Airburst, result, needed = levelWindow;
            if (Mode == DropMode.Glide)
            {
                loftGlide.Update(rules.Flight, Aircraft, altitude, afterPullUp: true);
                result = loftGlide.Result;
                needed *= SmallestGlideGain;
            }
            else
            {
                loftFall.Update(Aircraft, rail, station, rules, altitude);
                result = loftFall.Result;
            }
            LoftReach = result > needed * (LoftReach > 0f ? KeepLoft : 1f) ? result : 0f;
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
            glide.Update(rules.Flight, Aircraft, altitude);
            bool oldAttack = Time.timeSinceLevelLoad - lastDrop > AiPatience && !IsPressed; // BMB-16: one bomb for each target in one press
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
            Vector3 way = place - Aircraft.GlobalPosition();
            way.y = 0f;
            return way.magnitude > ShortestGlide && way.magnitude + TurnLoss(way) < glide.Result;
        }

        /// <summary>The distance that a bomb loses while it turns into this direction.</summary>
        private float TurnLoss(Vector3 way) =>
            Vector3.Angle(way, Path) * Mathf.Deg2Rad * Aircraft.speed * Aircraft.speed / (TurnLoad * -Physics.gravity.y);

        private void FindNosePlace()
        {
            Vector3 nose = Aircraft.transform.forward, start = Aircraft.transform.position + nose * MissileFlight.ClearOfAircraft;
            NosePlace = Physics.Raycast(start, nose, out RaycastHit hit, LongestView, PhysicsLayers.StaticsMask) ? hit.point.ToGlobalPosition() : (GlobalPosition?)null;
        }

        // ---- Trigger ----

        /// <summary>A slow frame does not end the press.</summary>
        private bool IsPressed => Sim.IsLocal && (Time.timeSinceLevelLoad - lastPull < PressEnds || Time.frameCount - lastPullFrame <= 1);

        internal void Pull(WeaponStation newStation, BombRules newRules, in TriggerPull pull)
        {
            if (!Sim.IsLocal)
            {
                StartAiAttack(newStation, newRules);
                return;
            }
            Refresh(newStation, newRules);
            lastPull = Time.timeSinceLevelLoad;
            lastPullFrame = Time.frameCount;
            if (pull.Starts)
            {
                droppedInPress = 0;
                pressMode = Mode;
                pressIsLoft = approach.Valid && !approach.InWindow;
            }
            if (Mode != pressMode) return;
            if (pull.Held < rules.HoldTime || (droppedInPress > 0 && !rules.Ripples) || !station.Ready()) return;
            float wait = Time.timeSinceLevelLoad - lastDrop;
            bool ripple = droppedInPress > 0 && pull.Held > FirstWait && wait >= rules.Interval;
            switch (Mode)
            {
                case DropMode.Dive:
                    if (droppedInPress == 0 || ripple) DropInDive();
                    break;
                case DropMode.Level:
                    DropIfDue(); // BMB-13: one bomb for each target
                    break;
                case DropMode.Glide:
                    if (droppedInPress == 0 || ripple) DropGlide();
                    break;
            }
        }

        private void DropInDive()
        {
            GlobalPosition? place = impact.Valid ? impact.PositionFrom(Aircraft).ToGlobalPosition() : (GlobalPosition?)null;
            Unit target = null;
            // The seeker of a PAB looks at the selection itself. The other bombs need their target now.
            bool needsTarget = rules.Type == BombType.Laser || rules.Type == BombType.Stored;
            if (needsTarget && aims.Count > 0 && place.HasValue && FastMath.InRange(aims[0].Place, place.Value, rules.SideLimit * 2f))
            {
                target = aims[0].Unit;
                place = aims[0].Place;
            }
            if (place.HasValue || !rules.IsStored) Drop(target, place); // A bomb with a stored position cannot leave without one.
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
            if (!Sim.IsLocal && !rules.Ripples && served.Count > 0) return true;
            return served.TryGetValue(aim.Unit, out int count) && (Sim.IsLocal || count >= AiBombsFor(aim.Unit));
        }

        private void DropGlide()
        {
            if (TryGetNext(out Aim aim)) DropAt(aim);
            else if (aims.Count == 0 && NosePlace.HasValue && CanGlideTo(NosePlace.Value)) Drop(null, NosePlace);
        }

        private void Drop(Unit target, GlobalPosition? place)
        {
            lastDrop = Time.timeSinceLevelLoad;
            droppedInPress++;
            if (rules.IsStored) storedPlaces.Enqueue((place ?? Aircraft.GlobalPosition() + ReachNow, lastDrop));
            Sim.Launch(station, 1, target);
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
            aiError = AiAim.RandomError(Aircraft, BombsPlugin.AiError.Value);
        }

        private void Update()
        {
            if (Sim == null || Sim.IsLocal || Time.timeSinceLevelLoad > aiUntil || Aircraft.disabled) return;
            if (Aircraft.weaponManager.currentWeaponStation != station || station.Ammo <= 0)
            {
                aiUntil = -1000f;
                return;
            }
            Refresh(station, rules);
            if (!station.Ready() || Time.timeSinceLevelLoad - lastDrop < rules.Interval || !AiCanGuide()) return;
            if (Mode == DropMode.Glide) DropGlide();
            else if (Aircraft.rb.angularVelocity.magnitude < SteadyTurn) DropIfDue();
        }

        /// <summary>BMB-32</summary>
        private bool AiCanGuide() => rules.Type != BombType.Laser || Aircraft.GetLaserDesignator() != null || (aims.Count > 0 && Aircraft.NetworkHQ.IsTargetLased(aims[0].Unit));
    }
}
