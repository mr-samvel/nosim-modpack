using System;
using System.Collections.Generic;
using HarmonyLib;
using NOSim.Core;
using UnityEngine;

namespace NOSim.Rockets
{
    /// <summary>Flight of one rocket that an aircraft launched (rockets.md, RKT-4 to RKT-10).</summary>
    public class RocketGuidance : MonoBehaviour, ILaserUser, IMissileStatus
    {
        private const float CheckInterval = 0.1f;
        private const float AimDistance = 1000f;
        private const float SettleTime = 0.5f; // After the launch, the rocket needs a moment to see the laser.

        private static readonly Dictionary<LaserSeeker, RocketGuidance> all = new Dictionary<LaserSeeker, RocketGuidance>();

        private static readonly AccessTools.FieldRef<LaserSeeker, float> maxTargetSpeed = AccessTools.FieldRefAccess<LaserSeeker, float>(nameof(maxTargetSpeed));
        private static readonly AccessTools.FieldRef<LaserSeeker, float> guidanceDelay = AccessTools.FieldRefAccess<LaserSeeker, float>(nameof(guidanceDelay));
        private static readonly AccessTools.FieldRef<LaserSeeker, GlobalPosition> knownPos = AccessTools.FieldRefAccess<LaserSeeker, GlobalPosition>(nameof(knownPos));
        private static readonly AccessTools.FieldRef<LaserSeeker, Vector3> knownVel = AccessTools.FieldRefAccess<LaserSeeker, Vector3>(nameof(knownVel));
        private static readonly AccessTools.FieldRef<LaserSeeker, bool> hasLock = AccessTools.FieldRefAccess<LaserSeeker, bool>(nameof(hasLock));
        private static readonly AccessTools.FieldRef<MissileSeeker, Unit> targetUnit = AccessTools.FieldRefAccess<MissileSeeker, Unit>(nameof(targetUnit));

        private const string SendTargetInfo = "SendTargetInfo"; // The compiler cannot examine this name.
        private static readonly Action<LaserSeeker> steer = AccessTools.MethodDelegate<Action<LaserSeeker>>(AccessTools.Method(typeof(LaserSeeker), SendTargetInfo));

        private static readonly AccessTools.FieldRef<Missile, float> currentFinArea = AccessTools.FieldRefAccess<Missile, float>(nameof(currentFinArea));

        private Missile missile;
        private LaserSeeker seeker;
        private LaserReceiver receiver; // Null for a rocket without guidance
        private float topSpeed;

        private Unit target; // The lased target, or the selected target of the launch
        private bool lased, sawLaser;
        private GlobalPosition point;
        private Vector3 pointVelocity;
        private float lastCheck = -1000f;

        internal static RocketGuidance Get(LaserSeeker seeker) => all.TryGetValue(seeker, out RocketGuidance guidance) ? guidance : null;

        internal static void Attach(LaserSeeker seeker, Missile missile)
        {
            if (!(missile.owner is Aircraft aircraft) || !(Weapons.Get(missile.GetWeaponInfo()) is RocketRules rules)) return;
            RocketGuidance guidance = missile.gameObject.AddComponent<RocketGuidance>();
            all[seeker] = guidance;
            guidance.Begin(seeker, missile, rules, aircraft);
        }

        private void Begin(LaserSeeker laserSeeker, Missile thisMissile, RocketRules rules, Aircraft aircraft)
        {
            seeker = laserSeeker;
            missile = thisMissile;
            topSpeed = missile.GetWeaponInfo().GetMaxSpeed();
            Blast.Add(missile, rules);
            SetAttitude(rules);

            if (!rules.Guided)
            {
                missile.SetTarget(null);
                return;
            }
            SimAircraft launcher = SimAircraft.Get(aircraft);
            receiver = new LaserReceiver(missile, launcher, null); // RKT-4: no laser of a teammate
            if (!UnitRegistry.TryGetUnit(missile.targetID, out target)) target = null;
            if (target != null)
            {
                launcher.AddLaserUser(this);
                if (launcher.IsLocal) MissileStatusPanel.Add(this);
            }
            LookForLaser();
            // The defenses shoot only at missiles with a target. A rocket has one after it sees the laser.
            if (!lased) missile.SetTarget(null);
        }

        private void SetAttitude(RocketRules rules)
        {
            // In the game, the fins open faster with more frames per second. The impact point must not depend on that.
            currentFinArea(missile) = missile.GetFinArea();

            Quaternion error = rules.RandomError(missile.transform.rotation);
            missile.transform.rotation = error * missile.transform.rotation;
            missile.rb.rotation = missile.transform.rotation;
            missile.rb.linearVelocity = error * missile.rb.linearVelocity;
        }

        private void OnDestroy()
        {
            if (!ReferenceEquals(seeker, null)) all.Remove(seeker);
            if (!ReferenceEquals(missile, null)) Blast.Remove(missile);
        }

        /// <summary>Replaces the guidance of the original game.</summary>
        internal void Guide()
        {
            if (receiver != null && Time.timeSinceLevelLoad - lastCheck > CheckInterval) LookForLaser();
            else if (lased && (target == null || target.disabled)) StopFollowing();

            if (lased) TargetCalc.GetLeadFromMaxTargetSpeed(target, target.transform, missile.transform, point, maxTargetSpeed(seeker), out point, out pointVelocity);
            if (sawLaser && missile.timeSinceSpawn >= guidanceDelay(seeker)) FlyToPoint();
            else Fall();

            if (!missile.IsTangible() && missile.owner != null && !FastMath.InRange(missile.GlobalPosition(), missile.owner.GlobalPosition(), MissileFlight.ClearOfAircraft))
                missile.SetTangible(true);
        }

        /// <summary>RKT-5: it is not important if the laser was on at the launch.</summary>
        private void LookForLaser()
        {
            lastCheck = Time.timeSinceLevelLoad;
            Unit seen = receiver.FindTarget(RocketsPlugin.LaserViewAngle.Value);
            if (seen == null)
            {
                if (lased) StopFollowing();
                return;
            }
            if (!lased || seen != target)
            {
                point = seen.GlobalPosition();
                missile.SetTarget(seen);
            }
            target = seen;
            lased = sawLaser = true;
        }

        /// <summary>CORE-14: the rocket flies to the last lased point.</summary>
        private void StopFollowing()
        {
            lased = false;
            pointVelocity = Vector3.zero;
        }

        /// <summary>The seeker of the game steers to the point: lead, gravity and target data.</summary>
        private void FlyToPoint()
        {
            hasLock(seeker) = true; // Also without the laser (CORE-14)
            targetUnit(seeker) = target;
            knownPos(seeker) = point;
            knownVel(seeker) = pointVelocity;
            steer(seeker);
        }
        /// <summary>RKT-8: the fins only turn the nose into the direction of flight.</summary>
        private void Fall()
        {
            missile.transform.rotation = MissileFlight.TurnToPath(missile.transform.rotation, missile.rb.linearVelocity, Time.fixedDeltaTime);
            missile.rb.rotation = missile.transform.rotation;
            missile.rb.angularVelocity = Vector3.zero;
            // The steering of the game then has nothing to correct.
            missile.SetAimpoint(missile.GlobalPosition() + missile.transform.forward * AimDistance, Vector3.zero);
        }

        // ---- Status for Core ----

        public bool Alive => this != null && missile != null && !missile.disabled;

        public Unit LaserTarget => Alive ? target : null;

        public string Weapon => missile.GetWeaponInfo().shortName.Trim();

        public Unit Target => target;

        public GuidanceCue Guidance => lased || missile.timeSinceSpawn < SettleTime ? GuidanceCue.Laser : GuidanceCue.NoLaser;

        public float Seconds
        {
            get
            {
                GlobalPosition goal = sawLaser || target == null ? point : target.GlobalPosition();
                Vector3 way = goal - missile.GlobalPosition();
                float speed = Vector3.Dot(missile.rb.linearVelocity, way.normalized);
                if (missile.EngineOn()) speed = Mathf.Max(speed, topSpeed);
                return way.magnitude / Mathf.Max(speed, 50f);
            }
        }
    }

    [HarmonyPatch(typeof(LaserSeeker), nameof(LaserSeeker.Initialize))]
    internal static class AttachGuidance
    {
        private static void Postfix(LaserSeeker __instance, Missile ___missile) => RocketGuidance.Attach(__instance, ___missile);
    }

    [HarmonyPatch(typeof(LaserSeeker), nameof(LaserSeeker.Seek))]
    internal static class ReplaceGuidance
    {
        private static bool Prefix(LaserSeeker __instance)
        {
            RocketGuidance guidance = RocketGuidance.Get(__instance);
            if (guidance == null) return true;
            guidance.Guide();
            return false;
        }
    }
}
