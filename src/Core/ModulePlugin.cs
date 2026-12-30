using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;

namespace NOSim.Core
{
    /// <summary>The start of one module: it reads the settings, adds its weapons and changes the game.</summary>
    public abstract class ModulePlugin : BaseUnityPlugin
    {
        protected const string AiSection = "AI pilots";
        public const string Kilometers = "Kilometers.";
        /// <summary>The end of the description of a setting.</summary>
        public const string NeedsRestart = " A change needs a restart of the game.";

        protected void Awake()
        {
            SavedSettings saved = SavedSettings.Read(Config);
            Prepare();
            saved.UseNewDefaults(Config);
            CorePlugin.PatchAll(new Harmony(Info.Metadata.GUID), GetType(), Logger);
        }

        /// <summary>CORE-46</summary>
        protected ConfigEntry<float> BindAiError(float meters) =>
            Config.Bind(AiSection, "Aim error", meters, "Average in meters, for an AI pilot with full skill. The error is larger with less skill.");

        /// <summary>Makes all settings and registers the weapons.</summary>
        protected abstract void Prepare();
    }
}
