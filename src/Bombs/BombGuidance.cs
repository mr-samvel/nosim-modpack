using System.Collections.Generic;
using HarmonyLib;
using NOSim.Core;
using UnityEngine;

namespace NOSim.Bombs
{
    /// <summary>The flight of one bomb that an aircraft dropped (bombs.md, BMB-7 to BMB-29). It replaces the seekers of the game.</summary>
    internal sealed class BombGuidance : WeaponGuidance
    {
        private const float LongestFall = 180f, LongestDistance = 100000f;
        private const int StepSize = 3, StepsAtOnce = 60;
        private const float TurnRate = 120f;        // Degrees for each second
        private const float Gain = 3f;              // Of the correction. This is the usual value of a missile.
        private const float ShortestTime = 0.25f;       // Seconds. Without a limit, the bomb turns too much immediately before the impact.
        private const float LaserViewAngle = 45f;
        private const float FreeAfterDrop = 0.5f;   // Seconds before a bomb with a stored position steers
        private const float SteepPart = 0.2f, SteepLimit = 300f, SteepUntil = 3f; // BMB-23: the bomb first flies to a point above the target.
        private const float DiveSlope = 20f, DiveTime = 8f; // A glide bomb then flies directly to its aim point.
        private const float SideLoad = 15f, SideGain = 0.5f, LevelGain = 0.8f; // The turns of a glide bomb
        private const float BangTime = 0.12f, BangPart = 0.5f, BangTolerance = 3f, BangEnd = 0.6f; // BMB-21
        private const float FullForce = 1000f; // m/s². More than the fins can give.
        private const float FuseTime = 1f;

        private static readonly Dictionary<Unit, BombGuidance> taken = new Dictionary<Unit, BombGuidance>(); // BMB-11
        private static readonly List<Unit> nearby = new List<Unit>();

        private static readonly AccessTools.FieldRef<Missile, float> impactFuseDelay = AccessTools.FieldRefAccess<Missile, float>(nameof(impactFuseDelay));

        private BombRules rules;
        private readonly List<Unit> selected = new List<Unit>(); // At the moment of the drop (BMB-10)
        private GlobalPosition place;
        private bool finsOpen, armed, isDud, isEmpty; // Empty: the seeker found nothing.
        private float fuseDelay;

        private MissileFlight.Fall prediction;
        private float predictionStart, nextPrediction, impactTime = float.MaxValue; // Seconds after the drop
        private GlobalPosition impact;

        /// <summary>The last nuclear bomb of the player that is still in the air, or null.</summary>
        internal static BombGuidance Nuclear { get; private set; }

        protected override GuidancePhase Begin(WeaponRules weaponRules, MissileSeeker seeker)
        {
            rules = (BombRules)weaponRules;
            if (rules.KillDistances.ChangeSomething) Blast.Add(missile, rules.KillDistances);
            if (!UnitRegistry.TryGetUnit(missile.targetID, out target)) target = null;
            TargetSearch.Selected(launcher.Aircraft, selected);
            fuseDelay = impactFuseDelay(missile);
            if (rules.IsStored) FindStoredPlace();
            if (!rules.Glides) OpenFinsNow();
            if (rules.FollowsLaser)
            {
                ReceiveLaser(target);
                if (target != null) launcher.AddLaserUser(this);
            }
            Take(target);
            ShowStatus();
            if (launcher.IsLocal && rules.Type == BombType.Unguided) Nuclear = this;

            if (rules.Glides) return new GlidePhase(this);
            return rules.IsStored ? new StoredPhase(this) : (GuidancePhase)new BallisticPhase(this);
        }

        private void FindStoredPlace()
        {
            if (!DropComputer.Get(launcher.Aircraft).TakeStoredPlace(out place) && (target == null || !missile.NetworkHQ.TryGetKnownPosition(target, out place)))
                place = missile.GlobalPosition() + missile.rb.linearVelocity * AimDistance;
            place += Vector3.up * rules.Airburst;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            Take(null);
            if (Nuclear == this) Nuclear = null;
        }

        protected override bool Guide()
        {
            OpenAndArm();
            if (missile.disabled) return false;
            if (!rules.Glides) Predict();
            base.Guide();
            if (fuseDelay > 0f && IsCheck && Left < FuseTime) SetFuse();
            return false;
        }

        // ---- Phases ----

        private sealed class BallisticPhase : FallPhase<BombGuidance>
        {
            internal BallisticPhase(BombGuidance weapon) : base(weapon) { }

            private BombType Type => weapon.rules.Type;

            public override GuidanceCue Cue => Type == BombType.Unguided ? BombCues.Burst : Type == BombType.Laser ? BombCues.LaserIn : BombCues.Fall;

            public override float Seconds
            {
                get
                {
                    if (Type == BombType.Unguided) return Mathf.Max(weapon.Left, weapon.rules.ArmDelay - weapon.missile.timeSinceSpawn);
                    return Type == BombType.Laser ? weapon.Left - BombsPlugin.LaserTime.Value : weapon.Left;
                }
            }

            protected override GuidancePhase FindNext()
            {
                if (Type == BombType.Laser && weapon.Left <= BombsPlugin.LaserTime.Value) return new LaserPhase(weapon);
                bool looks = Type == BombType.Seeker && !weapon.isEmpty && weapon.Left <= BombsPlugin.SeekerTime.Value;
                return looks && weapon.FindSeekerTarget(weapon.impact) ? new SeekerPhase(weapon) : null;
            }
        }

        /// <summary>The bomb glides to its stored position.</summary>
        private sealed class GlidePhase : GuidancePhase<BombGuidance>
        {
            internal GlidePhase(BombGuidance weapon) : base(weapon) { }

            public override GuidanceCue Cue => BombCues.Glide;
            public override float Seconds => weapon.Left;

            public override GuidancePhase Update()
            {
                Vector3 way = weapon.place - weapon.missile.GlobalPosition();
                float time = way.magnitude / Mathf.Max(weapon.missile.speed, 1f);
                weapon.impactTime = weapon.missile.timeSinceSpawn + time;
                if (weapon.rules.Type == BombType.Submunitions && weapon.IsCheck) weapon.SelectForSubmunitions(way.magnitude);
                if (weapon.missile.timeSinceSpawn < weapon.rules.FinDelay)
                {
                    weapon.Fall();
                    return this;
                }
                bool looks = weapon.rules.Type == BombType.Seeker && !weapon.isEmpty && time <= BombsPlugin.SeekerTime.Value;
                if (looks && weapon.FindSeekerTarget(weapon.place)) return new SeekerPhase(weapon);
                weapon.Glide(way, time);
                return this;
            }
        }

        /// <summary>The bomb falls and corrects its path to its stored position. It can also follow a laser (BMB-24).</summary>
        private sealed class StoredPhase : GuidancePhase<BombGuidance>
        {
            internal StoredPhase(BombGuidance weapon) : base(weapon) { }

            public override GuidanceCue Cue => weapon.lased ? GuidanceCue.Laser : BombCues.Guided;
            public override float Seconds => weapon.Left;

            public override GuidancePhase Update()
            {
                if (weapon.missile.timeSinceSpawn < FreeAfterDrop) weapon.Fall();
                else weapon.FlyToStoredPlace();
                return this;
            }
        }

        /// <summary>The seeker of the bomb sees its target.</summary>
        private sealed class SeekerPhase : GuidancePhase<BombGuidance>
        {
            internal SeekerPhase(BombGuidance weapon) : base(weapon) { }

            public override GuidanceCue Cue => GuidanceCue.Seeker;
            public override float Seconds => weapon.Left;

            public override GuidancePhase Update()
            {
                bool alive = weapon.target != null && !weapon.target.disabled;
                if (alive) weapon.place = weapon.target.GlobalPosition();
                weapon.Hit(weapon.place, alive ? VelocityOf(weapon.target) : Vector3.zero);
                return this;
            }
        }

        private sealed class LaserPhase : GuidancePhase<BombGuidance>
        {
            private float lastBang;
            private Vector3 bang;

            internal LaserPhase(BombGuidance weapon) : base(weapon) { }

            public override GuidanceCue Cue => weapon.LaserCue;
            public override float Seconds => weapon.Left;

            public override GuidancePhase Update()
            {
                weapon.UpdateLaser(LaserViewAngle);
                if (weapon.sawLaser) Follow();
                else weapon.Fall(); // BMB-22
                return this;
            }

            private void Follow()
            {
                if (weapon.lased) weapon.place = weapon.target.GlobalPosition();
                Vector3 goalVelocity = weapon.lased ? VelocityOf(weapon.target) : Vector3.zero;
                Vector3 miss = weapon.MissOf(weapon.place, goalVelocity, out float time);
                if (time < BangEnd)
                {
                    weapon.Hit(weapon.place, goalVelocity);
                    return;
                }
                // BMB-21: the fins move fully or not at all.
                if (Time.timeSinceLevelLoad - lastBang > BangTime)
                {
                    lastBang = Time.timeSinceLevelLoad;
                    bang = Vector3.ProjectOnPlane(miss, weapon.missile.rb.linearVelocity.normalized);
                    if (bang.magnitude < BangTolerance) bang = Vector3.zero;
                }
                weapon.Steer(bang.normalized * FullForce, bang == Vector3.zero ? 0f : weapon.rules.Flight.StrongestAngle * BangPart);
            }
        }

        protected override void OnLaser(Unit seen)
        {
            if (seen != target) Take(seen); // CORE-12
        }

        // ---- Parts of the bomb ----

        /// <summary>BMB-6: a bomb that hits the ground before its fuse is ready does not explode later.</summary>
        private void OnCollisionEnter()
        {
            if (!armed && missile != null && missile.IsTangible()) isDud = true;
        }

        private void OpenAndArm()
        {
            float time = missile.timeSinceSpawn;
            if (!finsOpen && time > rules.FinDelay)
            {
                finsOpen = true;
                missile.DeployFins();
            }
            if (!missile.IsTangible() && time > rules.TangibleDelay) missile.SetTangible(true);
            if (rules.AltitudeFuse > 0f) missile.UpdateRadarAlt();
            if (!armed && !isDud && time > rules.ArmDelay && (rules.AltitudeFuse <= 0f || missile.radarAlt < rules.AltitudeFuse))
            {
                armed = true;
                missile.Arm();
            }
            const float onGround = 2f;
            if (armed && rules.AltitudeFuse > 0f && missile.radarAlt < rules.AltitudeFuse) missile.Detonate(Vector3.up, false, missile.radarAlt < onGround);
        }

        /// <summary>BMB-25: the explosion waits only in a structure.</summary>
        private void SetFuse()
        {
            Vector3 from = missile.transform.position, way = missile.rb.linearVelocity * FuseTime;
            bool structure = Physics.Linecast(from, from + way, out RaycastHit hit, PhysicsLayers.OnlySolid) && hit.collider.GetComponentInParent<Building>() != null;
            impactFuseDelay(missile) = structure ? fuseDelay : 0f;
        }

        // ---- Prediction ----

        /// <summary>Seconds until the impact.</summary>
        private float Left => impactTime - missile.timeSinceSpawn;

        /// <summary>Calculates the impact point after the drop, and again when half of the time is over.</summary>
        private void Predict()
        {
            float time = missile.timeSinceSpawn;
            if (prediction == null)
            {
                if (time < nextPrediction) return;
                predictionStart = time;
                prediction = rules.Flight.Begin(null, new LaunchState { Position = missile.transform.position, Attitude = missile.transform.rotation, Velocity = missile.rb.linearVelocity },
                    new MissileFlight.Limits { Distance = LongestDistance, Time = LongestFall, StepSize = StepSize });
            }
            if (!prediction.Advance(StepsAtOnce)) return;
            if (prediction.Hits)
            {
                bool first = impactTime == float.MaxValue;
                impact = prediction.Impact;
                impactTime = predictionStart + prediction.Duration;
                if (first && rules.Type == BombType.Seeker) PlanTarget();
            }
            prediction = null;
            const float soonest = 0.5f;
            nextPrediction = time + Mathf.Max(Left / 2f, soonest);
        }

        /// <summary>The defenses shoot only at bombs with a target. Thus the bomb has one in the game data before its seeker starts.</summary>
        private void PlanTarget()
        {
            Unit planned = Choose(impact, AreaRadius, selected, this, false);
            if (planned == null && target != null) return;
            target = planned;
            Take(target);
        }

        private float AreaRadius => rules.CorrectionRadius(missile.speed, missile.GlobalPosition().y);

        // ---- Seeker ----

        /// <summary>The seeker looks one time. Returns false if it finds nothing.</summary>
        private bool FindSeekerTarget(GlobalPosition center)
        {
            target = Choose(center, AreaRadius, selected, this, true);
            Take(target);
            isEmpty = target == null; // BMB-12: the bomb continues as before.
            return !isEmpty;
        }

        /// <summary>BMB-8, BMB-10 and BMB-11. The HUD uses the same function, with the positions that the player knows.</summary>
        /// <param name="see">The bomb must see the unit now.</param>
        internal static Unit Choose(GlobalPosition center, float radius, List<Unit> selected, BombGuidance bomb, bool see, FactionHQ side = null)
        {
            Unit free = null, other = null;
            float nearestFree = float.MaxValue, nearestOther = float.MaxValue;
            FactionHQ own = bomb != null ? bomb.missile.NetworkHQ : side;
            void Examine(Unit unit)
            {
                if (!TargetSearch.IsEnemy(unit, own)) return;
                GlobalPosition place = default;
                if (bomb == null && !own.TryGetKnownPosition(unit, out place)) return;
                if (bomb != null) place = unit.GlobalPosition();
                Vector3 way = place - center;
                way.y = 0f;
                float distance = Mathf.Max(way.magnitude - (unit is Building || unit is Ship ? unit.maxRadius : 0f), 0f);
                if (distance > radius || (see && !unit.LineOfSight(bomb.missile.transform.position, Sensors.AnyDistance))) return;
                bool isTaken = taken.TryGetValue(unit, out BombGuidance user) && user != null && user != bomb && user.Alive;
                if (!isTaken && distance < nearestFree)
                {
                    nearestFree = distance;
                    free = unit;
                }
                else if (isTaken && distance < nearestOther)
                {
                    nearestOther = distance;
                    other = unit;
                }
            }
            foreach (Unit unit in selected) Examine(unit);
            if (free != null) return free;
            TargetSearch.EnemiesOnGround(center, radius * 2f, own, nearby);
            foreach (Unit unit in nearby) Examine(unit);
            nearby.Clear();
            return free != null ? free : other;
        }

        private Unit takenByThis;

        private void Take(Unit unit)
        {
            if (!ReferenceEquals(takenByThis, null) && taken.TryGetValue(takenByThis, out BombGuidance user) && user == this) taken.Remove(takenByThis);
            takenByThis = unit;
            if (unit != null) taken[unit] = this;
            if (missile != null && !missile.disabled) missile.SetTarget(unit);
        }

        // ---- Steering ----

        /// <summary>How far the bomb misses the goal if it does not steer, and the time until then.</summary>
        private Vector3 MissOf(GlobalPosition goal, Vector3 goalVelocity, out float time)
        {
            Vector3 way = goal - missile.GlobalPosition(), velocity = missile.rb.linearVelocity;
            time = Mathf.Max(way.magnitude / Mathf.Max(missile.speed, 1f), ShortestTime);
            return way + goalVelocity * time - velocity * time - Physics.gravity * (0.5f * time * time);
        }

        /// <summary>Corrects the path a little in each step, so that the bomb hits the goal.</summary>
        private void Hit(GlobalPosition goal, Vector3 goalVelocity)
        {
            Vector3 miss = MissOf(goal, goalVelocity, out float time);
            Steer(miss * (Gain / (time * time)), rules.Flight.StrongestAngle);
        }

        /// <summary>Turns the nose, so that the lift of the bomb gives this acceleration across its path.</summary>
        private void Steer(Vector3 acceleration, float largestAngle)
        {
            Vector3 velocity = missile.rb.linearVelocity, direction = velocity.normalized;
            Vector3 across = Vector3.ProjectOnPlane(acceleration, direction);
            float angle = Mathf.Min(rules.Flight.AngleFor(across.magnitude * rules.Flight.Mass, missile.speed, missile.GlobalPosition().y), largestAngle);
            Vector3 nose = across.sqrMagnitude > 1e-4f ? Vector3.RotateTowards(direction, across.normalized, angle, 0f) : direction;
            SetNose(Quaternion.RotateTowards(missile.transform.rotation, Quaternion.LookRotation(nose, missile.transform.up), TurnRate * Time.fixedDeltaTime));
        }

        // ---- Glide ----

        private void Glide(Vector3 way, float time)
        {
            Vector3 velocity = missile.rb.linearVelocity;
            float speed = Mathf.Max(missile.speed, 1f);
            float slope = -Mathf.Asin(Mathf.Clamp(way.y / Mathf.Max(way.magnitude, 1f), -1f, 1f)) * Mathf.Rad2Deg;
            if (slope > DiveSlope || time < DiveTime)
            {
                Hit(place, Vector3.zero);
                return;
            }
            // Level until the best glide angle, then this angle. In a climb, the bomb uses no lift.
            float gravity = -Physics.gravity.y, climb = Mathf.Asin(Mathf.Clamp(velocity.y / speed, -1f, 1f));
            float up = climb > 0f ? 0f : gravity * Mathf.Cos(climb) - LevelGain * speed * climb;
            Vector3 flat = new Vector3(velocity.x, 0f, velocity.z), goal = new Vector3(way.x, 0f, way.z);
            float turn = Vector3.SignedAngle(flat, goal, Vector3.up) * Mathf.Deg2Rad;
            Vector3 right = Vector3.Cross(Vector3.up, flat).normalized;
            float side = Mathf.Clamp(turn * speed * SideGain, -SideLoad, SideLoad);
            Vector3 lift = Vector3.ProjectOnPlane(Vector3.up, velocity / speed).normalized * up + right * side;
            float largest = Mathf.Lerp(rules.Flight.BestGlideAngle, rules.Flight.StrongestAngle, Mathf.Abs(side) / SideLoad);
            Steer(lift, largest);
        }

        /// <summary>BMB-26: the bomb opens near its stored position, also if its target went away.</summary>
        private void SelectForSubmunitions(float distance)
        {
            const float early = 1000f;
            if (distance > rules.OpenDistance + early) return;
            if (target != null && !target.disabled && FastMath.InRange(target.GlobalPosition(), place, rules.SearchArea)) return;
            Unit found = Choose(place, rules.SearchArea, selected, this, false);
            if (found == null) return;
            target = found;
            Take(target);
        }

        // ---- Stored position ----

        private void FlyToStoredPlace()
        {
            Vector3 way = place - missile.GlobalPosition();
            float time = way.magnitude / Mathf.Max(missile.speed, 1f);
            if (IsCheck && time <= BombsPlugin.LaserTime.Value) LookForLaser(LaserViewAngle);
            Vector3 goalVelocity = lased ? VelocityOf(target) : Vector3.zero;
            if (lased && target != null) place = target.GlobalPosition();
            way.y = 0f;
            bool dives = rules.Type == BombType.Stored && time > SteepUntil;
            Hit(dives ? place + Vector3.up * Mathf.Min(way.magnitude * SteepPart, SteepLimit) : place, goalVelocity);
        }

        // ---- Status for Core and for the sight ----

        public override Unit LaserTarget => Alive && !(sawLaser && !lased && rules.Type != BombType.Laser) ? target : null;

        public override float Seconds => impactTime == float.MaxValue ? 0f : base.Seconds;

        /// <summary>For the escape from a nuclear bomb (BMB-29).</summary>
        internal float DistanceTo(Aircraft aircraft)
        {
            Vector3 way = (impactTime == float.MaxValue ? missile.GlobalPosition() : impact) - aircraft.GlobalPosition();
            return way.magnitude;
        }

        internal float SafeDistance => rules.SafeDistance;
    }

    /// <summary>BMB-38: the game keeps the body of a destroyed bomb for 2 seconds. The other bombs of the row must not hit it.</summary>
    [HarmonyPatch(typeof(Missile), nameof(Missile.Detonate))]
    internal static class RemoveBody
    {
        private static void Postfix(Missile __instance)
        {
            if (__instance.TryGetComponent(out BombGuidance _)) __instance.SetTangible(false);
        }
    }
}
