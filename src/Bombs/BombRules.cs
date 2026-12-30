using BepInEx.Configuration;
using HarmonyLib;
using NOSim.Core;
using UnityEngine;

namespace NOSim.Bombs
{
    /// <summary>What a bomb does after the drop (bombs.md, section 3).</summary>
    internal enum BombType
    {
        /// <summary>PAB: it falls, then its seeker corrects the last meters.</summary>
        Seeker,
        /// <summary>GPO-500: it falls, then it follows the laser.</summary>
        Laser,
        /// <summary>GPO-2P and Demolition Bomb: it flies to a stored position.</summary>
        Stored,
        /// <summary>GBM-500LR: it glides to a stored position and opens.</summary>
        Submunitions,
        /// <summary>GPO-N</summary>
        Unguided
    }

    /// <summary>The default values of one bomb (bombs.md, section 6).</summary>
    internal struct BombValues
    {
        internal BombType Type;
        internal bool Ripples;          // More than one bomb for each press
        internal float Interval, HoldTime;
        internal float GlideDrag;       // 0: no wings
        internal float SideLimit;       // Meters. A target farther to the side of the path gets no bomb. 0: the correction area
        internal float LittleArmor, Tank, Fortification, HardStructure; // Multiples of the original kill distance. 0: no change
        internal float Yield;           // 0: the original value
        internal float ArmorTier;       // The strongest target that the bomb can destroy. 0: the original value
        internal float SearchArea;      // Meters, for submunitions
        internal bool FollowsLaser;     // The laser is optional.
    }

    /// <summary>Trigger, sight and values of one bomb.</summary>
    internal sealed class BombRules : WeaponRules, IBlastRules
    {
        private const string Multiple = "Multiple of the original kill distance.";
        private const float BlastPowerExponent = 1f / 3f; // The game uses the cube root of the yield.

        private static readonly AccessTools.FieldRef<Missile, float> blastYield = AccessTools.FieldRefAccess<Missile, float>(nameof(blastYield));
        private static readonly AccessTools.FieldRef<Missile, bool> impactFuse = AccessTools.FieldRefAccess<Missile, bool>(nameof(impactFuse));
        private static readonly AccessTools.FieldRef<SubmunitionDispenser, float> detectionRange = AccessTools.FieldRefAccess<SubmunitionDispenser, float>(nameof(detectionRange));
        private static readonly AccessTools.FieldRef<SubmunitionDispenser, float> dispenseDistance = AccessTools.FieldRefAccess<SubmunitionDispenser, float>(nameof(dispenseDistance));

        private readonly BombValues values;
        private readonly ConfigEntry<float> interval, littleArmor, tank, fortification, hardStructure;

        internal BombType Type => values.Type;
        internal bool Glides => values.GlideDrag > 0f;
        internal bool Ripples => values.Ripples;
        internal bool FollowsLaser => values.FollowsLaser || Type == BombType.Laser;
        internal bool IsStored => Glides || Type == BombType.Stored;
        internal float Interval => interval.Value;
        internal float HoldTime => values.HoldTime;
        internal float SearchArea => values.SearchArea;

        // From the data of the game
        internal float ArmDelay { get; private set; }
        internal float FinDelay { get; private set; }
        internal float TangibleDelay { get; private set; }
        internal float AltitudeFuse { get; private set; }
        internal float Airburst { get; private set; }
        internal float Yield { get; private set; }
        internal float OpenDistance { get; private set; }
        internal bool HasImpactFuse { get; private set; }
        internal MissileFlight Flight { get; private set; }

        internal BombRules(ConfigFile config, string weapon, BombValues bombValues)
        {
            values = bombValues;
            interval = config.Bind(weapon, "Ripple interval", values.Interval, "Seconds between two bombs while you hold the trigger.");
            littleArmor = config.Bind(weapon, "Kill distance: little armor", Factor(values.LittleArmor), "Trucks and emplacements. " + Multiple);
            tank = config.Bind(weapon, "Kill distance: tanks", Factor(values.Tank), Multiple);
            fortification = config.Bind(weapon, "Kill distance: pillboxes and infantry bunkers", Factor(values.Fortification), Multiple);
            hardStructure = config.Bind(weapon, "Kill distance: hard structures", Factor(values.HardStructure), Multiple);
        }

        private static float Factor(float value) => value > 0f ? value : 1f;

        public override bool HasLock => false;
        public override bool HasOwnTrigger => true;
        public override bool HasOwnHud => true;
        public override bool UsesTeammateLaser => FollowsLaser;
        /// <summary>BMB-13, BMB-16 and BMB-18</summary>
        public override int MaxTargets => values.Ripples ? int.MaxValue : 1;
        public override LaunchCue NoTargetCue => LaunchCue.None;
        public override SightArea? Sight => BombSight.Area;
        public override bool CanShowLabel(Vector3 position) => !BombSight.IsUnderLabel(position);
        public override bool IsOutOfReach(Unit target) => BombSight.IsOutOfReach(target);

        public override TriggerValues Trigger(bool targetSelected) => TriggerValues.Ripple(interval.Value, 1);
        public override LockCheck Check(SimAircraft sim, WeaponStation station, Unit target) => LockCheck.Yes(0f, 0f);
        public override float LockRange(SimAircraft sim, WeaponStation station, Unit target) => station.WeaponInfo.targetRequirements.maxRange;

        public override void Pull(SimAircraft sim, WeaponStation station, in TriggerPull pull) => DropComputer.Get(sim.Aircraft).Pull(station, this, pull);

        internal bool ChangesBlast => littleArmor.Value != 1f || tank.Value != 1f || fortification.Value != 1f || hardStructure.Value != 1f;

        /// <summary>BMB-30</summary>
        public float BlastFactor(BlastTarget target)
        {
            switch (target)
            {
                case BlastTarget.LittleArmor: return littleArmor.Value;
                case BlastTarget.Tank: return tank.Value;
                case BlastTarget.Fortification: return fortification.Value;
                case BlastTarget.HardStructure: return hardStructure.Value;
                default: return 1f;
            }
        }

        /// <summary>A target farther to the side of the path gets no bomb.</summary>
        internal float SideLimit => values.SideLimit > 0f ? values.SideLimit : BombsPlugin.CorrectionLimit.Value;

        /// <summary>BMB-9: the radius of the area that the fins can really reach in the time of the seeker.</summary>
        internal float CorrectionRadius(float speed, float altitude)
        {
            const float usable = 0.25f; // Half of the distance with a constant force, and half of that force, because the turn needs time.
            Flight.Forces(Flight.StrongestAngle, speed, altitude, out float lift, out _);
            float time = BombsPlugin.SeekerTime.Value;
            return Mathf.Min(usable * lift / Flight.Mass * time * time, BombsPlugin.CorrectionLimit.Value);
        }

        /// <summary>The distance at which the explosion destroys trucks.</summary>
        internal float KillRadius
        {
            get
            {
                const float distanceInPowers = 4.7f; // For all yields of the game
                return Mathf.Pow(Yield, BlastPowerExponent) * distanceInPowers * littleArmor.Value;
            }
        }

        /// <summary>BMB-29: outside the shock wave of the game.</summary>
        internal float SafeDistance
        {
            get
            {
                const float endInPowers = 13f, margin = 1.1f;
                return Mathf.Pow(Yield, BlastPowerExponent) * endInPowers * margin;
            }
        }

        // Private fields of the two seekers of the game. The compiler cannot examine these names.
        private const string ArmDelayField = "armDelay", FinDelayField = "finDelay", TangibleDelayField = "tangibleDelay", AltitudeFuseField = "altitudeFuseHeight";

        public override WeaponGuidance AddGuidance(GameObject weapon) => weapon.AddComponent<BombGuidance>();

        public override void Prepare(WeaponInfo info)
        {
            GameObject prefab = info.weaponPrefab;
            Missile missile = prefab.GetComponent<Missile>();
            if (Glides) MissileFlight.ChangeDrag(prefab, values.GlideDrag);
            if (values.Yield > 0f) blastYield(missile) = values.Yield;
            if (values.ArmorTier > 0f) info.armorTierEffectiveness = values.ArmorTier;
            Traverse seeker = Traverse.Create(prefab.GetComponent<MissileSeeker>());
            ArmDelay = seeker.Field<float>(ArmDelayField).Value;
            FinDelay = seeker.Field<float>(FinDelayField).Value;
            TangibleDelay = seeker.Field<float>(TangibleDelayField).Value;
            if (!Glides) AltitudeFuse = seeker.Field<float>(AltitudeFuseField).Value;
            Airburst = info.airburstHeight;
            Yield = missile.GetYield();
            HasImpactFuse = impactFuse(missile);
            if (prefab.TryGetComponent(out SubmunitionDispenser dispenser))
            {
                if (values.SearchArea > 0f) detectionRange(dispenser) = values.SearchArea;
                dispenseDistance(dispenser) = OpenDistance = BombsPlugin.OpenDistance.Value * Units.MetersPerKilometer;
            }
            Flight = MissileFlight.Of(info);
        }
    }
}
