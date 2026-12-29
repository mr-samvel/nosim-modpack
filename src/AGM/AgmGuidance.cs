using System.Collections.Generic;
using HarmonyLib;
using NOSim.Core;
using UnityEngine;

namespace NOSim.AGM
{
    /// <summary>Guidance of one missile that an aircraft launched (agm.md, AGM-7 to AGM-14).</summary>
    public class AgmGuidance : MonoBehaviour, ILaserUser, IMissileStatus
    {
        private enum Phase { Laser, Search, Seeker }

        private const float CheckInterval = 0.1f;
        private const float HandoffWordTime = 2f;
        private const float SettleTime = 0.5f; // After the launch, the seeker needs a moment for its first examination.

        private static readonly Dictionary<OpticalSeeker, AgmGuidance> all = new Dictionary<OpticalSeeker, AgmGuidance>();
        private static readonly List<Unit> nearby = new List<Unit>();

        // The state of the seeker of the game. Our code writes it only before the seeker has its target.
        private static readonly AccessTools.FieldRef<OpticalSeeker, bool> useDatalink = AccessTools.FieldRefAccess<OpticalSeeker, bool>(nameof(useDatalink));
        private static readonly AccessTools.FieldRef<OpticalSeeker, bool> hasVisual = AccessTools.FieldRefAccess<OpticalSeeker, bool>(nameof(hasVisual));
        private static readonly AccessTools.FieldRef<OpticalSeeker, bool> targetObstructed = AccessTools.FieldRefAccess<OpticalSeeker, bool>(nameof(targetObstructed));
        private static readonly AccessTools.FieldRef<OpticalSeeker, float> lastOpticalCheck = AccessTools.FieldRefAccess<OpticalSeeker, float>(nameof(lastOpticalCheck));
        private static readonly AccessTools.FieldRef<OpticalSeeker, float> maxTargetSpeed = AccessTools.FieldRefAccess<OpticalSeeker, float>(nameof(maxTargetSpeed));
        private static readonly AccessTools.FieldRef<OpticalSeeker, GlobalPosition> knownPos = AccessTools.FieldRefAccess<OpticalSeeker, GlobalPosition>(nameof(knownPos));
        private static readonly AccessTools.FieldRef<OpticalSeeker, Vector3> knownVel = AccessTools.FieldRefAccess<OpticalSeeker, Vector3>(nameof(knownVel));
        private static readonly AccessTools.FieldRef<OpticalSeeker, Transform> targetTransform = AccessTools.FieldRefAccess<OpticalSeeker, Transform>(nameof(targetTransform));
        private static readonly AccessTools.FieldRef<MissileSeeker, Unit> targetUnit = AccessTools.FieldRefAccess<MissileSeeker, Unit>(nameof(targetUnit));

        private Missile missile;
        private OpticalSeeker seeker;
        private AgmRules rules;
        private SimAircraft launcher;
        private bool ofPlayer;

        private Phase phase = Phase.Seeker;
        private Unit initialTarget; // The laser of a teammate can guide the missile to this target only (CORE-13).
        private Unit current;
        private bool lased;
        private GlobalPosition lastPoint;
        private float lastCheck = -1000f, handoffTime = -1000f;

        internal static AgmGuidance Get(OpticalSeeker seeker) => all.TryGetValue(seeker, out AgmGuidance guidance) ? guidance : null;

        internal static void Attach(OpticalSeeker seeker, Missile missile, Unit target)
        {
            if (!(missile.owner is Aircraft aircraft) || !(Weapons.Get(missile.GetWeaponInfo()) is AgmRules rules)) return;
            AgmGuidance guidance = missile.gameObject.AddComponent<AgmGuidance>();
            guidance.Begin(seeker, missile, rules, aircraft, target);
            all[seeker] = guidance;
        }

        private void Begin(OpticalSeeker opticalSeeker, Missile thisMissile, AgmRules weaponRules, Aircraft aircraft, Unit target)
        {
            seeker = opticalSeeker;
            missile = thisMissile;
            rules = weaponRules;
            launcher = SimAircraft.Get(aircraft);
            ofPlayer = launcher.IsLocal;
            useDatalink(seeker) = false; // AGM-7
            if (target == null) return;

            initialTarget = current = target;
            lastPoint = target.GlobalPosition();
            knownPos(seeker) = lastPoint;
            if (rules.UsesLaser && DistanceTo(lastPoint) > rules.SeekerRange(missile.GetWeaponInfo(), target))
            {
                phase = Phase.Laser;
                launcher.AddLaserUser(this);
            }
            if (ofPlayer) MissileStatusPanel.Add(this);
        }

        private void OnDestroy()
        {
            if (!ReferenceEquals(seeker, null)) all.Remove(seeker);
        }

        /// <summary>Returns true if the seeker of the game controls the missile.</summary>
        internal bool Guide()
        {
            if (phase == Phase.Seeker) return true;
            bool check = Time.timeSinceLevelLoad - lastCheck > CheckInterval;
            if (check) lastCheck = Time.timeSinceLevelLoad;

            if (phase == Phase.Laser)
            {
                if (check) SetLased(FindLasedTarget());
                else if (lased && (current == null || current.disabled)) lased = false;
                if (check && DistanceTo(lastPoint) <= rules.SeekerRange(missile.GetWeaponInfo(), current)) StartSeekerPhase();
            }
            else if (check) SelectTarget();
            if (phase == Phase.Seeker) return true;

            if (lased) FollowLaser();
            else FlyToLastPoint(check);
            return false;
        }

        // ---- Laser phase ----

        private Unit FindLasedTarget()
        {
            Unit own = launcher != null && launcher.Aircraft != null && !launcher.Aircraft.disabled ? launcher.LasedTarget : null;
            if (own != null) return InLaserView(own) ? own : null; // CORE-12
            if (initialTarget != null && missile.NetworkHQ.IsTargetLased(initialTarget) && InLaserView(initialTarget)) return initialTarget;
            return null;
        }

        private bool InLaserView(Unit target) =>
            !target.disabled && AngleTo(target) < AgmPlugin.LaserViewAngle.Value && target.LineOfSight(missile.transform.position, Sensors.AnyDistance);

        private void SetLased(Unit target)
        {
            lased = target != null;
            if (!lased) return;
            if (target != current || targetTransform(seeker) == null) PointSeekerAt(target);
            current = target;
            lastPoint = target.GlobalPosition();
        }

        private void FollowLaser()
        {
            Transform aim = targetTransform(seeker);
            if (aim == null) aim = targetTransform(seeker) = current.transform;
            TargetCalc.GetLeadFromMaxTargetSpeed(current, aim, seeker.transform, knownPos(seeker), maxTargetSpeed(seeker), out GlobalPosition position, out Vector3 velocity);
            knownPos(seeker) = position;
            knownVel(seeker) = velocity;
            lastPoint = position;
            hasVisual(seeker) = true;
            targetObstructed(seeker) = false;
        }

        private void FlyToLastPoint(bool check)
        {
            knownPos(seeker) = lastPoint;
            knownVel(seeker) = Vector3.zero;
            hasVisual(seeker) = false;
            if (!check) return;
            // The game then flies the missile above the terrain that is in the way.
            Vector3 point = lastPoint.ToLocalPosition();
            targetObstructed(seeker) = Physics.Linecast(missile.transform.position, point, out RaycastHit hit, PhysicsLayers.StaticsMask)
                && !FastMath.InRange(hit.point, point, 30f);
        }

        // ---- Seeker phase ----

        private void StartSeekerPhase()
        {
            phase = Phase.Search;
            handoffTime = Time.timeSinceLevelLoad;
            if (ofPlayer) Sounds.Play(SoundCue.Handoff);
            SelectTarget();
        }

        /// <summary>AGM-13: the lased target, then the previous one, then the nearest enemy.</summary>
        private void SelectTarget()
        {
            Unit target = null;
            if (current != null && !current.disabled && Sees(current)
                && (lased || FastMath.InRange(current.GlobalPosition(), lastPoint, AgmPlugin.PreviousTargetDistance.Value + current.maxRadius))) target = current;
            lased = false;
            if (target == null) target = NearestEnemy();
            if (target == null) return;

            current = target;
            phase = Phase.Seeker;
            PointSeekerAt(target);
            knownPos(seeker) = target.GlobalPosition();
            knownVel(seeker) = target.rb != null ? target.rb.linearVelocity : Vector3.zero;
            hasVisual(seeker) = true;
            targetObstructed(seeker) = false;
            lastOpticalCheck(seeker) = Time.timeSinceLevelLoad;
        }

        private Unit NearestEnemy()
        {
            Unit nearest = null;
            float limit = AgmPlugin.SearchDistance.Value;
            BattlefieldGrid.GetUnitsInRangeNonAlloc(lastPoint, limit, nearby);
            foreach (Unit unit in nearby)
            {
                if (unit == null || unit.disabled || unit.NetworkHQ == null || unit.NetworkHQ == missile.NetworkHQ || !IsGroundTarget(unit)) continue;
                float distance = FastMath.Distance(unit.GlobalPosition(), lastPoint);
                if (distance >= limit || !Sees(unit)) continue;
                limit = distance;
                nearest = unit;
            }
            nearby.Clear();
            return nearest;
        }

        private static bool IsGroundTarget(Unit unit) =>
            unit is GroundVehicle || unit is Ship
            || (unit is Building && unit.definition is BuildingDefinition b && (b.buildingType == BuildingType.DEF || b.buildingType == BuildingType.RDR));

        private bool Sees(Unit target) =>
            DistanceTo(target.GlobalPosition()) <= rules.SeekerRange(missile.GetWeaponInfo(), target)
            && AngleTo(target) < 90f && target.LineOfSight(missile.transform.position, Sensors.AnyDistance);

        /// <summary>Sets the target in the game data. Air defenses ignore a missile that has no target.</summary>
        private void PointSeekerAt(Unit target)
        {
            targetUnit(seeker) = target;
            targetTransform(seeker) = target.maxRadius > 20f ? target.GetRandomPart() : target.transform;
            missile.SetTarget(target);
        }

        private float DistanceTo(GlobalPosition position) => FastMath.Distance(missile.GlobalPosition(), position);

        private float AngleTo(Unit target) => Vector3.Angle(target.transform.position - missile.transform.position, missile.transform.forward);

        // ---- Status for Core ----

        public bool Alive => this != null && missile != null && !missile.disabled;

        public Unit LaserTarget => Alive && phase == Phase.Laser ? current : null;

        public string Weapon => missile.GetWeaponInfo().weaponName.Trim();

        public Unit Target => current;

        public GuidanceCue Guidance
        {
            get
            {
                if (phase == Phase.Laser) return lased || missile.timeSinceSpawn < SettleTime ? AgmCues.Laser : AgmCues.LaserLost;
                if (Time.timeSinceLevelLoad - handoffTime < HandoffWordTime) return AgmCues.Handoff;
                return phase == Phase.Seeker && (hasVisual(seeker) || missile.timeSinceSpawn < SettleTime) ? AgmCues.Seeker : AgmCues.Search;
            }
        }

        public float Seconds
        {
            get
            {
                GlobalPosition goal = phase == Phase.Seeker ? knownPos(seeker) : lastPoint;
                float distance = DistanceTo(goal);
                Vector3 direction = (goal - missile.GlobalPosition()).normalized;
                if (phase == Phase.Laser) distance -= rules.SeekerRange(missile.GetWeaponInfo(), current);
                // Just after the launch the missile is slow, but it accelerates in a few seconds.
                float speed = Vector3.Dot(missile.rb.linearVelocity, direction);
                if (missile.EngineOn()) speed = Mathf.Max(speed, missile.GetWeaponInfo().GetMaxSpeed());
                return distance / Mathf.Max(speed, 50f);
            }
        }
    }

    [HarmonyPatch(typeof(OpticalSeeker), nameof(OpticalSeeker.Initialize))]
    internal static class AttachGuidance
    {
        private static void Postfix(OpticalSeeker __instance, Missile ___missile, Unit ___targetUnit) =>
            AgmGuidance.Attach(__instance, ___missile, ___targetUnit);
    }

    [HarmonyPatch(typeof(OpticalSeeker), PrivateMethod)]
    internal static class GuideBeforeHandoff
    {
        private const string PrivateMethod = "GetTargetParameters"; // The compiler cannot examine this name.

        private static bool Prefix(OpticalSeeker __instance)
        {
            AgmGuidance guidance = AgmGuidance.Get(__instance);
            return guidance == null || guidance.Guide();
        }
    }
}
