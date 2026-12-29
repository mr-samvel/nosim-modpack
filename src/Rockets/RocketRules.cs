using BepInEx.Configuration;
using NOSim.Core;
using UnityEngine;

namespace NOSim.Rockets
{
    /// <summary>The default values of one rocket type (rockets.md, section 6).</summary>
    internal struct RocketValues
    {
        internal int Quantity, AiSalvo;
        internal float Interval, Spread, LittleArmorFactor, ArmoredFactor;
    }

    /// <summary>Trigger, launch text and values of one rocket type (RKT-1 to RKT-3).</summary>
    public class RocketRules : WeaponRules
    {
        private const float MetersToRadians = 0.001f;     // The spread is in meters for each kilometer.
        private const float CircleInSpreads = 2f;         // 94% of the rockets land in two times the spread.
        private const float SpreadInDeviations = 1.1774f; // Half of a normal distribution in two dimensions

        private readonly ConfigEntry<int> quantity;
        private readonly ConfigEntry<float> interval, spread;

        internal ConfigEntry<float> LittleArmorFactor { get; }
        internal ConfigEntry<float> ArmoredFactor { get; }
        internal ConfigEntry<int> AiSalvo { get; }

        internal RocketRules(ConfigFile config, string weapon, RocketValues values)
        {
            quantity = config.Bind(weapon, "Unguided: rockets for each launch", values.Quantity);
            interval = config.Bind(weapon, "Unguided interval", values.Interval, "Seconds between two launches while you hold the trigger.");
            spread = config.Bind(weapon, "Spread", values.Spread, "Half of the rockets land in this radius. Meters for each kilometer.");
            LittleArmorFactor = config.Bind(weapon, "Kill distance: little armor", values.LittleArmorFactor, "Trucks and emplacements. Multiple of the original distance.");
            ArmoredFactor = config.Bind(weapon, "Kill distance: armored vehicles", values.ArmoredFactor, "Multiple of the original distance.");
            AiSalvo = config.Bind(weapon, "Unguided ripple of AI pilots", values.AiSalvo, "Quantity of rockets.");
        }

        public override bool HasLock => false;
        public override LaunchCue NoTargetCue => RocketCues.Unguided;
        public override LaunchCue ReadyCue => RocketCues.Shoot;

        public override TriggerValues Trigger(bool targetSelected) =>
            targetSelected ? TriggerValues.Ripple(RocketsPlugin.GuidedInterval.Value, 1) : TriggerValues.Ripple(interval.Value, quantity.Value);

        public override float LockRange(SimAircraft sim, WeaponStation station, Unit target) => station.WeaponInfo.targetRequirements.maxRange;

        /// <summary>The circle of the impact sight, in radians from its center (RKT-12).</summary>
        internal float CircleAngle => CircleInSpreads * spread.Value * MetersToRadians;

        /// <summary>RKT-9: turns the direction of one rocket by a random angle.</summary>
        internal Quaternion RandomError(Quaternion attitude)
        {
            float deviation = spread.Value * MetersToRadians / SpreadInDeviations;
            // The size and the direction of an error with a normal distribution
            float size = deviation * Mathf.Sqrt(-2f * Mathf.Log(1f - Random.value * 0.9999f)) * Mathf.Rad2Deg;
            float direction = Random.value * 2f * Mathf.PI;
            return Quaternion.AngleAxis(size, attitude * new Vector3(Mathf.Cos(direction), Mathf.Sin(direction), 0f));
        }

        /// <summary>For rockets, the result is only advice (RKT-3).</summary>
        public override LockCheck Check(SimAircraft sim, WeaponStation station, Unit target)
        {
            Aircraft aircraft = sim.Aircraft;
            TargetRequirements limits = station.WeaponInfo.targetRequirements;
            if (!aircraft.NetworkHQ.TryGetKnownPosition(target, out GlobalPosition known)) return LockCheck.No(LaunchCue.OldPosition);
            LaunchCue hidden = TargetView.Examine(aircraft, target, known);
            if (hidden != null) return LockCheck.No(hidden);
            if (sim.LasedTarget != target) return LockCheck.No(LaunchCue.NoLaser); // RKT-4

            float distance = FastMath.Distance(known, aircraft.GlobalPosition());
            float maximum = sim.IsLocal ? Mathf.Min(limits.maxRange, sim.KinematicRange(station, target, known)) : limits.maxRange;
            if (distance > maximum) return LockCheck.No(LaunchCue.OutOfRange);
            if (distance < limits.minRange) return LockCheck.No(LaunchCue.TooClose);
            float angle = Vector3.Angle(known.ToLocalPosition() - aircraft.transform.position, aircraft.transform.forward);
            float widest = Mathf.Min(limits.minAlignment, distance / Units.MetersPerKilometer * RocketsPlugin.AngleForKilometer.Value);
            return angle > widest ? LockCheck.No(LaunchCue.OutOfArc) : LockCheck.Yes(0f, 0f);
        }
    }
}
