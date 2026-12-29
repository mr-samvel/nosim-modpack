using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using NOSim.Tools;

namespace NOSim.FiringRange
{
    /// <summary>Writes one line for each trial to a CSV file. A new run continues the file.</summary>
    internal sealed class Results
    {
        private const string Separator = ",", ListSeparator = "|";
        private const string Header = "game,case,part,weapon,plane,weapons,target,defense,site,launched,launch_distance_m,arrived,shot_down,missed,target_gone,"
            + "flight_time_s,target_destroyed,destroyed_after_s,target_units,target_units_destroyed,defense_units,defense_units_destroyed,aircraft_lost,time_over,outcomes,closest_m";
        private const string MunitionHeader = "weapon,mass_kg,cost,blast,penetration,longest_range_m,most_on_one_aircraft,aircraft";
        private const int CaseColumn = 1, SiteColumn = 8;

        private readonly string file, game;
        private readonly HashSet<string> done = new HashSet<string>();

        internal Results(string file, string game, string[] extraColumns)
        {
            this.file = file;
            this.game = game;
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            if (!File.Exists(file)) File.WriteAllLines(file, new[] { string.Join(Separator, new[] { Header }.Concat(extraColumns)) });
            foreach (string[] cells in File.ReadLines(file).Skip(1).Select(line => line.Split(Separator[0])))
                if (cells.Length > SiteColumn) done.Add(KeyOf(cells[CaseColumn], cells[SiteColumn]));
        }

        private static string KeyOf(string test, string site) => test + ListSeparator + site;

        internal bool Has(Case test, Site site) => done.Contains(KeyOf(test.Key, site.Number.ToString()));

        internal void Write(Trial trial)
        {
            Case test = trial.Case;
            List<Trial.Weapon> weapons = trial.Weapons;
            List<Trial.Weapon> arrived = weapons.Where(w => w.Arrived).ToList();
            List<string> outcomes = weapons.Select(w => OutcomeOf(trial, w)).ToList();
            object[] cells =
            {
                game, test.Key, test.Part, test.Munition.Weapon, test.Munition.Plane, test.Weapons, test.TargetName, test.DefenseName, trial.Site.Number,
                weapons.Count, trial.LaunchDistance, arrived.Count, weapons.Count(w => w.Destroyed || trial.LostWithNeighbor(w)),
                outcomes.Count(o => o == Missed), outcomes.Count(o => o == TargetGone),
                arrived.Count > 0 ? arrived.Average(w => w.Ended - w.Launched) : -1f,
                trial.TargetDestroyedAt >= 0f, trial.TargetDestroyedAt >= 0f ? trial.TargetDestroyedAt - trial.FirstLaunch : -1f,
                trial.TargetUnits.Count, CountDestroyed(trial.TargetUnits), trial.DefenseUnits.Count, CountDestroyed(trial.DefenseUnits),
                trial.AircraftLost, trial.TimeOver,
                string.Join(ListSeparator, outcomes), string.Join(ListSeparator, weapons.Select(w => Text(w.Closest)))
            };
            
            Append(string.Join(Separator, cells.Concat(trial.ExtraValues).Select(Text)));
            done.Add(KeyOf(test.Key, trial.Site.Number.ToString()));
        }

        /// <summary>Two games can write to the same file.</summary>
        private void Append(string line) => WhenFree(() => File.AppendAllLines(file, new[] { line }));

        private static void WhenFree(Action write)
        {
            const int attempts = 50, pause = 20;
            for (int i = 0; ; i++)
            {
                try
                {
                    write();
                    return;
                }
                catch (IOException) when (i < attempts)
                {
                    Thread.Sleep(pause);
                }
            }
        }

        private const string Hit = "arrived", ShotDownBy = "shot down by ", Broken = "broken", Missed = "missed", TargetGone = "target gone", Flying = "flying", WithNeighbor = "lost with neighbor";

        private static string OutcomeOf(Trial trial, Trial.Weapon weapon)
        {
            if (weapon.Destroyed) return weapon.DestroyedBy != null ? ShotDownBy + weapon.DestroyedBy : Broken;
            if (weapon.Arrived) return Hit;
            if (!weapon.Done) return Flying;
            if (trial.LostWithNeighbor(weapon)) return WithNeighbor;
            return weapon.TargetWasGone ? TargetGone : Missed;
        }

        private static int CountDestroyed(List<Unit> units) => units.Count(u => u == null || u.disabled);

        private static string Text(object value)
        {
            switch (value)
            {
                case bool flag: return flag ? "1" : "0";
                case float number: return number.ToString("0.0##", CultureInfo.InvariantCulture);
                default: return value.ToString();
            }
        }

        /// <summary>The data of the munitions, from the game.</summary>
        internal static void WriteMunitions(string file)
        {
            List<string> lines = new List<string> { MunitionHeader };
            foreach (Munition munition in Munition.AirToGround.Concat(Munition.AirToAir).Concat(Munition.LongRange))
            {
                WeaponInfo info = null;
                AircraftDefinition carrier = Encyclopedia.i.aircraft.OrderByDescending(plane => Armory.MostOf(plane, munition.Weapon)).First();
                foreach (HardpointSet pylon in Armory.PylonsOf(carrier)) info = info ?? Armory.ChooseMount(pylon, munition.Weapon)?.info;
                if (info == null) continue;                Missile missile = info.weaponPrefab.GetComponent<Missile>();
                object[] cells = { munition.Weapon, info.massPerRound, info.costPerRound, missile.GetYield(), missile.GetPierce(), info.targetRequirements.maxRange, Armory.MostOf(carrier, munition.Weapon), carrier.code };
                lines.Add(string.Join(Separator, cells.Select(Text)));
            }
            WhenFree(() => File.WriteAllLines(file, lines));
        }
    }
}
