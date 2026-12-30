using System;
using System.Collections.Generic;
using System.Linq;
using NuclearOption.SavedMission;

namespace NOSim.Tools
{
    /// <summary>Finds units and aircraft in the game data and loads weapons on aircraft.</summary>
    internal static class Armory
    {
        internal static AircraftDefinition FindPlane(string code) =>
            Encyclopedia.i.aircraft.FirstOrDefault(a => a.code == code) ?? throw new ArgumentException($"The game has no aircraft '{code}'.");

        internal static UnitDefinition FindSurfaceUnit(string name) =>
            Encyclopedia.i.vehicles.Cast<UnitDefinition>().Concat(Encyclopedia.i.buildings).Concat(Encyclopedia.i.ships).FirstOrDefault(d => d.unitName == name)
            ?? throw new ArgumentException($"The game has no unit '{name}'.");

        internal static HardpointSet[] PylonsOf(AircraftDefinition plane) => plane.unitPrefab.GetComponent<Aircraft>().weaponManager.hardpointSets;

        /// <summary>Each pylon gets the first weapon of the list that fits, with the largest quantity.</summary>
        internal static Loadout Load(AircraftDefinition plane, params string[] weapons)
        {
            HardpointSet[] pylons = PylonsOf(plane);
            // Some pylons block others, so the sequence can change the result.
            int[] sequence = Enumerable.Range(0, pylons.Length).ToArray();
            WeaponMount[] first = Fill(pylons, sequence, weapons), last = Fill(pylons, sequence.Reverse(), weapons);
            WeaponMount[] best = Count(pylons, last) > Count(pylons, first) ? last : first;
            Loadout loadout = new Loadout();
            foreach (WeaponMount mount in best) loadout.mounts.Add(new Loadout.Mount(mount));
            return loadout;
        }

        /// <summary>Each pylon gets the weapon of the list that fits and that the aircraft has the least of. Thus it carries all of them, if possible.</summary>
        internal static Loadout LoadMixed(AircraftDefinition plane, params string[] weapons)
        {
            HardpointSet[] pylons = PylonsOf(plane);
            WeaponMount[] mounts = new WeaponMount[pylons.Length];
            Dictionary<string, int> used = weapons.Distinct().ToDictionary(weapon => weapon, weapon => 0);
            for (int i = 0; i < pylons.Length; i++)
            {
                if (IsBlocked(pylons, mounts, i)) continue;
                mounts[i] = ChooseMount(pylons[i], used.Keys.OrderBy(weapon => used[weapon]).ToArray());
                if (mounts[i] != null) used[NameOf(mounts[i].info)] += pylons[i].hardpoints.Count;
            }
            Loadout loadout = new Loadout();
            foreach (WeaponMount mount in mounts) loadout.mounts.Add(new Loadout.Mount(mount));
            return loadout;
        }

        private static bool IsBlocked(HardpointSet[] pylons, WeaponMount[] mounts, int i) => Enumerable.Range(0, pylons.Length).Any(other => mounts[other] != null
            && (pylons[i].precludingHardpointSets.Contains((byte)other) || pylons[other].precludingHardpointSets.Contains((byte)i)));

        /// <summary>How many weapons of one type the aircraft can carry.</summary>
        internal static int MostOf(AircraftDefinition plane, string weapon)
        {
            HardpointSet[] pylons = PylonsOf(plane);
            int[] sequence = Enumerable.Range(0, pylons.Length).ToArray();
            return Math.Max(Count(pylons, Fill(pylons, sequence, weapon)), Count(pylons, Fill(pylons, sequence.Reverse(), weapon)));
        }

        private static WeaponMount[] Fill(HardpointSet[] pylons, IEnumerable<int> sequence, params string[] weapons)
        {
            WeaponMount[] mounts = new WeaponMount[pylons.Length];
            foreach (int i in sequence)
                if (!IsBlocked(pylons, mounts, i)) mounts[i] = ChooseMount(pylons[i], weapons);
            return mounts;
        }

        private static int Count(HardpointSet[] pylons, WeaponMount[] mounts) =>
            Enumerable.Range(0, pylons.Length).Sum(i => mounts[i] == null ? 0 : mounts[i].ammo * pylons[i].hardpoints.Count);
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