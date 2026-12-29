using System.Collections.Generic;
using System.Linq;
using NOSim.Tools;

namespace NOSim.FiringRange
{
    internal enum Release
    {
        /// <summary>The aircraft flies straight and launches at a set distance.</summary>
        Level,
        /// <summary>The same, but the aircraft dives at the target.</summary>
        Dive,
        /// <summary>The aircraft flies straight and releases when the bomb falls on the target.</summary>
        Drop
    }

    /// <summary>One munition, the aircraft that carries it, and how the pilot uses it.</summary>
    internal sealed class Munition
    {
        internal string Weapon, Plane;
        internal float Distance; // Meters. Not used for Release.Drop.
        internal Release Release;
        internal bool Helicopter, OnlyRadars;

        internal static readonly Munition[] All =
        {
            new Munition { Weapon = Arms.Agr18, Plane = Planes.Compass, Distance = 4800f, Release = Release.Dive },
            new Munition { Weapon = Arms.Agr24, Plane = Planes.Brawler, Distance = 6400f, Release = Release.Dive },
            new Munition { Weapon = Arms.At145, Plane = Planes.Ibis, Distance = 3200f, Helicopter = true },
            new Munition { Weapon = Arms.Atp1, Plane = Planes.Chicane, Distance = 6400f, Helicopter = true },
            new Munition { Weapon = Arms.Agm48, Plane = Planes.Brawler, Distance = 8000f },
            new Munition { Weapon = Arms.Agm68, Plane = Planes.Brawler, Distance = 12000f },
            new Munition { Weapon = Arms.Pab80Lr, Plane = Planes.Brawler, Distance = 8000f },
            new Munition { Weapon = Arms.Pab250Lr, Plane = Planes.Brawler, Distance = 8000f },
            new Munition { Weapon = Arms.Gbm500Lr, Plane = Planes.Ifrit, Distance = 8000f },
            new Munition { Weapon = Arms.Pab125, Plane = Planes.Brawler, Release = Release.Drop },
            new Munition { Weapon = Arms.Pab250, Plane = Planes.Brawler, Release = Release.Drop },
            new Munition { Weapon = Arms.Gpo500, Plane = Planes.Brawler, Release = Release.Drop },
            new Munition { Weapon = Arms.Gpo2P, Plane = Planes.Brawler, Release = Release.Drop },
            new Munition { Weapon = Arms.Cbo400, Plane = Planes.Brawler, Release = Release.Drop },
            new Munition { Weapon = Arms.Arad116, Plane = Planes.Ifrit, Distance = 12000f, OnlyRadars = true }
        };
    }

    /// <summary>Some units that stand together. The first one is the target when the weapon attacks this group.</summary>
    internal sealed class Formation
    {
        internal string Name;
        internal string[] Units;
        internal int RadarIndex = -1; // The unit with the radar, or -1

        internal static readonly Formation None = new Formation { Name = "none", Units = new string[0] };

        internal static readonly Formation Tank = new Formation { Name = "tank", Units = new[] { Ground.Tank } };

        internal static readonly Formation[] Targets =
        {
            Tank,
            new Formation { Name = "armored vehicle", Units = new[] { Ground.FightingVehicle } },
            new Formation { Name = "truck", Units = new[] { Ground.Truck } },
            new Formation { Name = "five trucks", Units = Enumerable.Repeat(Ground.Truck, 5).ToArray() },
            new Formation { Name = "infrared SAM", Units = new[] { Ground.AntiAirMissile } },
            new Formation { Name = "large building", Units = new[] { Ground.Factory } }
        };

        internal static readonly Formation[] Defenses =
        {
            new Formation { Name = "CRAM", Units = new[] { Ground.Cram } },
            new Formation { Name = "laser", Units = new[] { Ground.Laser } },
            new Formation { Name = "gun", Units = new[] { Ground.AntiAirGun } },
            new Formation { Name = "infrared SAM", Units = new[] { Ground.AntiAirMissile } },
            new Formation { Name = "radar SAM", Units = new[] { Ground.RadarMissile }, RadarIndex = 0 },
            new Formation { Name = "long-range SAM", Units = new[] { Ground.LongRangeLauncher, Ground.Radar, Ground.FireControl }, RadarIndex = 1 },
            new Formation { Name = "CRAM + infrared SAM", Units = new[] { Ground.Cram, Ground.AntiAirMissile } },
            new Formation { Name = "CRAM + laser", Units = new[] { Ground.Cram, Ground.Laser } },
            new Formation { Name = "CRAM + radar SAM", Units = new[] { Ground.RadarMissile, Ground.Cram }, RadarIndex = 0 },
            new Formation { Name = "full site", Units = new[] { Ground.RadarMissile, Ground.AntiAirMissile, Ground.Cram }, RadarIndex = 0 }
        };
    }

    /// <summary>One line of the test plan. It runs one time at each place.</summary>
    internal sealed class Case
    {
        internal string Part;
        internal Munition Munition;
        internal int Weapons;
        internal Formation Target, Defense = Formation.None;
        internal bool TargetCanShoot;
        internal int AimAt; // Index of the unit in the target formation

        internal string Key => $"{Part}/{Munition.Weapon}/{Weapons}/{Target.Name}/{Defense.Name}";
    }

    internal static class TestPlan
    {
        internal const string Effect = "effect", Penetration = "penetration", Sead = "sead";
        private const int Single = 1, Salvo = 4;

        internal static IEnumerable<Case> Of(string part)
        {
            foreach (Munition munition in Munition.All)
            {
                if (munition.OnlyRadars && part != Sead) continue;
                switch (part)
                {
                    case Effect:
                        foreach (Formation target in Formation.Targets)
                            yield return new Case { Part = part, Munition = munition, Weapons = Single, Target = target };
                        break;
                    case Penetration:
                        foreach (Formation defense in Formation.Defenses)
                            foreach (int weapons in new[] { Single, Salvo })
                                yield return new Case { Part = part, Munition = munition, Weapons = weapons, Target = Formation.Tank, Defense = defense, TargetCanShoot = true };
                        break;
                    case Sead:
                        foreach (Formation site in Formation.Defenses)
                        {
                            if (munition.OnlyRadars && site.RadarIndex < 0) continue;
                            yield return new Case { Part = part, Munition = munition, Weapons = Salvo, Target = site, TargetCanShoot = true, AimAt = munition.OnlyRadars ? site.RadarIndex : 0 };
                        }
                        break;
                }
            }
        }
    }
}
