using System.Collections.Generic;
using System.Text;
using HarmonyLib;
using NuclearOption.PhysicalHUD;
using NuclearOption.UIStyleSystem;
using TMPro;
using UnityEngine;

namespace NOSim.Core
{
    public static class Hud
    {
        internal static TextMeshPro TextTemplate;
        public static bool IsPhysical => SceneSingleton<HUDModeManager>.i != null && SceneSingleton<HUDModeManager>.i.IsPhysical3D;

        /// <summary>Makes a text in the style of the launch text. Returns null if the HUD is not ready.</summary>
        public static TextMeshPro CreateText(string name, Transform parent, TextAlignmentOptions alignment)
        {
            if (TextTemplate == null) TextTemplate = FindTemplate();
            if (TextTemplate == null) return null;
            TextMeshPro text = Object.Instantiate(TextTemplate.gameObject, parent, false).GetComponent<TextMeshPro>();
            text.name = name;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.alignment = alignment;
            text.enabled = true;
            return text;
        }

        private static readonly AccessTools.FieldRef<PhysicalHUDRoot, GameObject> physicalMissilePrefab = AccessTools.FieldRefAccess<PhysicalHUDRoot, GameObject>(nameof(physicalMissilePrefab));
        private static readonly AccessTools.FieldRef<PhysicalHUDMissileState, TextMeshPro> hint = AccessTools.FieldRefAccess<PhysicalHUDMissileState, TextMeshPro>(nameof(hint));

        /// <summary>The launch text of the missile HUD, also if the pilot did not select a missile before.</summary>
        private static TextMeshPro FindTemplate()
        {
            PhysicalHUDRoot root = SceneSingleton<PhysicalHUDRoot>.i;
            GameObject prefab = root != null ? physicalMissilePrefab(root) : null;
            return prefab != null && prefab.TryGetComponent(out PhysicalHUDMissileState state) ? hint(state) : null;
        }
    }

    /// <summary>The sights of the modules, on the three parts of the HUD that can show them.</summary>
    internal static class Sights
    {
        internal static void Show(MonoBehaviour hudPart, Aircraft aircraft, WeaponStation station, WeaponRules rules)
        {
            WeaponSight sight = rules.AddSight(hudPart.gameObject);
            if (sight != null) sight.Show(aircraft, station, rules);
        }

        /// <summary>Returns true if the HUD part of the game must stay.</summary>
        internal static bool TryReplace(MonoBehaviour hudPart, Aircraft aircraft, WeaponStation station)
        {
            WeaponRules rules = Weapons.Get(station);
            if (rules == null || !rules.HasOwnHud || !GameManager.IsLocalAircraft(aircraft)) return true;
            Show(hudPart, aircraft, station, rules);
            return false;
        }
    }

    [HarmonyPatch(typeof(PhysicalHUDBombingState), nameof(PhysicalHUDBombingState.UpdateWeaponDisplay))]
    internal static class SightOfBombs
    {
        private static bool Prefix(PhysicalHUDBombingState __instance, Aircraft aircraft, WeaponStation ___weaponStation) => Sights.TryReplace(__instance, aircraft, ___weaponStation);
    }

    /// <summary>Launch text for module weapons. Other weapons keep the text of the game.</summary>
    [HarmonyPatch(typeof(PhysicalHUDMissileState), nameof(PhysicalHUDMissileState.UpdateWeaponDisplay))]
    internal static class LaunchText
    {
        /// <summary>The game shows glide bombs as missiles.</summary>
        private static bool Prefix(PhysicalHUDMissileState __instance, Aircraft aircraft, WeaponStation ___weaponStation) => Sights.TryReplace(__instance, aircraft, ___weaponStation);

        private static void Postfix(Aircraft aircraft, WeaponStation ___weaponStation, TextMeshPro ___hint, MeshRenderer ___noShoot, bool ___hidden)
        {
            if (Show(aircraft, ___weaponStation, ___hint) && !___hidden) ___noShoot.enabled = !SimAircraft.Get(aircraft).Ready;
        }

        /// <summary>Returns false if the HUD of the game must not change.</summary>
        internal static bool Show(Aircraft aircraft, WeaponStation station, TextMeshPro hint)
        {
            if (hint == null) return false;
            Hud.TextTemplate = hint;
            WeaponRules rules = Weapons.Get(station);
            if (rules != null && rules.HasOwnHud)
            {
                hint.enabled = false;
                return false;
            }
            if (rules == null || !GameManager.IsLocalAircraft(aircraft) || ThemeManager.Active == null) return false;

            SimAircraft sim = SimAircraft.Get(aircraft);
            hint.enabled = station.Ammo > 0 && !station.SafetyIsOn(aircraft) && !aircraft.gearDeployed;
            if (!hint.enabled) return false;
            if (hint.text != sim.Cue.Text) hint.text = sim.Cue.Text;
            ColorTheme theme = ThemeManager.Active.ColorTheme;
            hint.color = sim.RecentlyRefused ? theme.Warning : theme.AllClear;
            return true;
        }
    }

    /// <summary>The game has a different HUD part for laser-guided weapons, such as rockets.</summary>
    [HarmonyPatch(typeof(PhysicalHUDLaserGuidedState), nameof(PhysicalHUDLaserGuidedState.UpdateWeaponDisplay))]
    internal static class LaunchTextOfLaserWeapons
    {
        private static void Postfix(PhysicalHUDLaserGuidedState __instance, Aircraft aircraft, WeaponStation ___weaponStation, TextMeshPro ___hint, MeshRenderer ___noShoot, bool ___hidden)
        {
            WeaponRules rules = Weapons.Get(___weaponStation);
            if (rules == null || !GameManager.IsLocalAircraft(aircraft)) return;
            // The large cross tells that a launch is not possible. A weapon without a lock always launches.
            if (LaunchText.Show(aircraft, ___weaponStation, ___hint) && !___hidden) ___noShoot.enabled = rules.HasLock && !SimAircraft.Get(aircraft).Ready;
            Sights.Show(__instance, aircraft, ___weaponStation, rules); // After the launch text, because the sight can move it
        }
    }

    /// <summary>The range scale shows the shorter of the missile range and the lock range.</summary>
    [HarmonyPatch(typeof(PhysicalHUDMissileState), GameMembers.CalcWeaponRange)]
    internal static class RangeScale
    {
        private static void Postfix(Aircraft aircraft, WeaponStation ___weaponStation, ref float ___maxRange, ref float ___noEscapeRange)
        {
            ___maxRange = Shorter(aircraft, ___weaponStation, ___maxRange);
            ___noEscapeRange = Mathf.Min(___noEscapeRange, ___maxRange);
        }

        internal static float Shorter(Aircraft aircraft, WeaponStation station, float range)
        {
            WeaponRules rules = Weapons.Get(station);
            if (rules == null || !GameManager.IsLocalAircraft(aircraft)) return range;
            List<Unit> targets = aircraft.weaponManager.GetTargetList();
            if (targets.Count == 0 || targets[0] == null) return range;
            return Mathf.Min(range, rules.LockRange(station, targets[0]));
        }
    }

    [HarmonyPatch(typeof(PhysicalHUDLaserGuidedState), GameMembers.CalcWeaponRange)]
    internal static class RangeScaleOfLaserWeapons
    {
        private static void Postfix(Aircraft aircraft, WeaponStation ___weaponStation, ref float ___maxRange) =>
            ___maxRange = RangeScale.Shorter(aircraft, ___weaponStation, ___maxRange);
    }

    /// <summary>CORE-41: the label with the type and the distance must not cover the sight.</summary>
    [HarmonyPatch(typeof(PhysicalHMDCenter), GameMembers.UpdateTargetInfo)]
    internal static class HideLabelOnSight
    {
        private static bool Prefix(TextMeshPro ___targetInfo)
        {
            if (!GameManager.GetLocalAircraft(out Aircraft aircraft) || aircraft.weaponManager == null || aircraft.NetworkHQ == null) return true;
            WeaponRules rules = Weapons.Get(aircraft.weaponManager.currentWeaponStation);
            List<Unit> targets = aircraft.weaponManager.GetTargetList();
            if (rules == null || targets.Count == 0 || targets[0] == null || !aircraft.NetworkHQ.TryGetKnownPosition(targets[0], out GlobalPosition known)) return true;
            if (rules.CanShowLabel(known.ToLocalPosition())) return true;
            if (___targetInfo.enabled) ___targetInfo.enabled = false;
            return false;
        }
    }
    /// <summary>One line for each missile of the player in flight.</summary>
    public static class MissileStatusPanel
    {
        private const int MaxLines = 5;
        private const string ObjectName = "NOSim missile status";
        private const string NoTargetCode = "---";

        private static readonly List<IMissileStatus> missiles = new List<IMissileStatus>();
        private static readonly StringBuilder builder = new StringBuilder();
        private static TextMeshPro text;
        private static float lastUpdate;

        public static void Add(IMissileStatus missile) => missiles.Add(missile);

        internal static void Refresh()
        {
            if (Time.unscaledTime - lastUpdate < 0.2f) return;
            lastUpdate = Time.unscaledTime;
            for (int i = missiles.Count - 1; i >= 0; i--)
                if (!missiles[i].Alive) missiles.RemoveAt(i);

            bool show = missiles.Count > 0 && Hud.IsPhysical && ThemeManager.Active != null && GameManager.GetLocalAircraft(out _);
            if (!show)
            {
                if (text != null) text.enabled = false;
                return;
            }
            if (text == null && !CreateText()) return;

            ColorTheme theme = ThemeManager.Active.ColorTheme;
            string warning = ColorUtility.ToHtmlStringRGB(theme.Warning);
            builder.Clear();
            for (int i = 0; i < missiles.Count && i < MaxLines; i++)
            {
                IMissileStatus m = missiles[i];
                string target = m.Target != null && m.Target.definition != null ? m.Target.definition.code : NoTargetCode;
                string line = $"{m.Weapon} {target} {m.Guidance} {Mathf.Max(0, Mathf.CeilToInt(m.Seconds))}s";
                builder.Append(m.Guidance.IsWarning ? $"<color=#{warning}>{line}</color>\n" : line + "\n");
            }
            text.color = theme.AllClear;
            text.text = builder.ToString();
            text.transform.localPosition = new Vector3(CorePlugin.StatusX.Value, CorePlugin.StatusY.Value, text.transform.localPosition.z);
            text.enabled = true;
        }

        private static bool CreateText()
        {
            PhysicalHUDRoot root = SceneSingleton<PhysicalHUDRoot>.i;
            text = root != null ? Hud.CreateText(ObjectName, root.HUDCenter, TextAlignmentOptions.TopLeft) : null;
            if (text == null) return false;
            text.richText = true;
            text.rectTransform.pivot = new Vector2(0f, 1f);
            return true;
        }
    }
}
