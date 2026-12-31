using BepInEx.Configuration;
using NOSim.Core;
using UnityEngine;

namespace NOSim.Rockets
{
    /// <summary>The default values of one rocket type (rockets.md, section 6).</summary>
    internal struct RocketValues
    {
        internal bool Guided;
        internal int Quantity, AiSalvo, AiFirstRockets;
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
    public class RocketRules : WeaponRules
    {
        private const float MetersToRadians = 0.001f;     // The spread is in meters for each kilometer.
        private const float CircleInSpreads = 2f;         // 94% of the rockets land in two times the spread.
        private const float SpreadInDeviations = 1.1774f; // Half of a normal distribution in two dimensions

        private static readonly LaunchCondition[] laserConditions =
        {
            LaunchConditions.KnownPosition, LaunchConditions.View, LaunchConditions.OwnLaser, // RKT-4
            LaunchConditions.Range, LaunchConditions.NotTooClose, LaunchConditions.Angle(LargestAngle)
        };

        private readonly ConfigEntry<float> spread;
        private readonly WeaponTrigger guidedTrigger, unguidedTrigger;

        internal KillDistances KillDistances { get; }
        internal ConfigEntry<int> AiSalvo { get; }
        /// <summary>RKT-30: a helicopter launches these first, to see where they land.</summary>
        internal ConfigEntry<int> AiFirstRockets { get; }

        private readonly ConfigEntry<int> quantity;

        /// <summary>The nearest quantity that the trigger can launch, for example only pairs.</summary>
        internal int WholeLaunches(float rockets) => Mathf.Max(Mathf.RoundToInt(rockets / quantity.Value), 1) * quantity.Value;

        private readonly RocketMotor motor;
        private readonly ConfigEntry<float> burnTime, push, drag;

        /// <summary>RKT-1: the rocket can follow a laser.</summary>
        internal bool Guided { get; }

        internal RocketRules(ConfigFile config, string weapon, RocketValues values)
        {
            Guided = values.Guided;
            quantity = config.Bind(weapon, "Unguided: rockets for each launch", values.Quantity);
            ConfigEntry<float> interval = config.Bind(weapon, "Unguided interval", values.Interval, "Seconds between two launches while you hold the trigger.");
            spread = config.Bind(weapon, "Spread", values.Spread, "Half of the rockets land in this radius. Meters for each kilometer.");
            unguidedTrigger = LaunchTrigger.Ripple(interval, quantity);
            guidedTrigger = Guided ? LaunchTrigger.Ripple(RocketsPlugin.GuidedInterval) : unguidedTrigger;
            KillDistances = new KillDistances(config, weapon)
                .Add(BlastTarget.LittleArmor, "little armor", values.LittleArmorFactor, "Trucks and emplacements. ")
                .Add(BlastTarget.LightArmor, "light armored vehicles", values.LightArmorFactor)
                .Add(BlastTarget.HeavyArmor, "heavy IFVs and anti-aircraft gun vehicles", values.HeavyArmorFactor);
            AiSalvo = config.Bind(weapon, "Unguided ripple of AI pilots", values.AiSalvo, "Quantity of rockets for a group of five units.");
            AiFirstRockets = config.Bind(weapon, "First rockets of AI helicopters", values.AiFirstRockets, "Quantity of rockets before the ripple.");
            motor = values.Motor;
            if (motor == null) return;
            burnTime = config.Bind(weapon, "Motor: burn time", motor.BurnTime, "Seconds." + ModulePlugin.NeedsRestart);
            push = config.Bind(weapon, "Motor: total push", motor.Push, "Part of the original value." + ModulePlugin.NeedsRestart);
            drag = config.Bind(weapon, "Air drag", motor.Drag, KillDistances.MultipleOfOriginal + ModulePlugin.NeedsRestart);
        }

        public override bool HasLock => false;
        public override bool ObeysConditions => Guided; // RKT-24
        public override LaunchCue NoTargetCue => SightCue;
        public override LaunchCue ReadyCue => Guided ? base.ReadyCue : SightCue;

        public override WeaponSight AddSight(GameObject hudPart) => WeaponSight.On<ImpactSight>(hudPart);
        public override bool CanShowLabel(Vector3 position) => Guided || base.CanShowLabel(position);

        public override WeaponTrigger Trigger(bool targetSelected) => targetSelected ? guidedTrigger : unguidedTrigger;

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

        /// <summary>The AGR-18 has no conditions (RKT-3).</summary>
        protected override LaunchCondition[] Conditions => Guided ? laserConditions : LaunchConditions.None;

        private static float LargestAngle(in LaunchSituation situation) =>
            Mathf.Min(situation.Weapon.targetRequirements.minAlignment, situation.Distance / Units.MetersPerKilometer * RocketsPlugin.AngleForKilometer.Value);
    }
}
