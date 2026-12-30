using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace NOSim.Core
{
    /// <summary>
    /// The strength of the defenses against all weapon modules (core.md, "Balance").
    /// It changes the data of the game one time, immediately after the game loaded it.
    /// </summary>
    internal static class Balance
    {
        private const string Section = "Balance", NeedsRestart = " A change needs a restart of the game.";
        private const string Cram = "HLT-CRAM"; // The name in the game data
        private const float ShellPierce = 150f; // Damage of one 20 mm shell at a usual distance, after the armor of a bomb
        private const float Hitpoints = 100f;   // Of all missiles and bombs

        private static readonly AccessTools.FieldRef<Gun, bool> proximityTimer = AccessTools.FieldRefAccess<Gun, bool>(nameof(proximityTimer));
        private static readonly AccessTools.FieldRef<Gun, float> bulletSpread = AccessTools.FieldRefAccess<Gun, float>(nameof(bulletSpread));
        private static readonly AccessTools.FieldRef<Missile, ArmorProperties> armorProperties = AccessTools.FieldRefAccess<Missile, ArmorProperties>(nameof(armorProperties));

        private static ConfigEntry<bool> cramFuses;
        private static ConfigEntry<float> cramRange, cramSpread, bombHits;

        internal static void Bind(ConfigFile config)
        {
            cramFuses = config.Bind(Section, "CRAM: shells explode near the weapon", false, "True: as in the original game. False: only a hit has an effect." + NeedsRestart);
            cramRange = config.Bind(Section, "CRAM: range", 2f, "Kilometers. The original value is 3." + NeedsRestart);
            cramSpread = config.Bind(Section, "CRAM: spread", 16f, "The original value is 3." + NeedsRestart);
            bombHits = config.Bind(Section, "Bombs: hits of small shells", 5f, "A bomb withstands approximately this quantity of 20 mm shells. The original value is 1." + NeedsRestart);
        }

        internal static void BindPush(ConfigFile config) =>
            CorePlugin.BlastPush = config.Bind(Section, "Bombs: push of an explosion", 200f, "The strength of the push on a falling bomb. 0 is off. The original push is approximately 20 times stronger.");

        internal static void Apply(Encyclopedia data)
        {
            foreach (VehicleDefinition vehicle in data.vehicles)
                if (vehicle.unitName == Cram) ChangeCram(vehicle.unitPrefab);

            HashSet<GameObject> bombs = new HashSet<GameObject>();
            foreach (WeaponMount mount in data.weaponMounts)
                if (mount != null && mount.info != null && (mount.info.bomb || mount.info.glideBomb) && mount.info.weaponPrefab != null) bombs.Add(mount.info.weaponPrefab);
            foreach (GameObject prefab in bombs)
                if (prefab.TryGetComponent(out Missile bomb)) armorProperties(bomb).pierceTolerance = ShellPierce * bombHits.Value / Hitpoints;
        }

        private static void ChangeCram(GameObject prefab)
        {
            Gun[] guns = prefab.GetComponentsInChildren<Gun>(true);
            // Ships have the same gun. They must not change, so the CRAM gets its own data.
            foreach (IGrouping<WeaponInfo, Gun> same in guns.GroupBy(gun => gun.info).ToArray())
            {
                WeaponInfo own = Object.Instantiate(same.Key);
                own.name = same.Key.name;
                own.targetRequirements.maxRange = cramRange.Value * Units.MetersPerKilometer;
                foreach (WeaponStation station in prefab.GetComponent<Unit>().weaponStations)
                    if (station.WeaponInfo == same.Key) station.WeaponInfo = own;
                foreach (Gun gun in same) gun.info = own;
            }
            foreach (Gun gun in guns)
            {
                proximityTimer(gun) = cramFuses.Value;
                bulletSpread(gun) = cramSpread.Value;
            }
        }
    }

    [HarmonyPatch(typeof(Encyclopedia), GameMembers.AfterLoad, new System.Type[0])]
    internal static class ChangeGameData
    {
        private static void Postfix(Encyclopedia __instance) => Balance.Apply(__instance);
    }
}
