using System;
using HarmonyLib;
using NOSim.Core;
using UnityEngine;

namespace NOSim.Rockets
{
    /// <summary>Flight of one rocket that an aircraft launched (rockets.md, RKT-4 to RKT-10).</summary>
    public class RocketGuidance : WeaponGuidance
    {
        private static readonly AccessTools.FieldRef<LaserSeeker, float> maxTargetSpeed = AccessTools.FieldRefAccess<LaserSeeker, float>(nameof(maxTargetSpeed));
        private static readonly AccessTools.FieldRef<LaserSeeker, float> guidanceDelay = AccessTools.FieldRefAccess<LaserSeeker, float>(nameof(guidanceDelay));
        private static readonly AccessTools.FieldRef<LaserSeeker, GlobalPosition> knownPos = AccessTools.FieldRefAccess<LaserSeeker, GlobalPosition>(nameof(knownPos));
        private static readonly AccessTools.FieldRef<LaserSeeker, Vector3> knownVel = AccessTools.FieldRefAccess<LaserSeeker, Vector3>(nameof(knownVel));
        private static readonly AccessTools.FieldRef<LaserSeeker, bool> hasLock = AccessTools.FieldRefAccess<LaserSeeker, bool>(nameof(hasLock));

        private const string SendTargetInfo = "SendTargetInfo"; // The compiler cannot examine this name.
        private static readonly Action<LaserSeeker> steer = AccessTools.MethodDelegate<Action<LaserSeeker>>(AccessTools.Method(typeof(LaserSeeker), SendTargetInfo));

        private LaserSeeker seeker;
        private GlobalPosition point;
        private Vector3 pointVelocity;

        protected override GuidancePhase Begin(WeaponRules weaponRules, MissileSeeker laserSeeker)
        {
            seeker = (LaserSeeker)laserSeeker;
            RocketRules rules = (RocketRules)weaponRules;
            Blast.Add(missile, rules.KillDistances);
            SetAttitude(rules);
            if (rules.Guided)
            {
                ReceiveLaser(null); // RKT-4: no laser of a teammate
                if (UnitRegistry.TryGetUnit(missile.targetID, out target))
                {
                    launcher.AddLaserUser(this);
                    ShowStatus();
                }
                LookForLaser(RocketsPlugin.LaserViewAngle.Value);
            }
            // The defenses shoot only at missiles with a target. A rocket has one after it sees the laser.
            if (!lased) missile.SetTarget(null);
            return new FreePhase(this);
        }

        private void SetAttitude(RocketRules rules)
        {
            OpenFinsNow();
            Quaternion error = rules.RandomError(missile.transform.rotation);
            missile.transform.rotation = error * missile.transform.rotation;
            missile.rb.rotation = missile.transform.rotation;
            missile.rb.linearVelocity = error * missile.rb.linearVelocity;
        }

        protected override bool Guide()
        {
            UpdateLaser(RocketsPlugin.LaserViewAngle.Value); // RKT-5: it is not important if the laser was on at the launch.
            if (lased) TargetCalc.GetLeadFromMaxTargetSpeed(target, target.transform, missile.transform, point, maxTargetSpeed(seeker), out point, out pointVelocity);
            else pointVelocity = Vector3.zero; // CORE-14: the rocket flies to the last lased point.
            bool gameSteers = base.Guide();
            if (!missile.IsTangible() && missile.owner != null && !FastMath.InRange(missile.GlobalPosition(), missile.owner.GlobalPosition(), MissileFlight.ClearOfAircraft))
                missile.SetTangible(true);
            return gameSteers;
        }

        protected override void OnLaser(Unit seen)
        {
            if (lased && seen == target) return;
            point = seen.GlobalPosition();
            missile.SetTarget(seen);
        }

        // ---- Phases ----

        private sealed class FreePhase : FallPhase<RocketGuidance>
        {
            internal FreePhase(RocketGuidance weapon) : base(weapon) { }

            public override bool NeedsLaser => true;
            public override GuidanceCue Cue => weapon.LaserCue;
            public override float Seconds => weapon.SecondsTo(weapon.sawLaser || weapon.target == null ? weapon.point : weapon.target.GlobalPosition());

            protected override GuidancePhase FindNext() =>
                weapon.sawLaser && weapon.missile.timeSinceSpawn >= guidanceDelay(weapon.seeker) ? new LaserPhase(weapon) : null;
        }

        /// <summary>The seeker of the game steers to the point: lead, gravity and target data.</summary>
        private sealed class LaserPhase : GuidancePhase<RocketGuidance>
        {
            internal LaserPhase(RocketGuidance weapon) : base(weapon) { }

            public override bool NeedsLaser => true;
            public override GuidanceCue Cue => weapon.LaserCue;
            public override float Seconds => weapon.SecondsTo(weapon.point);

            public override GuidancePhase Update()
            {
                LaserSeeker seeker = weapon.seeker;
                hasLock(seeker) = true; // Also without the laser (CORE-14)
                targetUnit(seeker) = weapon.target;
                knownPos(seeker) = weapon.point;
                knownVel(seeker) = weapon.pointVelocity;
                steer(seeker);
                return this;
            }
        }

        // ---- Status ----

        public override string Weapon => missile.GetWeaponInfo().shortName.Trim();
    }
}
