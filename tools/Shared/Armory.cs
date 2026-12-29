using System;
using System.Linq;
using NuclearOption.SavedMission;

namespace NOSim.Tools
{
    /// <summary>Finds units and aircraft in the game data and loads weapons on aircraft.</summary>
    internal static class Armory
    {
        internal static AircraftDefinition FindPlane(string code) =>
            Encyclopedia.i.aircraft.FirstOrDefault(a => a.code == code) ?? throw new ArgumentException($"The game has no aircraft '{code}'.");

        internal static UnitDefinition FindGroundUnit(string name) =>
            Encyclopedia.i.vehicles.Cast<UnitDefinition>().Concat(Encyclopedia.i.buildings).FirstOrDefault(d => d.unitName == name)
            ?? throw new ArgumentException($"The game has no unit '{name}'.");

        internal static HardpointSet[] PylonsOf(AircraftDefinition plane) => plane.unitPrefab.GetComponent<Aircraft>().weaponManager.hardpointSets;

        /// <summary>Each pylon gets the first weapon of the list that fits, with the largest quantity.</summary>
        internal static Loadout Load(AircraftDefinition plane, params string[] weapons)
        {
            Loadout loadout = new Loadout();
            foreach (HardpointSet set in PylonsOf(plane)) loadout.mounts.Add(new Loadout.Mount(ChooseMount(set, weapons)));
            return loadout;
        }

        internal static WeaponMount ChooseMount(HardpointSet set, params string[] weapons)
        {
            foreach (string weapon in weapons)
            {
                WeaponMount mount = set.weaponOptions.Where(m => m != null && !m.Cargo && m.info != null && NameOf(m.info) == weapon).OrderByDescending(m => m.ammo).FirstOrDefault();
                if (mount != null) return mount;
            }
            return null;
        }

        internal static string NameOf(WeaponInfo weapon) => weapon.weaponName.Trim();

        /// <summary>The game extends the landing gear of a new aircraft. The weapons are then on safe.</summary>
        internal static void RetractGear(Aircraft aircraft)
        {
            if (!aircraft.gearDeployed) return;
            aircraft.SetGear(false);
            aircraft.SetGear(LandingGear.GearState.LockedRetracted);
        }

        internal static void SelectWeapon(Aircraft aircraft, string weapon)
        {
            WeaponManager manager = aircraft.weaponManager;
            for (int i = 0; i < aircraft.weaponStations.Count && (manager.currentWeaponStation == null || NameOf(manager.currentWeaponStation.WeaponInfo) != weapon); i++)
                manager.NextWeaponStation();
        }
    }
}