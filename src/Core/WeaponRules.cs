using System.Collections.Generic;
using UnityEngine;

namespace NOSim.Core
{
    public enum TriggerMode { Single, Ripple }

    /// <summary>What the trigger does (CORE-3).</summary>
    public readonly struct TriggerValues
    {
        public readonly TriggerMode Mode;
        public readonly float HoldTime;
        /// <summary>Time between two launches in ripple mode.</summary>
        public readonly float Interval;
        /// <summary>Number of weapons for each launch.</summary>
        public readonly int Quantity;

        private TriggerValues(TriggerMode mode, float holdTime, float interval, int quantity)
        {
            Mode = mode;
            HoldTime = holdTime;
            Interval = interval;
            Quantity = quantity;
        }

        public static TriggerValues Single(float holdTime) => new TriggerValues(TriggerMode.Single, holdTime, 0f, 1);

        public static TriggerValues Ripple(float interval, int quantity) => new TriggerValues(TriggerMode.Ripple, 0f, interval, quantity);
    }

    /// <summary>The player holds the trigger, or an AI pilot wants to launch.</summary>
    public readonly struct TriggerPull
    {
        /// <summary>The first moment of a press. It is always true for an AI pilot.</summary>
        public readonly bool Starts;
        /// <summary>Seconds since the press started.</summary>
        public readonly float Held;

        public TriggerPull(bool starts, float held)
        {
            Starts = starts;
            Held = held;
        }
    }

    /// <summary>Result of one examination of the lock conditions.</summary>
    public struct LockCheck
    {
        public bool Ok;
        public LaunchCue Reason;
        public float ShortestTime, LongestTime;

        public static LockCheck No(LaunchCue reason) => new LockCheck { Reason = reason };

        /// <summary>The lock time is a random value between the two.</summary>
        public static LockCheck Yes(float shortestTime, float longestTime) => new LockCheck { Ok = true, ShortestTime = shortestTime, LongestTime = longestTime };
    }

    /// <summary>The place of a sight, as the pilot sees it. The angles are from its center, in degrees.</summary>
    public readonly struct SightArea
    {
        private readonly Vector3 eye, direction, center;
        private readonly float nearAngle, impactAngle, groundRadius;
        private readonly Unit only;
        private readonly bool onlyOne;

        public SightArea(Vector3 eye, Vector3 direction, float nearAngle, float impactAngle)
        {
            this.eye = eye;
            this.direction = direction;
            this.nearAngle = nearAngle;
            this.impactAngle = impactAngle;
            center = default;
            groundRadius = 0f;
            only = null;
            onlyOne = false;
        }

        /// <summary>An area on the ground. If "onlyOne" is true, only that unit is in the impact area.</summary>
        public SightArea(Vector3 eye, Vector3 center, float nearAngle, float groundRadius, bool onlyOne, Unit only)
        {
            this.eye = eye;
            this.center = center;
            direction = center - eye;
            this.nearAngle = nearAngle;
            impactAngle = 0f;
            this.groundRadius = groundRadius;
            this.onlyOne = onlyOne;
            this.only = only;
        }

        public bool IsNear(Vector3 position, float factor) => AngleOf(position) <= nearAngle * factor;

        public bool IsInImpactArea(Vector3 position) => AngleOf(position) <= impactAngle;

        public bool IsInImpactArea(Unit unit, Vector3 position)
        {
            if (onlyOne) return unit == only;
            if (groundRadius <= 0f) return IsInImpactArea(position);
            float x = position.x - center.x, z = position.z - center.z;
            return x * x + z * z <= groundRadius * groundRadius;
        }

        private float AngleOf(Vector3 position) => Vector3.Angle(position - eye, direction);
    }

    /// <summary>The values that a weapon module gives to Core (CORE-3).</summary>
    public abstract class WeaponRules
    {
        /// <summary>A weapon without a lock always launches. The result of <see cref="Check"/> is then only advice for the pilot.</summary>
        public virtual bool HasLock => true;
        /// <summary>The target limit is this value, but not more than the quantity that the aircraft has left.</summary>
        public virtual int MaxTargets => 1;
        /// <summary>CORE-39: the sight of the player, or null if there is none or if the units near it must stay in groups.</summary>
        public virtual SightArea? Sight => null;
        /// <summary>CORE-41: false if the label of the newest target, at this position, covers the sight of the weapon.</summary>
        public virtual bool CanShowLabel(Vector3 position) => true;
        /// <summary>True if the module draws the full HUD part of this weapon itself.</summary>
        public virtual bool HasOwnHud => false;
        /// <summary>The weapon can follow the laser of a teammate (CORE-13). The HUD then shows it (CORE-49).</summary>
        public virtual bool UsesTeammateLaser => false;
        /// <summary>The symbol of a selected target that the weapon cannot reach now is dim.</summary>
        public virtual bool IsOutOfReach(Unit target) => false;
        /// <summary>True if the module decides when the weapon launches while the pilot holds the trigger.</summary>
        public virtual bool HasOwnTrigger => false;
        /// <summary>For a weapon with its own trigger. Core calls it in each frame while the pilot holds the trigger.</summary>
        public virtual void Pull(SimAircraft sim, WeaponStation station, in TriggerPull pull) { }
        public abstract TriggerValues Trigger(bool targetSelected);
        /// <summary>The launch text without a selected target.</summary>
        public virtual LaunchCue NoTargetCue => LaunchCue.NoTarget;
        /// <summary>The launch text of a weapon without a lock when all conditions are satisfied.</summary>
        public virtual LaunchCue ReadyCue => LaunchCue.Lock;

        /// <summary>Examines the conditions for a lock. Core already examined "no target" and "friendly".</summary>
        public abstract LockCheck Check(SimAircraft sim, WeaponStation station, Unit target);

        /// <summary>The longest distance for a lock on this target, in meters.</summary>
        public abstract float LockRange(SimAircraft sim, WeaponStation station, Unit target);

        /// <summary>Adds our guidance to a launched weapon. Null: the game guides it.</summary>
        public virtual WeaponGuidance AddGuidance(GameObject weapon) => null;

        /// <summary>Called one time for each weapon, before its first use. Use it to change weapon data.</summary>
        public virtual void Prepare(WeaponInfo info) { }
    }

    public static class Weapons
    {
        private static readonly Dictionary<string, WeaponRules> byName = new Dictionary<string, WeaponRules>();
        private static readonly Dictionary<WeaponInfo, WeaponRules> byInfo = new Dictionary<WeaponInfo, WeaponRules>();

        public static void Register(string weaponName, WeaponRules rules) => byName[weaponName] = rules;

        /// <summary>Gives the rules of a module weapon, or null if the weapon has no module.</summary>
        public static WeaponRules Get(WeaponInfo info)
        {
            if (info == null) return null;
            if (byInfo.TryGetValue(info, out WeaponRules rules)) return rules;
            if (info.weaponName != null && byName.TryGetValue(info.weaponName.Trim(), out rules)) rules.Prepare(info);
            byInfo[info] = rules;
            return rules;
        }

        public static WeaponRules Get(WeaponStation station) => station == null ? null : Get(station.WeaponInfo);
    }

    /// <summary>A missile that uses the laser of its launch aircraft.</summary>
    public interface ILaserUser
    {
        /// <summary>The target that the laser must stay on, or null if the missile does not need the laser.</summary>
        Unit LaserTarget { get; }
    }

    /// <summary>One line of the missile status.</summary>
    public interface IMissileStatus
    {
        bool Alive { get; }
        string Weapon { get; }
        Unit Target { get; }
        GuidanceCue Guidance { get; }
        float Seconds { get; }
    }
}
