using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace NOSim.Core
{
    [BepInPlugin(Guid, Name, Version)]
    public class CorePlugin : BaseUnityPlugin
    {
        public const string Guid = "nosim.core";
        public const string Version = "0.1.0"; // All modules have the same version.
        private const string Name = "NOSim Core";

        // Sections and units of the settings
        private const string SensorsSection = "Sensors", SymbolsSection = "Symbols", StatusSection = "Missile status", KeysSection = "Target keys", SoundsSection = "Sounds";
        private const string Kilometers = "Kilometers.", Pixels = "Pixels on a 1080p screen.", HudUnits = "HUD units from the center.";

        // Spec: core.md, section 6.
        internal static ConfigEntry<float> OwnSensorTime, ViewDistance, AttackFactor, AttackMin, AttackMax, ThreatFactor, FriendlyAircraft;
        internal static ConfigEntry<float> WidthSmall, WidthFriend, WidthMissile, WidthDatalink, WidthOwn, WidthSelected;
        internal static ConfigEntry<float> StatusX, StatusY;
        internal static ConfigEntry<bool> MergeSymbols;

        private void Awake()
        {
            OwnSensorTime = Config.Bind(SensorsSection, "Own sensor time", 6f, "Seconds that a target keeps the state 'own sensor' after a detection.");
            ViewDistance = Config.Bind(SensorsSection, "View distance", 15f, "Kilometers. A target in line of sight and in this distance has the state 'own sensor'.");
            AttackFactor = Config.Bind(SymbolsSection, "Attack distance factor", 1.5f, "Full symbols appear inside: range of the selected weapon x this factor.");
            AttackMin = Config.Bind(SymbolsSection, "Attack distance minimum", 10f, Kilometers);
            AttackMax = Config.Bind(SymbolsSection, "Attack distance maximum", 60f, Kilometers);
            ThreatFactor = Config.Bind(SymbolsSection, "Threat distance factor", 1.5f, "Full symbols appear inside: range of the anti-aircraft weapon of the unit x this factor.");
            FriendlyAircraft = Config.Bind(SymbolsSection, "Friendly aircraft distance", 30f, Kilometers);
            WidthSmall = Config.Bind(SymbolsSection, "Width: small marker", 6f, Pixels);
            WidthFriend = Config.Bind(SymbolsSection, "Width: friendly marker", 8f, Pixels);
            WidthMissile = Config.Bind(SymbolsSection, "Width: missile", 4f, Pixels);
            MergeSymbols = Config.Bind(SymbolsSection, "Merge symbols", true, "The same symbols on top of each other become one symbol with a number.");
            WidthDatalink = Config.Bind(SymbolsSection, "Width: datalink", 11f, Pixels);
            WidthOwn = Config.Bind(SymbolsSection, "Width: own sensor", 15f, Pixels);
            WidthSelected = Config.Bind(SymbolsSection, "Width: selected", 23f, Pixels);
            StatusX = Config.Bind(StatusSection, "Position X", 19f, HudUnits);
            StatusY = Config.Bind(StatusSection, "Position Y", -23f, HudUnits);

            AddVolume(SoundCue.Lock, "Volume: lock");
            AddVolume(SoundCue.LockLost, "Volume: lock lost");
            AddVolume(SoundCue.LaunchRefused, "Volume: launch refused");
            AddVolume(SoundCue.Handoff, "Volume: handoff");
            TargetKeys.Set(
                (new ControlBinding(Config, KeysSection, "Up"), Vector2.up),
                (new ControlBinding(Config, KeysSection, "Down"), Vector2.down),
                (new ControlBinding(Config, KeysSection, "Left"), Vector2.left),
                (new ControlBinding(Config, KeysSection, "Right"), Vector2.right));

            PatchAll(new Harmony(Guid), typeof(CorePlugin), Logger);
        }

        private void AddVolume(SoundCue cue, string name) =>
            Sounds.AddVolume(cue, Config.Bind(SoundsSection, name, 1f, new ConfigDescription("0 is off.", new AcceptableValueRange<float>(0f, 1f))));

        private void Update() => TargetKeys.Update();

        private void LateUpdate() => MissileStatusPanel.Refresh();

        /// <summary>Loads each patch class separately, so one broken patch does not stop the others.</summary>
        public static void PatchAll(Harmony harmony, Type inAssemblyOf, ManualLogSource log)
        {
            int loaded = 0, failed = 0;
            foreach (Type type in AccessTools.GetTypesFromAssembly(inAssemblyOf.Assembly))
            {
                if (type.GetCustomAttributes(typeof(HarmonyPatch), false).Length == 0) continue;
                try
                {
                    harmony.CreateClassProcessor(type).Patch();
                    loaded++;
                }
                catch (Exception e)
                {
                    failed++;
                    log.LogError($"Change '{type.Name}' did not load: {e.InnerException ?? e}");
                }
            }
            log.LogInfo($"{loaded} changes loaded, {failed} failed.");
        }
    }
}
