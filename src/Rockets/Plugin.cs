using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using NOSim.Core;

namespace NOSim.Rockets
{
    [BepInPlugin(Guid, Name, CorePlugin.Version)]
    [BepInDependency(CorePlugin.Guid)]
    public class RocketsPlugin : BaseUnityPlugin
    {
        public const string Guid = "nosim.rockets";
        private const string Name = "NOSim Rockets";
        private const string AllSection = "All rockets", AiSection = "AI pilots", SightSection = "Impact sight", Kilometers = "Kilometers.";

        // Spec: rockets.md, section 6.
        internal static ConfigEntry<float> GuidedInterval, LaserViewAngle, AngleForKilometer;
        internal static ConfigEntry<int> AiGroup;
        internal static ConfigEntry<float> AiAreaFar, AiAreaNear, AiError;
        internal static ConfigEntry<float> SightFull, SightFar, SightNear;

        private void Awake()
        {
            SavedSettings saved = SavedSettings.Read(Config);
            GuidedInterval = Config.Bind(AllSection, "Guided interval", 0.7f, "Seconds between two guided rockets while you hold the trigger.");
            LaserViewAngle = Config.Bind(AllSection, "Laser view angle", 10f, "Degrees from the nose of the rocket.");
            AngleForKilometer = Config.Bind(AllSection, "Launch angle at short range", 2f, "Degrees for each kilometer to the target. The text SHOOT uses it.");
            AiGroup = Config.Bind(AiSection, "Smallest group for an unguided ripple", 3, "Vehicles with little armor.");
            AiAreaFar = Config.Bind(AiSection, "Unguided ripple: start", 2.5f, Kilometers);
            AiError = Config.Bind(AiSection, "Aim error", 12f, "Average in meters, for an AI pilot with full skill. The error is larger with less skill.");
            AiAreaNear = Config.Bind(AiSection, "Unguided ripple: end", 0.8f, Kilometers);
            SightFull = Config.Bind(SightSection, "Arc: full circle", 4f, Kilometers);
            SightFar = Config.Bind(SightSection, "Arc: line at the start of an attack", 2.5f, Kilometers);
            SightNear = Config.Bind(SightSection, "Arc: line at the end of an attack", 0.8f, Kilometers);

            Weapons.Register(WeaponNames.Agr18, new RocketRules(Config, WeaponNames.Agr18, new RocketValues
            {
                Quantity = 2, Interval = 0.2f, Spread = 5f, LittleArmorFactor = 2.2f, LightArmorFactor = 1.55f, HeavyArmorFactor = 1f, AiSalvo = 14,
                Motor = new RocketMotor { BurnTime = 0.15f, Push = 0.55f, Drag = 2f, SlowestSpeed = 100f, MaximumArmorTier = 3f }
            }));
            Weapons.Register(WeaponNames.Agr24, new RocketRules(Config, WeaponNames.Agr24, new RocketValues
            {
                Guided = true, Quantity = 1, Interval = 0.3f, Spread = 1.5f, LittleArmorFactor = 2.1f, LightArmorFactor = 1.45f, HeavyArmorFactor = 1.45f, AiSalvo = 4
            }));
            saved.UseNewDefaults(Config);
            CorePlugin.PatchAll(new Harmony(Guid), typeof(RocketsPlugin), Logger);
        }
    }
}
