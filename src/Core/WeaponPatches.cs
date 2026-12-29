using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace NOSim.Core
{
    [HarmonyPatch(typeof(WeaponManager), nameof(WeaponManager.Fire))]
    internal static class LaunchWithLock
    {
        private static bool Prefix(WeaponManager __instance, Aircraft ___aircraft)
        {
            if (Weapons.Get(__instance.currentWeaponStation) == null) return true;
            return !SimAircraft.Get(___aircraft).Fire();
        }
    }

    /// <summary>CORE-8 and CORE-9: a weapon that accepts one target keeps only the last selected target.</summary>
    [HarmonyPatch(typeof(WeaponManager), nameof(WeaponManager.TargetListChanged))]
    internal static class KeepOneTarget
    {
        private static bool Prefix(WeaponManager __instance, Aircraft ___aircraft, List<Unit> ___targetList)
        {
            WeaponRules rules = Weapons.Get(__instance.currentWeaponStation);
            if (rules == null) return true;
            if (!GameManager.IsLocalAircraft(___aircraft)) return SimAircraft.Get(___aircraft).TargetChanged();
            if (rules.SingleTarget)
            {
                for (int i = ___targetList.Count - 1; i > 0; i--)
                {
                    Unit extra = ___targetList[i];
                    ___targetList.RemoveAt(i);
                    ClearSelectionMark(extra);
                }
            }
            return true;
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

    [HarmonyPatch(typeof(WeaponManager), nameof(WeaponManager.SetActiveStation))]
    internal static class KeepOneTargetOnWeaponChange
    {
        private static void Postfix(WeaponManager __instance, Aircraft ___aircraft)
        {
            WeaponRules rules = Weapons.Get(__instance.currentWeaponStation);
            if (rules != null && rules.SingleTarget && __instance.GetTargetList().Count > 1 && GameManager.IsLocalAircraft(___aircraft))
                __instance.TargetListChanged();
        }
    }

    /// <summary>CORE-10: on the 3D HUD, the pilot can select only units with a full symbol.</summary>
    [HarmonyPatch(typeof(CombatHUD), GameMembers.TargetSelect)]
    internal static class SelectFromHud
    {
        internal static bool Active, LongPress;

        private static bool Prefix(CombatHUD __instance, bool paint)
        {
            // A long press selects many targets. For one target, the release of the button does the selection.
            WeaponRules rules = Weapons.Get(__instance.GetWeaponStation());
            if (paint && rules != null && rules.SingleTarget) return false;
            Active = !__instance.drawUnitMarkers;
            LongPress = paint;
            if (Active && paint) SymbolGroups.AddHiddenMarkers(); // CORE-26
            return true;
        }

        private static void Finalizer()
        {
            Active = false;
            SymbolGroups.RemoveHiddenMarkers();
        }
    }

    [HarmonyPatch(typeof(TargetListSelector), nameof(TargetListSelector.CheckExclusions))]
    internal static class SelectOnlyFullSymbols
    {
        private static void Postfix(Unit u, ref bool __result)
        {
            if (SelectFromHud.Active && !__result && !Symbols.CanSelect(u, SelectFromHud.LongPress)) __result = true;
        }
    }

    /// <summary>CORE-11: one laser for each aircraft.</summary>
    [HarmonyPatch(typeof(LaserDesignator), GameMembers.Awake)]
    internal static class OneLaser
    {
        private static void Postfix(Aircraft ___aircraft, ref List<Unit> ___targetList, ref int ___maxTargets)
        {
            ___targetList = SimAircraft.Get(___aircraft).LaserList;
            ___maxTargets = 1;
        }
    }

    /// <summary>CORE-16 to CORE-19: AI pilots need a lock and attack one target at a time.</summary>
    [HarmonyPatch(typeof(CombatAI), nameof(CombatAI.LookForMissileTargets))]
    internal static class AiOneTarget
    {
        private static bool Prefix(Aircraft aircraft, Unit currentTarget, WeaponStation weaponStation, List<Unit> outTargets, ref int __result)
        {
            if (Weapons.Get(weaponStation) == null) return true;
            __result = 0;
            if (currentTarget == null) return false;

            SimAircraft sim = SimAircraft.Get(aircraft);
            Unit supported = sim.SupportedTarget;
            if (supported != null && supported != currentTarget)
            {
                outTargets.Add(supported);
                return false;
            }
            outTargets.Add(currentTarget); // The laser needs the target before the lock.

            TrackingInfo track = aircraft.NetworkHQ.GetTrackingData(currentTarget.persistentID);
            int sufficient = Mathf.Max(Mathf.FloorToInt(weaponStation.WeaponInfo.CalcAttacksNeeded(currentTarget)), 1);
            if (track == null || track.missileAttacks >= sufficient) return false;

            sim.UpdateLock(currentTarget);
            if (sim.Locked) __result = 1;
            return false;
        }
    }
}
