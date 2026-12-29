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
        private const string ToneName = "NOSim handoff";
        private static AudioClip tone;

        public static bool IsPhysical => SceneSingleton<HUDModeManager>.i != null && SceneSingleton<HUDModeManager>.i.IsPhysical3D;

        /// <summary>Two short tones for a handoff.</summary>
        public static void PlayHandoffTone()
        {
            if (tone == null)
            {
                const int rate = 44100;
                float[] data = new float[rate / 4];
                for (int i = 0; i < data.Length; i++)
                {
                    float t = (float)i / rate;
                    bool second = t > 0.125f;
                    float inTone = second ? t - 0.125f : t;
                    float envelope = Mathf.Clamp01(inTone / 0.005f) * Mathf.Clamp01((0.09f - inTone) / 0.02f);
                    data[i] = Mathf.Sin(2f * Mathf.PI * (second ? 1320f : 990f) * t) * envelope * 0.25f;
                }
                tone = AudioClip.Create(ToneName, data.Length, 1, rate, false);
                tone.SetData(data, 0);
                tone.hideFlags = HideFlags.HideAndDontSave;
            }
            if (SoundManager.i != null) SoundManager.PlayInterfaceOneShot(tone);
        }
    }

    /// <summary>Launch text for module weapons. Other weapons keep the text of the game.</summary>
    [HarmonyPatch(typeof(PhysicalHUDMissileState), nameof(PhysicalHUDMissileState.UpdateWeaponDisplay))]
    internal static class LaunchText
    {
        private static void Postfix(Aircraft aircraft, WeaponStation ___weaponStation, TextMeshPro ___hint, MeshRenderer ___noShoot, bool ___hidden)
        {
            if (___hint == null) return;
            Hud.TextTemplate = ___hint;
            WeaponRules rules = Weapons.Get(___weaponStation);
            if (rules == null || !GameManager.IsLocalAircraft(aircraft) || ThemeManager.Active == null) return;

            SimAircraft sim = SimAircraft.Get(aircraft);
            bool show = ___weaponStation.Ammo > 0 && !___weaponStation.SafetyIsOn(aircraft) && !aircraft.gearDeployed;
            ___hint.enabled = show;
            if (!show) return;
            string text = sim.Cue.Text;
            if (!rules.LockNecessary && !sim.Locked) text += "\n" + LaunchCue.Unguided;
            if (___hint.text != text) ___hint.text = text;
            ColorTheme theme = ThemeManager.Active.ColorTheme;
            ___hint.color = sim.RecentlyRefused ? theme.Warning : theme.AllClear;
            if (!___hidden) ___noShoot.enabled = !sim.Locked && rules.LockNecessary;
        }
    }

    /// <summary>The range scale shows the shorter of the missile range and the lock range.</summary>
    [HarmonyPatch(typeof(PhysicalHUDMissileState), GameMembers.CalcWeaponRange)]
    internal static class RangeScale
    {
        private static void Postfix(PhysicalHUDMissileState __instance, Aircraft aircraft, WeaponStation ___weaponStation, ref float ___maxRange, ref float ___noEscapeRange)
        {
            WeaponRules rules = Weapons.Get(___weaponStation);
            if (rules == null || !GameManager.IsLocalAircraft(aircraft)) return;
            List<Unit> targets = aircraft.weaponManager.GetTargetList();
            if (targets.Count == 0 || targets[0] == null) return;
            ___maxRange = Mathf.Min(___maxRange, rules.LockRange(SimAircraft.Get(aircraft), ___weaponStation, targets[0]));
            ___noEscapeRange = Mathf.Min(___noEscapeRange, ___maxRange);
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
            if (root == null || Hud.TextTemplate == null) return false;
            text = Object.Instantiate(Hud.TextTemplate.gameObject, root.HUDCenter, false).GetComponent<TextMeshPro>();
            text.name = ObjectName;
            text.richText = true;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.alignment = TextAlignmentOptions.TopLeft;
            text.rectTransform.pivot = new Vector2(0f, 1f);
            return true;
        }
    }
}
