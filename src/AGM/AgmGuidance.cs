using System.Collections.Generic;
using HarmonyLib;
using NOSim.Core;
using UnityEngine;

namespace NOSim.AGM
{
    /// <summary>Guidance of one missile that an aircraft launched (agm.md, AGM-7 to AGM-14).</summary>
    public class AgmGuidance : WeaponGuidance
    {
        private const float HandoffWordTime = 2f;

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

        private OpticalSeeker seeker;
        private AgmRules rules;
        private GlobalPosition lastPoint;
        private float handoffTime = -1000f;

        protected override GuidancePhase Begin(WeaponRules weaponRules, MissileSeeker opticalSeeker)
        {
            seeker = (OpticalSeeker)opticalSeeker;
            rules = (AgmRules)weaponRules;
            useDatalink(seeker) = false; // AGM-7
            target = targetUnit(seeker);
            if (target == null) return new SeekerPhase(this);

            lastPoint = target.GlobalPosition();
            knownPos(seeker) = lastPoint;
            ShowStatus();
            if (!rules.UsesLaser || IsInSeekerRange) return new SeekerPhase(this);
            ReceiveLaser(target);
            launcher.AddLaserUser(this);
            return new LaserPhase(this);
        }

        private float SeekerRange => rules.SeekerRange(missile.GetWeaponInfo(), target);

        private bool IsInSeekerRange => DistanceTo(lastPoint) <= SeekerRange;

        /// <summary>The seeker of the game always steers the missile. Before the handoff, we give it the position of the target.</summary>
        protected override bool Guide()
        {
            base.Guide();
            return true;
        }

        internal bool SeekerFindsTarget => GameSteers;

        // ---- Phases ----

        private sealed class LaserPhase : GuidancePhase<AgmGuidance>
        {
            internal LaserPhase(AgmGuidance weapon) : base(weapon) { }

            public override bool NeedsLaser => true;
            public override GuidanceCue Cue => weapon.LaserCue;
            public override float Seconds => weapon.SecondsTo(weapon.lastPoint, weapon.SeekerRange);

            public override GuidancePhase Update()
            {
                weapon.UpdateLaser(AgmPlugin.LaserViewAngle.Value);
                if (weapon.IsCheck && weapon.IsInSeekerRange) return new SearchPhase(weapon);
                if (weapon.lased) weapon.FollowLaser();
                else weapon.FlyToLastPoint();
                return this;
            }
        }

        private sealed class SearchPhase : GuidancePhase<AgmGuidance>
        {
            internal SearchPhase(AgmGuidance weapon) : base(weapon) { }

            public override GuidanceCue Cue => weapon.AfterHandoff(AgmCues.Search);
            public override float Seconds => weapon.SecondsTo(weapon.lastPoint);

            public override void Start()
            {
                weapon.handoffTime = Time.timeSinceLevelLoad;
                if (weapon.launcher.IsLocal) Sounds.Play(SoundCue.Handoff);
            }

            public override GuidancePhase Update()
            {
                if (weapon.IsCheck && weapon.SelectTarget()) return new SeekerPhase(weapon);
                weapon.FlyToLastPoint();
                return this;
            }
        }

        private sealed class SeekerPhase : GuidancePhase<AgmGuidance>
        {
            internal SeekerPhase(AgmGuidance weapon) : base(weapon) { }

            public override bool GameSteers => true;
            public override GuidanceCue Cue =>
                weapon.AfterHandoff(hasVisual(weapon.seeker) || weapon.missile.timeSinceSpawn < SettleTime ? GuidanceCue.Seeker : AgmCues.Search);
            public override float Seconds => weapon.SecondsTo(knownPos(weapon.seeker));

            public override GuidancePhase Update() => this;
        }

        private GuidanceCue AfterHandoff(GuidanceCue cue) => Time.timeSinceLevelLoad - handoffTime < HandoffWordTime ? AgmCues.Handoff : cue;

        // ---- Before the handoff ----

        protected override void OnLaser(Unit seen)
        {
            if (seen != target || targetTransform(seeker) == null) PointSeekerAt(seen);
            lastPoint = seen.GlobalPosition();
        }

        private void FollowLaser()
        {
            Transform aim = targetTransform(seeker);
            if (aim == null) aim = targetTransform(seeker) = target.transform;
            TargetCalc.GetLeadFromMaxTargetSpeed(target, aim, seeker.transform, knownPos(seeker), maxTargetSpeed(seeker), out GlobalPosition position, out Vector3 velocity);
            knownPos(seeker) = position;
            knownVel(seeker) = velocity;
            lastPoint = position;
            hasVisual(seeker) = true;
            targetObstructed(seeker) = false;
        }

        private void FlyToLastPoint()
        {
            knownPos(seeker) = lastPoint;
            knownVel(seeker) = Vector3.zero;
            hasVisual(seeker) = false;
            if (!IsCheck) return;
            // The game then flies the missile above the terrain that is in the way.
            Vector3 point = lastPoint.ToLocalPosition();
            targetObstructed(seeker) = Physics.Linecast(missile.transform.position, point, out RaycastHit hit, PhysicsLayers.StaticsMask)
                && !FastMath.InRange(hit.point, point, 30f);
        }

        // ---- Selection ----

        /// <summary>AGM-13: the lased target, then the previous one, then the nearest enemy. Returns false if there is none.</summary>
        private bool SelectTarget()
        {
            bool keeps = target != null && !target.disabled && Sees(target)
                && (lased || FastMath.InRange(target.GlobalPosition(), lastPoint, AgmPlugin.PreviousTargetDistance.Value + target.maxRadius));
            lased = false;
            Unit selected = keeps ? target : NearestEnemy();
            if (selected == null) return false;

            target = selected;
            PointSeekerAt(target);
            knownPos(seeker) = target.GlobalPosition();
            knownVel(seeker) = VelocityOf(target);
            hasVisual(seeker) = true;
            targetObstructed(seeker) = false;
            lastOpticalCheck(seeker) = Time.timeSinceLevelLoad;
            return true;
        }

        private Unit NearestEnemy()
        {
            Unit nearest = null;
            float limit = AgmPlugin.SearchDistance.Value;
            TargetSearch.EnemiesOnGround(lastPoint, limit, missile.NetworkHQ, nearby);
            foreach (Unit unit in nearby)
            {
                float distance = FastMath.Distance(unit.GlobalPosition(), lastPoint);
                if (distance >= limit || !Sees(unit)) continue;
                limit = distance;
                nearest = unit;
            }
            nearby.Clear();
            return nearest;
        }

        private bool Sees(Unit unit) =>
            DistanceTo(unit.GlobalPosition()) <= rules.SeekerRange(missile.GetWeaponInfo(), unit)
            && Vector3.Angle(unit.transform.position - missile.transform.position, missile.transform.forward) < 90f
            && unit.LineOfSight(missile.transform.position, Sensors.AnyDistance);

        /// <summary>Sets the target in the game data. Air defenses ignore a missile that has no target.</summary>
        private void PointSeekerAt(Unit unit)
        {
            targetUnit(seeker) = unit;
            targetTransform(seeker) = unit.maxRadius > 20f ? unit.GetRandomPart() : unit.transform;
            missile.SetTarget(unit);
        }
    }

    [HarmonyPatch(typeof(OpticalSeeker), PrivateMethod)]
    internal static class GuideBeforeHandoff
    {
        private const string PrivateMethod = "GetTargetParameters"; // The compiler cannot examine this name.

        private static bool Prefix(OpticalSeeker __instance) => !(WeaponGuidance.Get(__instance) is AgmGuidance guidance) || guidance.SeekerFindsTarget;
    }
}
