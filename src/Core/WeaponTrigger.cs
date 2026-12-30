using BepInEx.Configuration;
using UnityEngine;

namespace NOSim.Core
{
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

    /// <summary>What the trigger of a weapon does (CORE-3).</summary>
    public abstract class WeaponTrigger
    {
        /// <summary>Core calls it in each frame while the pilot holds the trigger. The lock of the aircraft is up to date.</summary>
        public abstract void Pull(SimAircraft sim, WeaponStation station, in TriggerPull pull);
    }

    /// <summary>Launches immediately at the first target. If the weapon needs a lock, the trigger waits for it.</summary>
    public sealed class LaunchTrigger : WeaponTrigger
    {
        private readonly bool repeats;
        private readonly ConfigEntry<float> holdTime, interval;
        private readonly ConfigEntry<int> quantity;

        private LaunchTrigger(bool repeats, ConfigEntry<float> holdTime, ConfigEntry<float> interval, ConfigEntry<int> quantity)
        {
            this.repeats = repeats;
            this.holdTime = holdTime;
            this.interval = interval;
            this.quantity = quantity;
        }

        /// <summary>One launch for each press (CORE-6), after the hold time.</summary>
        public static LaunchTrigger Single(ConfigEntry<float> holdTime) => new LaunchTrigger(false, holdTime, null, null);

        /// <summary>More launches while the pilot holds the trigger (CORE-7).</summary>
        /// <param name="quantity">Weapons for each launch. Null: one weapon.</param>
        public static LaunchTrigger Ripple(ConfigEntry<float> interval, ConfigEntry<int> quantity = null) => new LaunchTrigger(true, null, interval, quantity);

        public override void Pull(SimAircraft sim, WeaponStation station, in TriggerPull pull)
        {
            if (sim.IsLocal)
            {
                if (sim.LaunchedThisPress && !repeats) return;
                if (!sim.IsLaunchPermitted)
                {
                    sim.Refuse();
                    return;
                }
                if (holdTime != null && pull.Held < holdTime.Value) return;
            }
            else if (!sim.IsLaunchPermitted) return; // CORE-16: no hold time

            // The first launch of a press does not wait.
            bool waits = interval != null && (sim.LaunchedThisPress || !sim.IsLocal) && sim.TimeSinceLaunch < interval.Value;
            if (!waits && station.Ready()) sim.LaunchAtLock(station, quantity != null ? quantity.Value : 1);
        }
    }
}
