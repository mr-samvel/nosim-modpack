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
        private const string AllSection = "All rockets", AiSection = "AI pilots";

        // Spec: rockets.md, section 6.
        internal static ConfigEntry<float> GuidedInterval, LaserViewAngle, AngleForKilometer;
        internal static ConfigEntry<int> AiGroup;
        internal static ConfigEntry<float> AiAreaFar, AiAreaNear;

        private void Awake()
        {
            GuidedInterval = Config.Bind(AllSection, "Guided interval", 1f, "Seconds between two guided rockets while you hold the trigger.");
            LaserViewAngle = Config.Bind(AllSection, "Laser view angle", 10f, "Degrees from the nose of the rocket.");
            AngleForKilometer = Config.Bind(AllSection, "Launch angle at short range", 2f, "Degrees for each kilometer to the target. The text SHOOT uses it.");
            AiGroup = Config.Bind(AiSection, "Smallest group for an unguided ripple", 3, "Vehicles with little armor.");
            AiAreaFar = Config.Bind(AiSection, "Unguided ripple: start", 2.5f, "Kilometers.");
            AiAreaNear = Config.Bind(AiSection, "Unguided ripple: end", 0.8f, "Kilometers.");

            Weapons.Register(WeaponNames.Agr18, new RocketRules(Config, WeaponNames.Agr18, new RocketValues
            {
                Quantity = 2, Interval = 0.2f, Spread = 3f, LittleArmorFactor = 1.6f, ArmoredFactor = 1f, AiSalvo = 14
            }));
            Weapons.Register(WeaponNames.Agr24, new RocketRules(Config, WeaponNames.Agr24, new RocketValues
            {
                Quantity = 1, Interval = 0.3f, Spread = 1.5f, LittleArmorFactor = 2.1f, ArmoredFactor = 1.45f, AiSalvo = 4
            }));

            CorePlugin.PatchAll(new Harmony(Guid), typeof(RocketsPlugin), Logger);
        }
    }
}
