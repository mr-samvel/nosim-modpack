using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace NOSim.Core
{
    /// <summary>
    /// The flight of one weapon that an aircraft launched. Each module makes its own guidance from this class.
    /// It has the parts that all weapons use: the phases, the laser, the fall without steering, and the line of the missile status.
    /// </summary>
    public abstract class WeaponGuidance : MonoBehaviour, ILaserUser, IMissileStatus
    {
        protected const float AimDistance = 1000f;
        protected const float SettleTime = 0.5f; // After the launch, the weapon needs a moment for its first examination.
        private const float CheckInterval = 0.1f;
        private const float SlowestArrival = 50f;

        private static readonly Dictionary<MissileSeeker, WeaponGuidance> all = new Dictionary<MissileSeeker, WeaponGuidance>();

        protected static readonly AccessTools.FieldRef<MissileSeeker, Unit> targetUnit = AccessTools.FieldRefAccess<MissileSeeker, Unit>(nameof(targetUnit));
        private static readonly AccessTools.FieldRef<Missile, float> hitpoints = AccessTools.FieldRefAccess<Missile, float>(nameof(hitpoints));
        private static readonly AccessTools.FieldRef<Missile, float> currentFinArea = AccessTools.FieldRefAccess<Missile, float>(nameof(currentFinArea));

        protected Missile missile;
        protected SimAircraft launcher;
        protected Unit target;
        protected bool lased, sawLaser;
        private MissileSeeker gameSeeker;
        private GuidancePhase phase;
        private LaserReceiver receiver; // Null for a weapon that does not follow a laser
        private float topSpeed, lastCheck = -1000f;

        public static WeaponGuidance Get(MissileSeeker seeker) => all.TryGetValue(seeker, out WeaponGuidance guidance) ? guidance : null;

        internal static void Attach(MissileSeeker seeker, Missile missile)
        {
            if (!(missile.owner is Aircraft aircraft)) return;
            WeaponRules rules = Weapons.Get(missile.GetWeaponInfo());
            WeaponGuidance guidance = rules?.AddGuidance(missile.gameObject);
            if (guidance == null) return;
            guidance.gameSeeker = seeker;
            guidance.missile = missile;
            guidance.launcher = SimAircraft.Get(aircraft);
            guidance.topSpeed = missile.GetWeaponInfo().GetMaxSpeed();
            all[seeker] = guidance;
            guidance.phase = guidance.Begin(rules, seeker);
        }

        /// <summary>The seeker of the game is ready, but the weapon did not move yet. Returns the first phase.</summary>
        protected abstract GuidancePhase Begin(WeaponRules weaponRules, MissileSeeker seeker);

        /// <summary>Returns true if the seeker of the game must also do its work in this physics step.</summary>
        internal bool Step()
        {
            IsCheck = Time.timeSinceLevelLoad - lastCheck > CheckInterval;
            if (IsCheck) lastCheck = Time.timeSinceLevelLoad;
            return Guide();
        }

        /// <summary>Does the work of the phase. A new phase starts immediately.</summary>
        protected virtual bool Guide()
        {
            GuidancePhase next = phase.Update();
            while (next != phase)
            {
                phase = next;
                phase.Start();
                next = phase.Update();
            }
            return phase.GameSteers;
        }

        /// <summary>True in approximately ten physics steps for each second. Use it for slow tests.</summary>
        protected bool IsCheck { get; private set; }

        protected bool GameSteers => phase.GameSteers;

        protected virtual void OnDestroy()
        {
            if (!ReferenceEquals(gameSeeker, null)) all.Remove(gameSeeker);
            if (!ReferenceEquals(missile, null)) Blast.Remove(missile);
        }

        // ---- Laser ----

        /// <param name="teammateTarget">See <see cref="LaserReceiver"/>.</param>
        protected void ReceiveLaser(Unit teammateTarget) => receiver = new LaserReceiver(missile, launcher, teammateTarget);

        /// <summary>Sets "lased", "sawLaser" and "target".</summary>
        /// <param name="viewAngle">Degrees from the nose of the weapon.</param>
        protected void UpdateLaser(float viewAngle)
        {
            if (IsCheck) LookForLaser(viewAngle);
            else if (target == null || target.disabled) lased = false;
        }

        protected void LookForLaser(float viewAngle)
        {
            if (receiver == null) return;
            Unit seen = receiver.FindTarget(viewAngle);
            if (seen != null)
            {
                OnLaser(seen);
                target = seen; // CORE-12
                sawLaser = true;
            }
            lased = seen != null;
        }

        /// <summary>The weapon sees the laser on this unit. "target" and "lased" still have the values of the last test.</summary>
        protected virtual void OnLaser(Unit seen) { }

        protected internal GuidanceCue LaserCue => lased || missile.timeSinceSpawn < SettleTime ? GuidanceCue.Laser : GuidanceCue.NoLaser;

        // ---- Flight ----

        /// <summary>In the game, the fins open faster with more frames per second. The impact point must not depend on that.</summary>
        protected void OpenFinsNow() => currentFinArea(missile) = missile.GetFinArea();

        /// <summary>RKT-8 and BMB-7: the fins only turn the nose into the direction of flight.</summary>
        protected internal void Fall() => SetNose(MissileFlight.TurnToPath(missile.transform.rotation, missile.rb.linearVelocity, Time.fixedDeltaTime));

        protected void SetNose(Quaternion attitude)
        {
            missile.transform.rotation = attitude;
            missile.rb.rotation = attitude;
            missile.rb.angularVelocity = Vector3.zero;
            // The steering of the game then has nothing to correct.
            missile.SetAimpoint(missile.GlobalPosition() + missile.transform.forward * AimDistance, Vector3.zero);
        }

        protected static Vector3 VelocityOf(Unit unit) => unit != null && unit.rb != null ? unit.rb.linearVelocity : Vector3.zero;

        protected float DistanceTo(GlobalPosition position) => FastMath.Distance(missile.GlobalPosition(), position);

        /// <summary>Just after the launch a missile is slow, but it accelerates in a few seconds.</summary>
        /// <param name="lastPart">Meters at the end of the path that do not count.</param>
        protected float SecondsTo(GlobalPosition goal, float lastPart = 0f)
        {
            Vector3 way = goal - missile.GlobalPosition();
            float speed = Vector3.Dot(missile.rb.linearVelocity, way.normalized);
            if (missile.EngineOn()) speed = Mathf.Max(speed, topSpeed);
            return (way.magnitude - lastPart) / Mathf.Max(speed, SlowestArrival);
        }

        // ---- Status ----

        /// <summary>The missile status of the player shows this weapon.</summary>
        protected void ShowStatus()
        {
            if (launcher.IsLocal) MissileStatusPanel.Add(this);
        }

        public bool Alive => this != null && missile != null && !missile.disabled;

        /// <summary>The game keeps the weapon for 2 seconds after its end.</summary>
        public bool IsShotDown => this == null || missile == null || hitpoints(missile) <= 0f;

        public virtual string Weapon => missile.GetWeaponInfo().weaponName.Trim();

        public Unit Target => target;

        public virtual Unit LaserTarget => Alive && phase.NeedsLaser ? target : null;

        public GuidanceCue Guidance => phase.Cue;

        public virtual float Seconds => phase.Seconds;
    }

    /// <summary>The seekers of the game that our weapons have.</summary>
    internal static class Seekers
    {
        private static readonly Type[] types = { typeof(LaserSeeker), typeof(OpticalSeeker), typeof(OpticalSeekerBomb) };

        internal static IEnumerable<MethodBase> Methods(string name) => types.Select(type => AccessTools.DeclaredMethod(type, name));
    }

    [HarmonyPatch]
    internal static class AttachGuidance
    {
        private static IEnumerable<MethodBase> TargetMethods() => Seekers.Methods(nameof(MissileSeeker.Initialize));

        private static void Postfix(MissileSeeker __instance, Missile ___missile) => WeaponGuidance.Attach(__instance, ___missile);
    }

    [HarmonyPatch]
    internal static class GuideWeapon
    {
        private static IEnumerable<MethodBase> TargetMethods() => Seekers.Methods(nameof(MissileSeeker.Seek));

        private static bool Prefix(MissileSeeker __instance)
        {
            WeaponGuidance guidance = WeaponGuidance.Get(__instance);
            return guidance == null || guidance.Step();
        }
    }
}
