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
        Drop,
        /// <summary>The aircraft dives at a group, and the pilot holds the trigger. With the mod, the impact sight is on the middle of the group.</summary>
        Ripple
    }

    /// <summary>One munition, the aircraft that carries it, and how the pilot uses it.</summary>
    internal sealed class Munition
    {
        internal string Weapon, Plane;
        /// <summary>For air-to-air missiles: 70% of the no-escape range, as a part of the distance.</summary>
        internal int ClosePercent;
        internal bool IsRadar => Weapon == Arms.Aam29 || Weapon == Arms.Aam36;
        internal float Distance; // Meters from the launch to the target. Not used for Release.Drop.
        internal Release Release;
        internal bool Helicopter, OnlyRadars, Standoff;

        internal static readonly Munition[] AirToGround =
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
            new Munition { Weapon = Arms.Demolition, Plane = Planes.Darkreach, Release = Release.Drop },
            new Munition { Weapon = Arms.Arad116, Plane = Planes.Ifrit, Distance = 12000f, OnlyRadars = true }
        };

        private static readonly string[] bombNames = { Arms.Pab80Lr, Arms.Pab250Lr, Arms.Gbm500Lr, Arms.Pab125, Arms.Pab250, Arms.Gpo500, Arms.Gpo2P, Arms.Demolition };
        internal static readonly Munition[] Bombs = AirToGround.Where(munition => bombNames.Contains(munition.Weapon)).ToArray();

        internal static readonly Munition[] LongRange = new[] { Arms.Agm99, Arms.AShM300, Arms.AlmC450, Arms.TuskoB, Arms.Piledriver }
            .Select(weapon => new Munition { Weapon = weapon, Plane = Planes.Darkreach, Distance = 30000f, Standoff = true }).ToArray();

        /// <summary>The distance is the start of the range arc in the Rockets module.</summary>
        internal static readonly Munition[] AreaWeapons =
        {
            new Munition { Weapon = Arms.Agr18, Plane = Planes.Compass, Distance = 2500f, Release = Release.Ripple },
            new Munition { Weapon = Arms.Agr24, Plane = Planes.Brawler, Distance = 2500f, Release = Release.Ripple }
        };

        /// <summary>The distance is the maximum range that the AI uses.</summary>
        internal static readonly Munition[] AirToAir =
        {
            new Munition { Weapon = Arms.IrmS1, Plane = Planes.Chicane, Distance = 5000f, Helicopter = true, ClosePercent = 30 },
            new Munition { Weapon = Arms.IrmS2, Plane = Planes.Ifrit, Distance = 10000f, ClosePercent = 35 },
            new Munition { Weapon = Arms.MmrS3, Plane = Planes.Ifrit, Distance = 15000f, ClosePercent = 47 },
            new Munition { Weapon = Arms.Aam29, Plane = Planes.Ifrit, Distance = 35000f, ClosePercent = 33 },
            new Munition { Weapon = Arms.Aam36, Plane = Planes.Ifrit, Distance = 100000f, ClosePercent = 38 }
        };
    }

    /// <summary>Some units that stand together. The first one is the target when the weapon attacks this group.</summary>
    internal sealed class Formation
    {
        internal string Name;
        internal string[] Units;
        internal int RadarIndex = -1; // The unit with the radar, or -1
        internal bool AtSea;
        internal int Rows = 1;
        internal float Spacing = Site.Spacing; // Meters between two units, also between two rows

        internal static readonly Formation None = new Formation { Name = "none", Units = new string[0] };

        internal static readonly Formation Tank = new Formation { Name = "tank", Units = new[] { Ground.Tank } };

        internal static readonly Formation Factory = new Formation { Name = "large building", Units = new[] { Ground.Factory } };
        private static readonly Formation bunker = new Formation { Name = "munitions bunker", Units = new[] { Ground.Bunker } };
        internal static readonly Formation[] Structures = { Factory, bunker };

        internal static readonly Formation[] Ships =
        {
            new Formation { Name = "corvette", Units = new[] { Sea.Corvette }, AtSea = true },
            new Formation { Name = "frigate", Units = new[] { Sea.Frigate }, AtSea = true },
            new Formation { Name = "destroyer", Units = new[] { Sea.Destroyer }, AtSea = true },
            new Formation { Name = "carrier", Units = new[] { Sea.Carrier }, AtSea = true },
            new Formation { Name = "destroyer and frigate", Units = new[] { Sea.Destroyer, Sea.Frigate }, AtSea = true }
        };

        /// <summary>Parked vehicles, for the area weapons.</summary>
        internal static readonly Formation Trucks = new Formation { Name = "nine trucks", Units = Enumerable.Repeat(Ground.Truck, 9).ToArray(), Rows = 3, Spacing = 30f };
        private static readonly Formation fightingVehicles = new Formation { Name = "nine armored vehicles", Units = Enumerable.Repeat(Ground.FightingVehicle, 9).ToArray(), Rows = 3, Spacing = 30f };
        internal static readonly Formation[] Groups = { Trucks, fightingVehicles };

        internal static readonly Formation[] Targets =
        {
            Tank,
            new Formation { Name = "armored vehicle", Units = new[] { Ground.FightingVehicle } },
            new Formation { Name = "truck", Units = new[] { Ground.Truck } },
            new Formation { Name = "five trucks", Units = Enumerable.Repeat(Ground.Truck, 5).ToArray() },
            new Formation { Name = "infrared SAM", Units = new[] { Ground.AntiAirMissile } },
            Factory
        };

        /// <summary>For the preferred target of each bomb. Use one game for each target, because destroyed buildings change the site.</summary>
        internal static readonly Formation[] BombTargets = new[] { Ground.Truck, Ground.FightingVehicle, Ground.Tank, Ground.Pillbox, Ground.InfantryBunker, Ground.Hangar, Ground.Factory, Ground.Shelter, Ground.Bunker }
            .Select(unit => new Formation { Name = unit, Units = new[] { unit } }).ToArray();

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

    /// <summary>One line of the test plan. It runs one time at each site.</summary>
    internal abstract class Case
    {
        internal string Part;
        internal Munition Munition;
        internal int Weapons;

        internal abstract string TargetName { get; }
        internal abstract string DefenseName { get; }
        internal virtual string Key => $"{Part}/{Munition.Weapon}/{Weapons}/{TargetName}/{DefenseName}";

        /// <summary>The names of the columns that only this type of case has.</summary>
        internal virtual string[] ExtraColumns => new string[0];

        internal abstract Trial Start(Site site, FactionHQ attackers, FactionHQ defenders);
    }

    internal sealed class GroundCase : Case
    {
        internal Formation Target, Defense = Formation.None;
        internal bool TargetCanShoot;
        internal int AimAt; // Index of the unit in the target formation

        internal override string[] ExtraColumns => Munition.Standoff ? new[] { "damage_percent" } : base.ExtraColumns;
        internal override string TargetName => Target.Name;
        internal override string DefenseName => Defense.Name;
        internal override Trial Start(Site site, FactionHQ attackers, FactionHQ defenders) => new GroundTrial(this, site, attackers, defenders);
    }

    internal enum Aspect { HeadOn, FromBehind, Beam }

    internal enum AirDefense { None, Countermeasures, Turn, AiPilot, LowPower, FlaresLowPower, TurnCountermeasures, TurnFlaresLowPower }

    internal sealed class AirCase : Case
    {
        internal string TargetPlane;
        internal bool TargetIsHelicopter;
        internal Aspect Aspect;
        internal AirDefense Defense;
        internal int RangePercent;

        internal override string[] ExtraColumns => new[] { "aspect", "range_percent", "flares_used", "strongest_jamming" };
        internal override string TargetName => TargetPlane.Replace('/', '-'); // The key uses "/" between its parts.
        internal override string DefenseName => Defense.ToString();
        internal override string Key => $"{base.Key}/{Aspect}/{RangePercent}";
        internal override Trial Start(Site site, FactionHQ attackers, FactionHQ defenders) => new AirTrial(this, site, attackers, defenders);
    }

    internal static class TestPlan
    {
        internal const string Effect = "effect", Penetration = "penetration", Sead = "sead";
        internal const string AirReach = "air-reach", AirDefenses = "air-defense", AirTypes = "air-types", AirClose = "air-close", AirMatrix = "air-matrix";
        internal const string Ships = "ships", Structures = "structures", Area = "area", Bombs = "bombs";

        private const int Single = 1, Pair = 2, Salvo = 4, LargeSalvo = 8, LargestSalvo = 16;
        private static readonly string[] structureDefenses = { "CRAM", "laser", "radar SAM", "long-range SAM", "full site" };
        private static readonly string[] singleDefenses = { "CRAM", "laser", "gun", "infrared SAM", "radar SAM" };
        private const int SmallRipple = 14, LargeRipple = 28; // AGR-18. The AGR-24 has 4 and 8.
        private const int HalfRange = 50;
        private static readonly Aspect[] aspects = { Aspect.HeadOn, Aspect.FromBehind };

        internal static IEnumerable<Case> Of(string part)
        {
            switch (part)
            {
                case AirReach: return Munition.AirToAir.SelectMany(ReachOf);
                case AirDefenses: return Munition.AirToAir.SelectMany(DefensesAgainst);
                case AirTypes: return Munition.AirToAir.SelectMany(TypesFor);
                case AirMatrix: return Munition.AirToAir.SelectMany(MatrixOf);
                case AirClose: return Munition.AirToAir.SelectMany(CloseAttacksOf);
                case Ships: return Munition.LongRange.SelectMany(ShipsFor);
                case Structures: return Munition.LongRange.SelectMany(StructuresFor);
                case Area: return Munition.AreaWeapons.SelectMany(AreaCasesFor);
                case Bombs: return Munition.Bombs.SelectMany(BombCasesFor);
                default: return Munition.AirToGround.SelectMany(m => GroundCasesOf(part, m));
            }
        }

        private static IEnumerable<Case> GroundCasesOf(string part, Munition munition)
        {
            if (munition.OnlyRadars && part != Sead) yield break;
            switch (part)
            {
                case Effect:
                    foreach (Formation target in Formation.Targets)
                        yield return new GroundCase { Part = part, Munition = munition, Weapons = Single, Target = target };
                    break;
                case Penetration:
                    foreach (Formation defense in Formation.Defenses)
                        foreach (int weapons in new[] { Single, Salvo })
                            yield return new GroundCase { Part = part, Munition = munition, Weapons = weapons, Target = Formation.Tank, Defense = defense, TargetCanShoot = true };
                    break;
                case Sead:
                    foreach (Formation site in Formation.Defenses)
                        if (!munition.OnlyRadars || site.RadarIndex >= 0)
                            yield return new GroundCase { Part = part, Munition = munition, Weapons = Salvo, Target = site, TargetCanShoot = true, AimAt = munition.OnlyRadars ? site.RadarIndex : 0 };
                    break;
            }
        }

        private static IEnumerable<Case> BombCasesFor(Munition munition) =>
            from target in Formation.BombTargets
            from weapons in new[] { Single, Salvo }
            select new GroundCase { Part = Bombs, Munition = munition, Weapons = weapons, Target = target };

        private static IEnumerable<Case> AreaCasesFor(Munition munition)
        {
            bool small = munition.Weapon == Arms.Agr18;
            int ripple = small ? SmallRipple : Salvo;
            foreach (int weapons in new[] { ripple, small ? LargeRipple : LargeSalvo })
                foreach (Formation group in Formation.Groups)
                    yield return new GroundCase { Part = Area, Munition = munition, Weapons = weapons, Target = group, AimAt = group.Units.Length / 2 };
            foreach (Formation defense in Formation.Defenses.Where(d => singleDefenses.Contains(d.Name)))
            {
                yield return new GroundCase { Part = Area, Munition = munition, Weapons = ripple, Target = Formation.Trucks, Defense = defense, TargetCanShoot = true, AimAt = Formation.Trucks.Units.Length / 2 };
                yield return new GroundCase { Part = Area, Munition = munition, Weapons = ripple, Target = defense, TargetCanShoot = true };
            }
        }

        private static IEnumerable<Case> ShipsFor(Munition munition) =>
            from ships in Formation.Ships
            from weapons in new[] { Single, Salvo, LargeSalvo, LargestSalvo }
            where weapons <= Armory.MostOf(Armory.FindPlane(munition.Plane), munition.Weapon)
            select new GroundCase { Part = Ships, Munition = munition, Weapons = weapons, Target = ships, TargetCanShoot = true };

        private static IEnumerable<Case> StructuresFor(Munition munition)
        {
            foreach (int weapons in new[] { Single, Salvo })
            {
                foreach (Formation target in Formation.Structures)
                    yield return new GroundCase { Part = Structures, Munition = munition, Weapons = weapons, Target = target };
                foreach (Formation defense in Formation.Defenses.Where(d => structureDefenses.Contains(d.Name)))
                    yield return new GroundCase { Part = Structures, Munition = munition, Weapons = weapons, Target = Formation.Factory, Defense = defense, TargetCanShoot = true };
            }
        }

        private static IEnumerable<Case> ReachOf(Munition munition) =>
            from aspect in aspects
            from percent in new[] { 30, 60, 90 }
            select new AirCase { Part = AirReach, Munition = munition, Weapons = Single, TargetPlane = Planes.Revoker, Aspect = aspect, RangePercent = percent };

        private static IEnumerable<Case> DefensesAgainst(Munition munition) =>
            from aspect in aspects
            from defense in new[] { AirDefense.Countermeasures, AirDefense.Turn, AirDefense.AiPilot }
            from weapons in new[] { Single, Pair }
            select new AirCase { Part = AirDefenses, Munition = munition, Weapons = weapons, TargetPlane = Planes.Revoker, Aspect = aspect, Defense = defense, RangePercent = HalfRange };

        /// <summary>A launch well inside the no-escape range, at a pilot who defends. The goals of air-to-air.md use these conditions.</summary>
        private static IEnumerable<Case> CloseAttacksOf(Munition munition) =>
            from aspect in aspects
            select new AirCase { Part = AirClose, Munition = munition, Weapons = Single, TargetPlane = Planes.Revoker, Aspect = aspect, Defense = AirDefense.AiPilot, RangePercent = munition.ClosePercent };

        private static readonly Aspect[] allAspects = { Aspect.HeadOn, Aspect.Beam, Aspect.FromBehind };
        private static readonly AirDefense[] radarDefenses = { AirDefense.None, AirDefense.Countermeasures, AirDefense.Turn, AirDefense.TurnCountermeasures };
        private static readonly AirDefense[] heatDefenses = radarDefenses.Concat(new[] { AirDefense.LowPower, AirDefense.FlaresLowPower, AirDefense.TurnFlaresLowPower }).ToArray();

        /// <summary>Each defense alone and together, for each course of the target.</summary>
        private static IEnumerable<Case> MatrixOf(Munition munition) =>
            from defense in munition.IsRadar ? radarDefenses : heatDefenses
            from aspect in allAspects
            select new AirCase { Part = AirMatrix, Munition = munition, Weapons = Single, TargetPlane = Planes.Revoker, Aspect = aspect, Defense = defense, RangePercent = munition.ClosePercent };

        private static IEnumerable<Case> TypesFor(Munition munition) =>
            from plane in new[] { Planes.Compass, Planes.Brawler, Planes.Darkreach, Planes.Medusa, Planes.Chicane }
            select new AirCase { Part = AirTypes, Munition = munition, Weapons = Single, TargetPlane = plane, TargetIsHelicopter = plane == Planes.Chicane, Defense = AirDefense.AiPilot, RangePercent = HalfRange };
    }
}