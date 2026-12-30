using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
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
        internal static ConfigEntry<float> OwnSensorTime, ViewDistance, AttackFactor, AttackMin, AttackMax, ThreatFactor, FriendlyAircraft, StructureYield, BlastPush;
        internal static ConfigEntry<float> WidthSmall, WidthFriend, WidthMissile, WidthDatalink, WidthOwn, WidthSelected, WidthNearSight;
        internal static ConfigEntry<float> StatusX, StatusY;
        internal static ConfigEntry<bool> MergeSymbols;

        private static readonly List<(Assembly, ManualLogSource)> modules = new List<(Assembly, ManualLogSource)>();

        private void Awake()
        {
            SavedSettings saved = SavedSettings.Read(Config);
            OwnSensorTime = Config.Bind(SensorsSection, "Own sensor time", 6f, "Seconds that a target keeps the state 'own sensor' after a detection.");
            ViewDistance = Config.Bind(SensorsSection, "View distance", 15f, "Kilometers. A target in line of sight and in this distance has the state 'own sensor'.");
            AttackFactor = Config.Bind(SymbolsSection, "Attack distance factor", 1.5f, "Full symbols appear inside: range of the selected weapon x this factor.");
            AttackMin = Config.Bind(SymbolsSection, "Attack distance minimum", 10f, Kilometers);
            AttackMax = Config.Bind(SymbolsSection, "Attack distance maximum", 60f, Kilometers);
            ThreatFactor = Config.Bind(SymbolsSection, "Threat distance factor", 1.5f, "Full symbols appear inside: range of the anti-aircraft weapon of the unit x this factor.");
            FriendlyAircraft = Config.Bind(SymbolsSection, "Friendly aircraft distance", 30f, Kilometers);
            StructureYield = Config.Bind(SymbolsSection, "Structures: smallest explosive", 200f, "Kilograms. Enemy structures have symbols while you select a weapon with this quantity or more.");
            WidthSmall = Config.Bind(SymbolsSection, "Width: small marker", 6f, Pixels);
            WidthFriend = Config.Bind(SymbolsSection, "Width: friendly marker", 8f, Pixels);
            WidthMissile = Config.Bind(SymbolsSection, "Width: missile", 4f, Pixels);
            MergeSymbols = Config.Bind(SymbolsSection, "Merge symbols", true, "The same symbols on top of each other become one symbol with a number.");
            WidthDatalink = Config.Bind(SymbolsSection, "Width: datalink", 11f, Pixels);
            WidthOwn = Config.Bind(SymbolsSection, "Width: own sensor", 15f, Pixels);
            WidthSelected = Config.Bind(SymbolsSection, "Width: selected", 23f, Pixels);
            WidthNearSight = Config.Bind(SymbolsSection, "Width: near the sight", 11f, Pixels + " For weapons with an impact sight.");
            StatusX = Config.Bind(StatusSection, "Position X", 19f, HudUnits);
            StatusY = Config.Bind(StatusSection, "Position Y", -23f, HudUnits);

            AddVolume(SoundCue.Lock, "Volume: lock");
            AddVolume(SoundCue.LockLost, "Volume: lock lost");
            AddVolume(SoundCue.LaunchRefused, "Volume: launch refused");
            AddVolume(SoundCue.Handoff, "Volume: handoff");
            AddVolume(SoundCue.Loft, "Volume: loft");
            TargetKeys.Set(
                (new ControlBinding(Config, KeysSection, "Up"), Vector2.up),
                (new ControlBinding(Config, KeysSection, "Down"), Vector2.down),
                (new ControlBinding(Config, KeysSection, "Left"), Vector2.left),
                (new ControlBinding(Config, KeysSection, "Right"), Vector2.right));

            Balance.Bind(Config);
            Balance.BindPush(Config);
            saved.UseNewDefaults(Config);
            PatchAll(new Harmony(Guid), typeof(CorePlugin), Logger);
        }

        private void AddVolume(SoundCue cue, string name) =>
            Sounds.AddVolume(cue, Config.Bind(SoundsSection, name, 1f, new ConfigDescription("0 is off.", new AcceptableValueRange<float>(0f, 1f))));

        private void Start()
        {
            foreach ((Assembly assembly, ManualLogSource log) in modules) CompileNow(assembly, log);
            modules.Clear();
        }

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
            modules.Add((inAssemblyOf.Assembly, log));
        }

        /// <summary>
        /// The game compiles each function at its first use, which can cause a stutter during a flight. We do it while the game starts.
        /// All plugins must be loaded before this. If not, our functions can contain a copy of a game function without the changes of the other plugins.
        /// </summary>
        private static void CompileNow(Assembly assembly, ManualLogSource log)
        {
            const BindingFlags own = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            Stopwatch clock = Stopwatch.StartNew();
            int count = 0;
            foreach (Type type in AccessTools.GetTypesFromAssembly(assembly))
            {
                if (type.ContainsGenericParameters) continue;
                try
                {
                    RuntimeHelpers.RunClassConstructor(type.TypeHandle);
                    foreach (MethodBase method in type.GetMethods(own).Cast<MethodBase>().Concat(type.GetConstructors(own)))
                    {
                        if (method.IsAbstract || method.ContainsGenericParameters) continue;
                        method.MethodHandle.GetFunctionPointer();
                        count++;
                    }
                }
                catch (Exception e)
                {
                    log.LogWarning($"'{type.Name}' is not prepared: {(e.InnerException ?? e).Message}");
                }
            }
            log.LogInfo($"{count} functions prepared in {clock.ElapsedMilliseconds} ms.");
        }
    }
}
