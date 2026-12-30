using BepInEx.Configuration;
using NOSim.Core;
using UnityEngine;

namespace NOSim.Rockets
{
    /// <summary>The default values of one rocket type (rockets.md, section 6).</summary>
    internal struct RocketValues
    {
        internal bool Guided;
        internal int Quantity, AiSalvo;
        internal float Interval, Spread, LittleArmorFactor, LightArmorFactor, HeavyArmorFactor;
        internal RocketMotor Motor; // Null: the motor of the original game
    }

    /// <summary>Changes of the rocket data of the game (RKT-20).</summary>
    internal sealed class RocketMotor
    {
        internal float BurnTime, Push, Drag, SlowestSpeed;
        internal float MaximumArmorTier; // For the targets of AI pilots (RKT-21)
    }

    /// <summary>Trigger, launch text and values of one rocket type (RKT-1 to RKT-3).</summary>
    public class RocketRules : WeaponRules, IBlastRules
    {
        private const float MetersToRadians = 0.001f;     // The spread is in meters for each kilometer.
        private const float CircleInSpreads = 2f;         // 94% of the rockets land in two times the spread.
        private const float SpreadInDeviations = 1.1774f; // Half of a normal distribution in two dimensions

        private const string MultipleOfOriginal = "Multiple of the original value.", NeedsRestart = " A change needs a restart of the game.";

        private readonly ConfigEntry<int> quantity;
        private readonly ConfigEntry<float> interval, spread;

        internal ConfigEntry<float> LittleArmorFactor { get; }
        internal ConfigEntry<float> LightArmorFactor { get; }
        internal ConfigEntry<float> HeavyArmorFactor { get; }
        internal ConfigEntry<int> AiSalvo { get; }

        private readonly RocketMotor motor;
        private readonly ConfigEntry<float> burnTime, push, drag;

        /// <summary>RKT-1: the rocket can follow a laser.</summary>
        internal bool Guided { get; }

        internal RocketRules(ConfigFile config, string weapon, RocketValues values)
        {
            Guided = values.Guided;
            quantity = config.Bind(weapon, "Unguided: rockets for each launch", values.Quantity);
            interval = config.Bind(weapon, "Unguided interval", values.Interval, "Seconds between two launches while you hold the trigger.");
            spread = config.Bind(weapon, "Spread", values.Spread, "Half of the rockets land in this radius. Meters for each kilometer.");
            LittleArmorFactor = config.Bind(weapon, "Kill distance: little armor", values.LittleArmorFactor, "Trucks and emplacements. Multiple of the original distance.");
            LightArmorFactor = config.Bind(weapon, "Kill distance: light armored vehicles", values.LightArmorFactor, MultipleOfOriginal);
            HeavyArmorFactor = config.Bind(weapon, "Kill distance: heavy IFVs and anti-aircraft gun vehicles", values.HeavyArmorFactor, MultipleOfOriginal);
            AiSalvo = config.Bind(weapon, "Unguided ripple of AI pilots", values.AiSalvo, "Quantity of rockets.");
            motor = values.Motor;
            if (motor == null) return;
            burnTime = config.Bind(weapon, "Motor: burn time", motor.BurnTime, "Seconds." + NeedsRestart);
            push = config.Bind(weapon, "Motor: total push", motor.Push, "Part of the original value." + NeedsRestart);
            drag = config.Bind(weapon, "Air drag", motor.Drag, MultipleOfOriginal + NeedsRestart);
        }

        public override bool HasLock => false;
        public override LaunchCue NoTargetCue => ImpactSight.Cue;
        public override LaunchCue ReadyCue => Guided ? RocketCues.Shoot : ImpactSight.Cue;

        public override SightArea? Sight => ImpactSight.Area; // RKT-23
        public override bool CanShowLabel(Vector3 position) => Guided || !ImpactSight.IsUnderLabel(position);

        public override TriggerValues Trigger(bool targetSelected) =>
            targetSelected && Guided ? TriggerValues.Ripple(RocketsPlugin.GuidedInterval.Value, 1) : TriggerValues.Ripple(interval.Value, quantity.Value);

        public override float LockRange(SimAircraft sim, WeaponStation station, Unit target) => station.WeaponInfo.targetRequirements.maxRange;

        public override WeaponGuidance AddGuidance(GameObject weapon) => weapon.AddComponent<RocketGuidance>();

        public override void Prepare(WeaponInfo info)
        {
            if (motor != null)
            {
                MissileFlight.ChangeRocket(info.weaponPrefab, burnTime.Value, push.Value, drag.Value, motor.SlowestSpeed);
                info.armorTierEffectiveness = motor.MaximumArmorTier;
            }
            MissileFlight.Of(info); // The first use needs some milliseconds. They must not occur in an attack.
        }

        /// <summary>RKT-15</summary>
        public float BlastFactor(BlastTarget target)
        {
            switch (target)
            {
                case BlastTarget.LittleArmor: return LittleArmorFactor.Value;
                case BlastTarget.LightArmor: return LightArmorFactor.Value;
                case BlastTarget.HeavyArmor: return HeavyArmorFactor.Value;
                default: return 1f;
            }
        }

        /// <summary>An unguided ripple can destroy the unit. The AGR-24 has a better way for armored vehicles: the laser.</summary>
        internal bool IsAreaTarget(Unit unit)
        {
            BlastTarget? type = Blast.TypeOf(unit);
            return type == BlastTarget.LittleArmor || (!Guided && (type == BlastTarget.LightArmor || type == BlastTarget.Fortification));
        }

        /// <summary>The circle of the impact sight, in radians from its center (RKT-12).</summary>
        internal float CircleAngle => CircleInSpreads * spread.Value * MetersToRadians;

        /// <summary>RKT-9: turns the direction of one rocket by a random angle.</summary>
        internal Quaternion RandomError(Quaternion attitude)
        {
            const float largest = 4.3f; // Deviations. The function of the game has no limit.
            float deviation = spread.Value * MetersToRadians / SpreadInDeviations * Mathf.Rad2Deg;
            Vector2 error = Vector2.ClampMagnitude(new Vector2(GaussianRandom.NormalRandom(1f), GaussianRandom.NormalRandom(1f)), largest);
            return Quaternion.AngleAxis(error.magnitude * deviation, attitude * error);
        }

        /// <summary>For rockets, the result is only advice (RKT-3).</summary>
        public override LockCheck Check(SimAircraft sim, WeaponStation station, Unit target)
        {
            if (!Guided) return LockCheck.Yes(0f, 0f);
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
