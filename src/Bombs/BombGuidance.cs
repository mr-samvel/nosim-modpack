using System.Collections.Generic;
using HarmonyLib;
using NOSim.Core;
using UnityEngine;

namespace NOSim.Bombs
{
    /// <summary>The flight of one bomb that an aircraft dropped (bombs.md, BMB-7 to BMB-29). It replaces the seekers of the game.</summary>
    internal sealed class BombGuidance : MonoBehaviour, ILaserUser, IMissileStatus
    {
        private enum Phase { Fall, Glide, Stored, Seeker, Laser }

        private const float CheckInterval = 0.1f, AimDistance = 1000f;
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

        private static readonly Dictionary<MissileSeeker, BombGuidance> all = new Dictionary<MissileSeeker, BombGuidance>();
        private static readonly Dictionary<Unit, BombGuidance> taken = new Dictionary<Unit, BombGuidance>(); // BMB-11
        private static readonly List<Unit> nearby = new List<Unit>();

        private static readonly AccessTools.FieldRef<Missile, float> currentFinArea = AccessTools.FieldRefAccess<Missile, float>(nameof(currentFinArea));
        private static readonly AccessTools.FieldRef<Missile, float> impactFuseDelay = AccessTools.FieldRefAccess<Missile, float>(nameof(impactFuseDelay));

        private Missile missile;
        private MissileSeeker seeker;
        private BombRules rules;
        private SimAircraft launcher;
        private Phase phase;
        private readonly List<Unit> selected = new List<Unit>(); // At the moment of the drop (BMB-10)
        private Unit target;
        private GlobalPosition place;
        private bool finsOpen, armed, isDud, isEmpty; // Empty: the seeker found nothing.
        private float fuseDelay, lastCheck = -1000f;

        private MissileFlight.Fall prediction;
        private float predictionStart, nextPrediction, impactTime = float.MaxValue; // Seconds after the drop
        private GlobalPosition impact;

        private LaserReceiver receiver;
        private bool lased, sawLaser;
        private float lastBang;
        private Vector3 bang;

        /// <summary>The last nuclear bomb of the player that is still in the air, or null.</summary>
        internal static BombGuidance Nuclear { get; private set; }

        internal static BombGuidance Get(MissileSeeker seeker) => all.TryGetValue(seeker, out BombGuidance guidance) ? guidance : null;

        internal static void Attach(MissileSeeker seeker, Missile missile)
        {
            if (!(missile.owner is Aircraft aircraft) || !(Weapons.Get(missile.GetWeaponInfo()) is BombRules rules)) return;
            BombGuidance guidance = missile.gameObject.AddComponent<BombGuidance>();
            all[seeker] = guidance;
            guidance.Begin(seeker, missile, rules, aircraft);
        }

        private void Begin(MissileSeeker bombSeeker, Missile thisMissile, BombRules bombRules, Aircraft aircraft)
        {
            seeker = bombSeeker;
            missile = thisMissile;
            rules = bombRules;
            launcher = SimAircraft.Get(aircraft);
            if (rules.ChangesBlast) Blast.Add(missile, rules);
            if (!UnitRegistry.TryGetUnit(missile.targetID, out target)) target = null;
            foreach (Unit unit in aircraft.weaponManager.GetTargetList())
                if (unit != null && !unit.disabled && unit.NetworkHQ != aircraft.NetworkHQ) selected.Add(unit);

            phase = Phase.Fall;
            if (rules.IsStored)
            {
                phase = rules.Glides ? Phase.Glide : Phase.Stored;
                if (!DropComputer.Get(aircraft).TakeStoredPlace(out place) && (target == null || !missile.NetworkHQ.TryGetKnownPosition(target, out place)))
                    place = missile.GlobalPosition() + missile.rb.linearVelocity * AimDistance;
                place += Vector3.up * rules.Airburst;
            }
            // In the game, the fins open faster with more frames per second. The impact point must not depend on that.
            if (!rules.Glides) currentFinArea(missile) = missile.GetFinArea();
            fuseDelay = impactFuseDelay(missile);
            if (rules.FollowsLaser)
            {
                receiver = new LaserReceiver(missile, launcher, target);
                if (target != null) launcher.AddLaserUser(this);
            }
            Take(target);
            if (!launcher.IsLocal) return;
            MissileStatusPanel.Add(this);
            if (rules.Type == BombType.Unguided) Nuclear = this;
        }

        private void OnDestroy()
        {
            if (!ReferenceEquals(seeker, null)) all.Remove(seeker);
            if (!ReferenceEquals(missile, null)) Blast.Remove(missile);
            Take(null);
            if (Nuclear == this) Nuclear = null;
        }

        /// <summary>The seeker of the game calls it in each physics step.</summary>
        internal void Guide()
        {
            OpenAndArm();
            if (missile.disabled) return;
            if (!rules.Glides) Predict();
            bool check = Time.timeSinceLevelLoad - lastCheck > CheckInterval;
            if (check) lastCheck = Time.timeSinceLevelLoad;
            switch (phase)
            {
                case Phase.Fall:
                    Fall();
                    if (rules.Type == BombType.Seeker && !isEmpty && Left <= BombsPlugin.SeekerTime.Value) StartSeeker(impact);
                    else if (rules.Type == BombType.Laser && Left <= BombsPlugin.LaserTime.Value) phase = Phase.Laser;
                    break;
                case Phase.Glide: Glide(check); break;
                case Phase.Stored: FlyToStoredPlace(check); break;
                case Phase.Seeker: FollowTarget(); break;
                case Phase.Laser: FollowLaser(check); break;
            }
            if (fuseDelay > 0f && check && Left < FuseTime) SetFuse();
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

        private void StartSeeker(GlobalPosition center)
        {
            Unit found = Choose(center, AreaRadius, selected, this, true);
            if (found == null)
            {
                isEmpty = true; // BMB-12: the bomb continues as before.
                target = null;
                Take(null);
                return;
            }
            target = found;
            Take(target);
            place = target.GlobalPosition();
            phase = Phase.Seeker;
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
                if (unit == null || unit.disabled || unit.NetworkHQ == null || unit.NetworkHQ == own) return;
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
            BattlefieldGrid.GetUnitsInRangeNonAlloc(center, radius * 2f, nearby);
            foreach (Unit unit in nearby) if (unit is GroundVehicle || unit is Ship || UnitTypes.IsEmplacementOrRadar(unit)) Examine(unit);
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

        private void FollowTarget()
        {
            if (target == null || target.disabled) Hit(place, Vector3.zero);
            else
            {
                place = target.GlobalPosition();
                Hit(place, target.rb != null ? target.rb.linearVelocity : Vector3.zero);
            }
        }

        // ---- Steering ----

        /// <summary>BMB-7: the fins only turn the nose into the direction of flight.</summary>
        private void Fall() => SetNose(MissileFlight.TurnToPath(missile.transform.rotation, missile.rb.linearVelocity, Time.fixedDeltaTime));

        private void SetNose(Quaternion attitude)
        {
            missile.transform.rotation = attitude;
            missile.rb.rotation = attitude;
            missile.rb.angularVelocity = Vector3.zero;
            // The steering of the game then has nothing to correct.
            missile.SetAimpoint(missile.GlobalPosition() + missile.transform.forward * AimDistance, Vector3.zero);
        }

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

        private void Glide(bool check)
        {
            Vector3 way = place - missile.GlobalPosition(), velocity = missile.rb.linearVelocity;
            float speed = Mathf.Max(missile.speed, 1f), time = way.magnitude / speed;
            impactTime = missile.timeSinceSpawn + time;
            if (rules.Type == BombType.Submunitions && check) SelectForSubmunitions(way.magnitude);
            if (missile.timeSinceSpawn < rules.FinDelay)
            {
                Fall();
                return;
            }
            if (rules.Type == BombType.Seeker && !isEmpty && time <= BombsPlugin.SeekerTime.Value)
            {
                StartSeeker(place);
                if (phase == Phase.Seeker) return;
            }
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

        private void FlyToStoredPlace(bool check)
        {
            if (missile.timeSinceSpawn < FreeAfterDrop)
            {
                Fall();
                return;
            }
            Vector3 way = place - missile.GlobalPosition();
            float time = way.magnitude / Mathf.Max(missile.speed, 1f);
            if (receiver != null && time <= BombsPlugin.LaserTime.Value && check) LookForLaser(); // BMB-24
            Vector3 goalVelocity = lased && target != null && target.rb != null ? target.rb.linearVelocity : Vector3.zero;
            if (lased && target != null) place = target.GlobalPosition();
            way.y = 0f;
            bool dives = rules.Type == BombType.Stored && time > SteepUntil;
            Hit(dives ? place + Vector3.up * Mathf.Min(way.magnitude * SteepPart, SteepLimit) : place, goalVelocity);
        }

        // ---- Laser ----

        private void LookForLaser()
        {
            Unit seen = receiver.FindTarget(LaserViewAngle);
            lased = seen != null;
            if (!lased) return;
            sawLaser = true;
            if (seen == target) return;
            target = seen; // CORE-12
            Take(target);
        }

        private void FollowLaser(bool check)
        {
            if (check) LookForLaser();
            else if (lased && (target == null || target.disabled)) lased = false;
            if (!sawLaser)
            {
                Fall(); // BMB-22
                return;
            }
            Vector3 goalVelocity = Vector3.zero;
            if (lased)
            {
                place = target.GlobalPosition();
                goalVelocity = target.rb != null ? target.rb.linearVelocity : Vector3.zero;
            }
            Vector3 miss = MissOf(place, goalVelocity, out float time);
            if (time < BangEnd)
            {
                Hit(place, goalVelocity);
                return;
            }
            // BMB-21: the fins move fully or not at all.
            if (Time.timeSinceLevelLoad - lastBang > BangTime)
            {
                lastBang = Time.timeSinceLevelLoad;
                bang = Vector3.ProjectOnPlane(miss, missile.rb.linearVelocity.normalized);
                if (bang.magnitude < BangTolerance) bang = Vector3.zero;
            }
            Steer(bang.normalized * FullForce, bang == Vector3.zero ? 0f : rules.Flight.StrongestAngle * BangPart);
        }

        // ---- Status for Core and for the sight ----

        public bool Alive => this != null && missile != null && !missile.disabled;

        public Unit LaserTarget => Alive && !(sawLaser && !lased && rules.Type != BombType.Laser) ? target : null;

        public string Weapon => missile.GetWeaponInfo().weaponName.Trim();

        public Unit Target => target;

        public GuidanceCue Guidance
        {
            get
            {
                if (rules.Type == BombType.Unguided) return BombCues.Burst;
                switch (phase)
                {
                    case Phase.Glide: return BombCues.Glide;
                    case Phase.Seeker: return BombCues.Seeker;
                    case Phase.Stored: return lased ? GuidanceCue.Laser : rules.IsStored ? BombCues.Guided : BombCues.Fall;
                    case Phase.Laser: return lased ? GuidanceCue.Laser : GuidanceCue.NoLaser;
                    default: return rules.Type == BombType.Laser ? BombCues.LaserIn : BombCues.Fall;
                }
            }
        }

        public float Seconds
        {
            get
            {
                if (impactTime == float.MaxValue) return 0f;
                if (rules.Type == BombType.Unguided) return Mathf.Max(Left, rules.ArmDelay - missile.timeSinceSpawn);
                return phase == Phase.Fall && rules.Type == BombType.Laser ? Left - BombsPlugin.LaserTime.Value : Left;
            }
        }

        /// <summary>For the escape from a nuclear bomb (BMB-29).</summary>
        internal float DistanceTo(Aircraft aircraft)
        {
            Vector3 way = (impactTime == float.MaxValue ? missile.GlobalPosition() : impact) - aircraft.GlobalPosition();
            return way.magnitude;
        }

        internal float SafeDistance => rules.SafeDistance;
    }

    [HarmonyPatch(typeof(OpticalSeekerBomb), nameof(OpticalSeekerBomb.Initialize))]
    internal static class AttachToFreeFallBomb
    {
        private static void Postfix(OpticalSeekerBomb __instance, Missile ___missile) => BombGuidance.Attach(__instance, ___missile);
    }

    [HarmonyPatch(typeof(OpticalSeeker), nameof(OpticalSeeker.Initialize))]
    internal static class AttachToGlideBomb
    {
        private static void Postfix(OpticalSeeker __instance, Missile ___missile) => BombGuidance.Attach(__instance, ___missile);
    }

    [HarmonyPatch(typeof(OpticalSeekerBomb), nameof(OpticalSeekerBomb.Seek))]
    internal static class GuideFreeFallBomb
    {
        internal static bool Prefix(MissileSeeker __instance)
        {
            BombGuidance guidance = BombGuidance.Get(__instance);
            if (guidance == null) return true;
            guidance.Guide();
            return false;
        }
    }

    [HarmonyPatch(typeof(OpticalSeeker), nameof(OpticalSeeker.Seek))]
    internal static class GuideGlideBomb
    {
        private static bool Prefix(MissileSeeker __instance) => GuideFreeFallBomb.Prefix(__instance);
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
