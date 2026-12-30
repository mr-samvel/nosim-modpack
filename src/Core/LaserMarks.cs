using System.Collections.Generic;
using HarmonyLib;
using NuclearOption.PhysicalHUD;
using NuclearOption.UIStyleSystem;
using UnityEngine;

namespace NOSim.Core
{
    /// <summary>CORE-49: a short beam that ends in a diamond on the corner of each lased unit.</summary>
    internal static class LaserMarks
    {
        // Pixels on a 1080p screen
        private const float BeamWidth = 11f, BeamHeight = 8f, LineWidth = 2f, DiamondSize = 3f;
        private const string OwnName = "NOSim own laser", TeammateName = "NOSim teammate laser";

        private static readonly AccessTools.FieldRef<FactionHQ, Dictionary<Unit, int>> lasedUnits = AccessTools.FieldRefAccess<FactionHQ, Dictionary<Unit, int>>(nameof(lasedUnits));
        private static readonly List<Symbol> marked = new List<Symbol>(), last = new List<Symbol>();

        private static HudLines ownLines, teammateLines;

        /// <summary>After the game made the markers of this frame.</summary>
        internal static void Draw()
        {
            Aircraft player = Symbols.Active ? Symbols.Player : null;
            if (player == null || !Create()) return;
            last.Clear();
            last.AddRange(marked);
            marked.Clear();
            ownLines.Begin();
            teammateLines.Begin();

            Unit own = SimAircraft.Get(player).LasedTarget;
            if (own != null) Mark(ownLines, own);
            WeaponRules rules = Weapons.Get(player.weaponManager.currentWeaponStation);
            if (rules != null && rules.UsesTeammateLaser)
                foreach (Unit unit in lasedUnits(player.NetworkHQ).Keys)
                    if (unit != null && unit != own) Mark(teammateLines, unit);

            ColorTheme theme = ThemeManager.Active.ColorTheme;
            ownLines.End(theme.AllClear);
            teammateLines.End(theme.HudUnitFriendly);
            UpdateGroups();
        }

        private static bool Create()
        {
            if (ownLines != null && teammateLines != null) return true;
            PhysicalHMDCenter center = SceneSingleton<PhysicalHMDCenter>.i;
            if (center == null || ThemeManager.Active == null) return false;
            ownLines = HudLines.Create(OwnName, center.transform);
            teammateLines = HudLines.Create(TeammateName, center.transform);
            return ownLines != null && teammateLines != null;
        }

        private static void Mark(HudLines lines, Unit unit)
        {
            if (!Symbols.TryGet(unit, out Symbol symbol) || symbol.Hidden) return;
            marked.Add(symbol);
            if (symbol.Frame != Time.frameCount) return;
            float half = symbol.Width / 2f;
            Vector2 corner = new Vector2(-half * SymbolImages.WidthOf(symbol.Mark), half * SymbolImages.HeightOf(symbol.Mark));
            Vector3 center = SymbolLayout.CurrentPositionOf(symbol);
            if (!lines.Place(SymbolLayout.Shift(center, corner), out Vector3 end)) return;
            lines.Place(SymbolLayout.Shift(center, corner + new Vector2(-BeamWidth, BeamHeight)), out Vector3 start);
            float pixel = (start - end).magnitude / new Vector2(BeamWidth, BeamHeight).magnitude / HudLines.Unit;
            lines.Line(start, end, LineWidth * pixel);
            lines.Diamond(end, DiamondSize * pixel);
        }

        /// <summary>CORE-25: a lased unit leaves its group.</summary>
        private static void UpdateGroups()
        {
            bool changed = marked.Count != last.Count;
            for (int i = 0; i < marked.Count && !changed; i++) changed = marked[i] != last[i];
            if (!changed) return;
            foreach (Symbol symbol in last) symbol.Lased = false;
            foreach (Symbol symbol in marked) symbol.Lased = true;
            SymbolGroups.Invalidate();
        }
    }

    [HarmonyPatch(typeof(PhysicalHUDMarkerManager), GameMembers.LateUpdate)]
    internal static class DrawLaserMarks
    {
        private static void Postfix() => LaserMarks.Draw();
    }
}
