using System.Collections.Generic;
using UnityEngine;

namespace NOSim.Core
{
    /// <summary>The maximum number of selected targets (CORE-8, CORE-9, CORE-36 and CORE-39). The first target of the list is the newest one.</summary>
    internal static class TargetLimit
    {
        internal static int Of(WeaponStation station, WeaponRules rules) =>
            rules.TargetsAreMarks ? rules.MaxTargets : Mathf.Clamp(station.Ammo, 1, rules.MaxTargets);

        private static int OfKeys(WeaponStation station)
        {
            if (station == null || station.WeaponInfo == null) return 1;
            WeaponRules rules = Weapons.Get(station);
            if (rules != null) return Of(station, rules);
            return station.WeaponInfo.gun || station.WeaponInfo.energy ? 1 : Mathf.Max(station.Ammo, 1);
        }

        /// <summary>Removes the oldest targets, so that one more target is possible. The next selection sends the list to the game.</summary>
        internal static void MakeSpace(WeaponManager manager) => Keep(manager.GetTargetList(), OfKeys(manager.currentWeaponStation) - 1);

        internal static void Keep(List<Unit> targets, int maximum)
        {
            for (int i = targets.Count - 1; i >= maximum; i--)
            {
                Unit oldest = targets[i];
                targets.RemoveAt(i);
                ClearSelectionMark(oldest);
            }
        }

        private static void ClearSelectionMark(Unit unit)
        {
            CombatHUD hud = SceneSingleton<CombatHUD>.i;
            if (unit == null || hud == null) return;
            // DeselectMarker also clears the map icon.
            if (hud.TryGetMarker(unit, out HUDUnitMarker marker) && marker != null) marker.DeselectMarker();
            else if (SceneSingleton<DynamicMap>.i != null) SceneSingleton<DynamicMap>.i.DeselectIcon(unit);
        }
    }
}