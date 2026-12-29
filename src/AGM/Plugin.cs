using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using NOSim.Core;

namespace NOSim.AGM
{
    [BepInPlugin(Guid, Name, CorePlugin.Version)]
    [BepInDependency(CorePlugin.Guid)]
    public class AgmPlugin : BaseUnityPlugin
    {
        public const string Guid = "nosim.agm";
        private const string Name = "NOSim AGM";
        private const string AllSection = "All missiles";
        private const string FromLastPoint = "Meters from the last lased point.";

        // Spec: agm.md, section 6.
        internal static ConfigEntry<float> SeekerFactor, SeekerMinimum, LockAngle, MaxTargetSpeed;
        internal static ConfigEntry<float> LaserViewAngle, PreviousTargetDistance, SearchDistance, HandoffPart;

        private void Awake()
        {
            SavedSettings saved = SavedSettings.Read(Config);
            SeekerFactor = Config.Bind(AllSection, "Seeker factor", 3f, "Seeker range = visibility of the target x this factor.");
            SeekerMinimum = Config.Bind(AllSection, "Minimum seeker range", 3f, "Kilometers.");
            LockAngle = Config.Bind(AllSection, "Lock angle", 30f, "Degrees from the nose of the aircraft.");
            MaxTargetSpeed = Config.Bind(AllSection, "Maximum target speed", 180f, "Kilometers per hour.");
            HandoffPart = Config.Bind(WeaponNames.Agm48, "Seeker range", 0.667f, "Part of the maximum launch range.");
            LaserViewAngle = Config.Bind(WeaponNames.Agm48, "Laser view angle", 45f, "Degrees from the nose of the missile.");
            PreviousTargetDistance = Config.Bind(WeaponNames.Agm48, "Previous target distance", 100f, FromLastPoint);
            SearchDistance = Config.Bind(WeaponNames.Agm48, "Search distance", 500f, FromLastPoint);

            Register(WeaponNames.Agm68, false);
            Register(WeaponNames.Agm48, true);
            Register(WeaponNames.Atp1, false);
            Register(WeaponNames.At145, false);

            saved.UseNewDefaults(Config);
            CorePlugin.PatchAll(new Harmony(Guid), typeof(AgmPlugin), Logger);
        }

        private void Register(string weapon, bool usesLaser) => Weapons.Register(weapon, new AgmRules(Config, weapon, usesLaser));
    }
}
