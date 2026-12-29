using System.Collections.Generic;

namespace NOSim.Core
{
    public enum TriggerMode { Single, Ripple }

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

    /// <summary>The values that a weapon module gives to Core (CORE-3).</summary>
    public abstract class WeaponRules
    {
        public virtual bool LockNecessary => true;
        /// <summary>The target limit is this value, but not more than the quantity that the aircraft has left.</summary>
        public virtual int MaxTargets => 1;
        public virtual TriggerMode Trigger => TriggerMode.Single;
        public virtual float RippleInterval => 0.2f;
        public abstract float HoldTime { get; }

        /// <summary>Examines the conditions for a lock. Core already examined "no target" and "friendly".</summary>
        public abstract LockCheck Check(SimAircraft sim, WeaponStation station, Unit target);

        /// <summary>The longest distance for a lock on this target, in meters.</summary>
        public abstract float LockRange(SimAircraft sim, WeaponStation station, Unit target);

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
