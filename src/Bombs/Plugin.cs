using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using NOSim.Core;

namespace NOSim.Bombs
{
    [BepInPlugin(Guid, Name, CorePlugin.Version)]
    [BepInDependency(CorePlugin.Guid)]
    public class BombsPlugin : BaseUnityPlugin
    {
        public const string Guid = "nosim.bombs";
        private const string Name = "NOSim Bombs";
        private const float NoHardStructures = 7f, AllArmor = 10f; // The game uses 8 for shelters and bunkers.
        private const string AllSection = "All bombs", AiSection = "AI pilots";

        // Spec: bombs.md, section 6.
        internal static ConfigEntry<float> SeekerTime, CorrectionLimit, LaserTime, OpenDistance, LoftAngle, FullTime, AiError;

        internal static ConfigEntry<int> AiRow, AiLongRow;

        private void Awake()
        {
            SavedSettings saved = SavedSettings.Read(Config);
            SeekerTime = Config.Bind(AllSection, "PAB: seeker time", 3f, "Seconds before the impact.");
            CorrectionLimit = Config.Bind(AllSection, "PAB: limit of the correction area", 40f, "Meters. The radius of the circle on the HUD is never larger.");
            LaserTime = Config.Bind(AllSection, "GPO: laser time", 10f, "Seconds before the impact.");
            OpenDistance = Config.Bind(AllSection, "GBM: opening distance", 1f, "Kilometers. A change needs a restart of the game.");
            LoftAngle = Config.Bind(AllSection, "Loft: climb angle", 30f, "Degrees.");
            FullTime = Config.Bind(AllSection, "Sight: full line", 10f, "Seconds until the drop.");
            AiError = Config.Bind(AiSection, "Aim error", 25f, "Average in meters, for an AI pilot with full skill. The error is larger with less skill.");

            AiRow = Config.Bind(AiSection, "Row of PABs", 3, "Bombs for each target.");
            AiLongRow = Config.Bind(AiSection, "Row of PABs, large load", 6, "Bombs for each target, for an aircraft with 24 bombs or more.");

            BombValues pab = new BombValues { Type = BombType.Seeker, Ripples = true, Fortification = 0.55f };
            Add(WeaponNames.Pab125, With(pab, 0.15f, 1.53f, 0.62f));
            Add(WeaponNames.Pab125Hd, With(pab, 0.15f, 1.53f, 0.62f));
            Add(WeaponNames.Pab250, With(pab, 0.15f, 1.55f, 0.52f, fortification: 0.7f));
            Add(WeaponNames.Pab80Lr, With(pab, 0.25f, 1.4f, 0.68f, glideDrag: 0.026f));
            Add(WeaponNames.Pab250Lr, With(pab, 0.3f, 1.55f, 0.52f, glideDrag: 0.05f, fortification: 0.7f));
            Add(WeaponNames.Gpo500, new BombValues { Type = BombType.Laser, Interval = 0.2f, SideLimit = 150f, LittleArmor = 1.15f, Tank = 0.4f, HardStructure = 0.3f, ArmorTier = NoHardStructures });
            Add(WeaponNames.Gpo2P, new BombValues { Type = BombType.Stored, FollowsLaser = true, Interval = 0.2f, SideLimit = 200f, LittleArmor = 1.15f, Tank = 0.42f, Yield = 475f });
            Add(WeaponNames.Gbm500Lr, new BombValues { Type = BombType.Submunitions, Ripples = true, Interval = 0.25f, GlideDrag = 0.05f, SearchArea = 300f });
            Add(WeaponNames.Demolition, new BombValues { Type = BombType.Stored, Interval = 1f, SideLimit = 300f, ArmorTier = AllArmor });
            Add(WeaponNames.GpoN, new BombValues { Type = BombType.Unguided, Interval = 1f, HoldTime = 1f, SideLimit = 200f, ArmorTier = AllArmor });
            Add(WeaponNames.GpoNStrategic, new BombValues { Type = BombType.Unguided, Interval = 1f, HoldTime = 1f, SideLimit = 400f, ArmorTier = AllArmor });

            saved.UseNewDefaults(Config);
            CorePlugin.PatchAll(new Harmony(Guid), typeof(BombsPlugin), Logger);
        }

        private void Add(string weapon, BombValues values) => Weapons.Register(weapon, new BombRules(Config, weapon, values));

        private static BombValues With(BombValues values, float interval, float littleArmor, float tank, float glideDrag = 0f, float fortification = 0f)
        {
            values.Interval = interval;
            values.LittleArmor = littleArmor;
            values.Tank = tank;
            values.GlideDrag = glideDrag;
            if (fortification > 0f) values.Fortification = fortification;
            return values;
        }
    }
}
