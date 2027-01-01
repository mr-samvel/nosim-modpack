using NOSim.Tools;

namespace NOSim.Playground
{
    internal enum Knowledge
    {
        /// <summary>The datalink always shows the unit.</summary>
        Current,
        /// <summary>The datalink shows the unit only at the start. Then its position becomes old.</summary>
        Lost
    }

    internal enum Place { Open, BehindHill }

    internal enum Side { Enemy, Friend, Neutral }

    /// <summary>Some units of one type. "Forward" and "Right" are meters from the center of the target area, as the player sees it.</summary>
    internal sealed class Group
    {
        internal string Unit;
        internal int Count = 1;
        internal float Forward, Right;
        internal float Spacing = 120f;
        internal Place Place = Place.Open;
        internal Knowledge Knowledge = Knowledge.Current;
        internal bool Moves;
        internal bool InRow; // One behind the other, as the player sees them
        internal Side Owner = Side.Enemy;
    }

    internal sealed class Plane
    {
        internal string Type;
        internal string[] Weapons; // The gun, the main weapon, and the others. The first one that fits goes on each pylon.
        internal string MainWeapon => Weapons[1];
        internal float Distance, Height, Speed, Side;
        internal bool Enemy;
        internal bool Mixed; // Some of each weapon, and not as many as possible of the first one
    }

    internal sealed class Scenario
    {
        internal string Title;
        internal string[] Steps;
        internal Plane Player;
        internal Plane[] Others = new Plane[0];
        internal Group[] Groups;

        private static readonly string[] compass48 = { Arms.Cannon25, Arms.Agm48, Arms.MmrS3 };
        private static readonly string[] brawler68 = { Arms.Cannon35, Arms.Agm68, Arms.IrmS2 };
        private static readonly string[] chicane = { Arms.Cannon30, Arms.Atp1, Arms.Agm48 };
        private static readonly string[] compass18 = { Arms.Cannon25, Arms.Agr18, Arms.MmrS3 };
        private static readonly string[] brawler24 = { Arms.Cannon35, Arms.Agr24, Arms.IrmS2 };
        private static readonly string[] brawlerPab = { Arms.Cannon35, Arms.Pab250, Arms.Pab125, Arms.IrmS2 };
        private static readonly string[] ifritGlide = { Arms.Cannon35, Arms.Pab250Lr, Arms.Pab80Lr, Arms.Gbm500Lr };
        private static readonly string[] brawlerGpo = { Arms.Cannon35, Arms.Gpo500, Arms.Gpo2P, Arms.IrmS2 };
        private static readonly string[] bomber = { Arms.Pab250, Arms.Pab250, Arms.Gpo500, Arms.Gpo2P };
        private static readonly string[] ifritNuclear = { Arms.Cannon35, Arms.GpoN, Arms.MmrS3 };
        private static readonly string[] chicane18 = { Arms.Cannon30, Arms.Agr18, Arms.IrmS1 };

        private static readonly string[] chicane24 = { Arms.Cannon30, Arms.Agr24, Arms.IrmS1 };

        private static readonly string[] ifritRadar = { Arms.Cannon35, Arms.Aam29, Arms.Aam36 };
        private static readonly string[] ifritHeat = { Arms.Cannon35, Arms.IrmS2, Arms.MmrS3 };
        private static readonly string[] revokerHeat = { Arms.Cannon35, Arms.IrmS2 };

        internal static readonly Scenario[] All =
        {
            new Scenario
            {
                Title = "Symbols and sensors",
                Steps = new[]
                {
                    "Look at the small markers. They become circles when you come nearer.",
                    "Select a circle. It becomes a square when your sensors see it.",
                    "Find the dashed symbols. Two trucks have an old position.",
                    "Two tanks are behind a hill. Try to get a lock on them.",
                    "The factory has no symbol. Select it on the map.",
                    "Friendly units are at the right, and neutral units are at the left. Compare their markers.",
                    "Air defenses are here. They can shoot at you."
                },
                Player = new Plane { Type = Planes.Compass, Weapons = compass48, Distance = 20000f, Height = 2500f, Speed = 200f },
                Groups = new[]
                {
                    new Group { Unit = Ground.FightingVehicle, Count = 4 },
                    new Group { Unit = Ground.Truck, Count = 2, Right = -1500f, Knowledge = Knowledge.Lost },
                    new Group { Unit = Ground.Tank, Count = 2, Place = Place.BehindHill, Spacing = 60f },
                    new Group { Unit = Ground.AntiAirGun, Right = 900f, Forward = 500f },
                    new Group { Unit = Ground.Radar, Right = 700f, Forward = 900f },
                    new Group { Unit = Ground.Factory, Right = -900f, Forward = 1200f },
                    new Group { Unit = Ground.Tank, Count = 3, Right = 3000f, Forward = -3000f, Owner = Side.Friend },
                    new Group { Unit = Ground.AntiAirMissile, Right = 3500f, Forward = -3000f, Owner = Side.Friend },
                    new Group { Unit = Ground.Radar, Right = 4000f, Forward = -3000f, Owner = Side.Friend },
                    new Group { Unit = Ground.Truck, Count = 3, Right = -3000f, Forward = -2000f, Owner = Side.Neutral },
                    new Group { Unit = Ground.Radar, Right = -3500f, Forward = -2000f, Owner = Side.Neutral }
                }
            },
            new Scenario
            {
                Title = "AGM-68: launch and leave",
                Steps = new[]
                {
                    "Select a tank. The text changes from OUT OF RANGE to LOCK at 15 km.",
                    "Hold the trigger, launch, then turn away. The missile must hit.",
                    "Launch three missiles at one target, with one press for each.",
                    "Try the small emplacements in front. They need a shorter distance.",
                    "Two tanks are behind a hill. There must be no lock."
                },
                Player = new Plane { Type = Planes.Brawler, Weapons = brawler68, Distance = 19000f, Height = 2000f, Speed = 180f },
                Groups = new[]
                {
                    new Group { Unit = Ground.Tank, Count = 6, Spacing = 200f },
                    new Group { Unit = Ground.MissileEmplacement, Count = 2, Forward = -1500f, Right = 500f },
                    new Group { Unit = Ground.Tank, Count = 2, Place = Place.BehindHill, Spacing = 60f }
                }
            },
            new Scenario
            {
                Title = "AGM-48: lase, then leave",
                Steps = new[]
                {
                    "Launch at 10 km. Keep the target in view until the tone (HANDOFF).",
                    "Launch two missiles, then select a different target before the tone. The two must follow.",
                    "Select a different target after the tone. The missile must stay on its target.",
                    "Launch, then hide before the tone. The missile takes the same target or the nearest one.",
                    "Do the same with the truck that is alone and moves."
                },
                Player = new Plane { Type = Planes.Compass, Weapons = compass48, Distance = 15000f, Height = 2000f, Speed = 200f },
                Groups = new[]
                {
                    new Group { Unit = Ground.FightingVehicle, Count = 4 },
                    new Group { Unit = Ground.Carrier, Count = 4, Right = 900f },
                    new Group { Unit = Ground.Truck, Count = 3, Right = 900f, Forward = 700f },
                    new Group { Unit = Ground.FastTruck, Right = -2000f, Moves = true }
                }
            },
            new Scenario
            {
                Title = "Helicopter: ATP-1 and AGM-48",
                Steps = new[]
                {
                    "ATP-1: get LOCK at 8 km or less, launch, then go behind cover.",
                    "AGM-48: launch at more than 7 km and lase until the tone.",
                    "AGM-48: launch at less than 6 km. No laser is necessary.",
                    "The tanks can shoot at you at short range."
                },
                Player = new Plane { Type = Planes.Chicane, Weapons = chicane, Distance = 9500f, Height = 250f, Speed = 50f },
                Groups = new[]
                {
                    new Group { Unit = Ground.Tank, Count = 5 },
                    new Group { Unit = Ground.FightingVehicle, Count = 3, Right = 700f, Forward = 400f },
                    new Group { Unit = Ground.Tank, Count = 2, Place = Place.BehindHill, Spacing = 60f }
                }
            },
            new Scenario
            {
                Title = "Targets with a CRAM",
                Steps = new[]
                {
                    "There are three groups. A CRAM protects each one.",
                    "Left group: launch one missile. Center: two missiles. Right: four missiles.",
                    "Count how many missiles hit. Is the defense too strong?"
                },
                Player = new Plane { Type = Planes.Brawler, Weapons = brawler68, Distance = 19000f, Height = 2500f, Speed = 180f },
                Groups = new[]
                {
                    new Group { Unit = Ground.Tank, Count = 2, Right = -3500f },
                    new Group { Unit = Ground.Cram, Right = -3500f, Forward = 300f },
                    new Group { Unit = Ground.Tank, Count = 2 },
                    new Group { Unit = Ground.Cram, Forward = 300f },
                    new Group { Unit = Ground.Tank, Count = 2, Right = 3500f },
                    new Group { Unit = Ground.Cram, Right = 3500f, Forward = 300f }
                }
            },
            new Scenario
            {
                Title = "Teammates",
                Steps = new[]
                {
                    "AI aircraft attack the same area. Watch them: they must make one launch at a time.",
                    "Select a target that a teammate lases. You can get LOCK without your own laser.",
                    "Do the AI pilots attack sufficiently, or do they only fly around?"
                },
                Player = new Plane { Type = Planes.Compass, Weapons = compass48, Distance = 16000f, Height = 2500f, Speed = 200f },
                Others = new[]
                {
                    new Plane { Type = Planes.Compass, Weapons = compass48, Distance = 14000f, Height = 2000f, Speed = 200f, Side = 1200f },
                    new Plane { Type = Planes.Brawler, Weapons = brawler68, Distance = 17000f, Height = 2000f, Speed = 180f, Side = -1200f },
                    new Plane { Type = Planes.Chicane, Weapons = chicane, Distance = 9000f, Height = 500f, Speed = 50f, Side = 500f }
                },
                Groups = new[]
                {
                    new Group { Unit = Ground.Tank, Count = 6 },
                    new Group { Unit = Ground.FightingVehicle, Count = 6, Right = 1000f },
                    new Group { Unit = Ground.Truck, Count = 6, Right = -1000f }
                }
            },
            new Scenario
            {
                Title = "Small battle",
                Steps = new[]
                {
                    "Destroy the enemy group in any way. Air defenses and enemy aircraft are active.",
                    "Is the battle slower and more tactical?",
                    "Is the HUD clear when many units are in view?"
                },
                Player = new Plane { Type = Planes.Compass, Weapons = compass48, Distance = 22000f, Height = 3000f, Speed = 200f },
                Others = new[]
                {
                    new Plane { Type = Planes.Brawler, Weapons = brawler68, Distance = 20000f, Height = 2000f, Speed = 180f, Side = -1500f },
                    new Plane { Type = Planes.Compass, Weapons = compass48, Distance = 22000f, Height = 3500f, Speed = 200f, Side = 1500f },
                    new Plane { Type = Planes.Compass, Weapons = compass48, Distance = -12000f, Height = 3000f, Speed = 200f, Side = 1000f, Enemy = true },
                    new Plane { Type = Planes.Compass, Weapons = compass48, Distance = -12000f, Height = 3000f, Speed = 200f, Side = -1000f, Enemy = true }
                },
                Groups = new[]
                {
                    new Group { Unit = Ground.Tank, Count = 6 },
                    new Group { Unit = Ground.FightingVehicle, Count = 6, Right = 1000f },
                    new Group { Unit = Ground.Truck, Count = 4, Right = -1000f, Forward = 800f },
                    new Group { Unit = Ground.AntiAirGun, Count = 2, Right = 500f, Forward = 500f, Spacing = 800f },
                    new Group { Unit = Ground.AntiAirMissile, Count = 2, Right = -500f, Forward = 300f, Spacing = 900f },
                    new Group { Unit = Ground.Cram, Forward = 700f },
                    new Group { Unit = Ground.Radar, Forward = 1500f },
                    new Group { Unit = Ground.Tank, Count = 6, Forward = -4500f, Owner = Side.Friend },
                    new Group { Unit = Ground.Carrier, Count = 4, Forward = -5000f, Right = 600f, Owner = Side.Friend }
                }
            },
            new Scenario
            {
                Title = "Rockets: AGR-18",
                Steps = new[]
                {
                    "Dive, and move the sight to the trucks. The group divides, and the trucks in the inner circle are filled.",
                    "The arc of the sight becomes shorter. Fire between its two lines. The pairs must land in the inner circle.",
                    "Turn and dive with different angles. The sight must stay correct.",
                    "Compare the area of effect: trucks at the left, IFVs at the center, emplacements at the right.",
                    "Select an IFV. The rockets do not follow the laser.",
                    "Attack the tanks behind the hill. The rockets have almost no effect."
                },
                Player = new Plane { Type = Planes.Compass, Weapons = compass18, Distance = 9000f, Height = 1500f, Speed = 200f },
                Groups = new[]
                {
                    new Group { Unit = Ground.Truck, Count = 9, Spacing = 35f, Right = -900f },
                    new Group { Unit = Ground.FightingVehicle, Count = 4, Spacing = 150f },
                    new Group { Unit = Ground.MissileEmplacement, Count = 4, Spacing = 40f, Right = 900f },
                    new Group { Unit = Ground.Tank, Count = 2, Place = Place.BehindHill, Spacing = 60f }
                }
            },
            new Scenario
            {
                Title = "Rockets: AGR-24",
                Steps = new[]
                {
                    "Without a target, one press launches one rocket. The circle is smaller than the one of the AGR-18.",
                    "Compare the area of effect: trucks at the left, armored vehicles at the center, tanks at the right.",
                    "Select a tank. The sight goes away. One press launches one rocket, and a held trigger launches one each 0.7 seconds.",
                    "Launch, then select a different tank. The rocket must go to it.",
                    "Launch before the laser is on the target, or at a target behind the hill.",
                    "A teammate also attacks with rockets. Watch how it attacks the trucks."
                },
                Player = new Plane { Type = Planes.Brawler, Weapons = brawler24, Distance = 9000f, Height = 1500f, Speed = 180f },
                Others = new[] { new Plane { Type = Planes.Compass, Weapons = compass18, Distance = 11000f, Height = 1200f, Speed = 200f, Side = 1200f } },
                Groups = new[]
                {
                    new Group { Unit = Ground.Truck, Count = 9, Spacing = 40f, Right = -900f },
                    new Group { Unit = Ground.Carrier, Count = 9, Spacing = 40f },
                    new Group { Unit = Ground.Tank, Count = 4, Spacing = 100f, Right = 900f },
                    new Group { Unit = Ground.Tank, Count = 2, Place = Place.BehindHill, Spacing = 60f }
                }
            },
            new Scenario
            {
                Title = "Rockets: helicopter",
                Steps = new[]
                {
                    "Hover or fly slowly, and put the impact sight on the trucks.",
                    "Lift the nose until the sight goes away. The rocket then flies farther than its maximum range.",
                    "Attack the IFVs. Use more rockets for each one, or fly nearer."
                },
                Player = new Plane { Type = Planes.Chicane, Weapons = chicane18, Distance = 5000f, Height = 200f, Speed = 50f },
                Groups = new[]
                {
                    new Group { Unit = Ground.Truck, Count = 9, Spacing = 35f, Right = -500f },
                    new Group { Unit = Ground.FightingVehicle, Count = 4, Spacing = 100f, Right = 400f }
                }
            },
            new Scenario
            {
                Title = "Bombs: PAB-250 and PAB-125",
                Steps = new[]
                {
                    "Dive at the group at the left. Put the circle on one truck and drop one bomb.",
                    "Select the row at the center (long press), fly level along it and hold the trigger.",
                    "Fly low (300 m) at the armored vehicles at the right, 10 km away. Hold the trigger before HOLD appears, and follow the loft cues.",
                    "Fly very low. The sight shows TOO LOW, and the bomb does not explode."
                },
                Player = new Plane { Type = Planes.Brawler, Weapons = brawlerPab, Mixed = true, Distance = 11000f, Height = 1200f, Speed = 200f },
                Groups = new[]
                {
                    new Group { Unit = Ground.Truck, Count = 6, Spacing = 130f, InRow = true },
                    new Group { Unit = Ground.Truck, Count = 9, Spacing = 40f, Right = -1000f },
                    new Group { Unit = Ground.FightingVehicle, Count = 4, Spacing = 60f, Right = 1000f },
                    new Group { Unit = Ground.Tank, Count = 2, Spacing = 80f, Right = 500f, Forward = 900f }
                }
            },
            new Scenario
            {
                Title = "Bombs: glide bombs",
                Steps = new[]
                {
                    "Select some vehicles. A circle shows the ones in reach. Hold the trigger: one bomb goes to each.",
                    "Without a target, point the nose at the ground and drop.",
                    "Fly low and fast at a target that is too far. Hold the trigger and pull up: a loft reaches farther.",
                    "Attack the truck that moves. The bomb goes to its old position.",
                    "Use the GBM-500LR against the group of nine trucks."
                },
                Player = new Plane { Type = Planes.Ifrit, Weapons = ifritGlide, Mixed = true, Distance = 24000f, Height = 4000f, Speed = 250f },
                Groups = new[]
                {
                    new Group { Unit = Ground.Truck, Count = 9, Spacing = 60f },
                    new Group { Unit = Ground.FightingVehicle, Count = 4, Spacing = 300f, Right = 1500f },
                    new Group { Unit = Ground.FastTruck, Right = -1500f, Moves = true },
                    new Group { Unit = Ground.Radar, Right = -900f, Forward = 1500f }
                }
            },
            new Scenario
            {
                Title = "Bombs: GPO-500 and GPO-2P",
                Steps = new[]
                {
                    "Select the factory on the HUD. Hold the trigger, then turn away.",
                    "Come back into line of sight for the last 10 seconds.",
                    "The hard structures have a thick roof. The GPO-500 does almost nothing to them.",
                    "Drop a GPO-2P on a shelter and on the bunker.",
                    "A teammate also lases targets. They have a blue mark."
                },
                Player = new Plane { Type = Planes.Brawler, Weapons = brawlerGpo, Mixed = true, Distance = 14000f, Height = 2500f, Speed = 200f },
                Others = new[] { new Plane { Type = Planes.Compass, Weapons = compass48, Distance = 15000f, Height = 2500f, Speed = 200f, Side = 1500f } },
                Groups = new[]
                {
                    new Group { Unit = Ground.Factory, Forward = 300f },
                    new Group { Unit = Ground.Shelter, Count = 4, Spacing = 120f, Right = 900f },
                    new Group { Unit = Ground.Bunker, Count = 2, Spacing = 150f, Right = -900f },
                    new Group { Unit = Ground.Hangar, Right = 400f, Forward = 1200f },
                    new Group { Unit = Ground.Pillbox, Count = 2, Spacing = 100f, Right = -400f, Forward = -500f },
                    new Group { Unit = Ground.Tank, Count = 3, Spacing = 100f, Right = -1500f, Forward = 600f }
                }
            },
            new Scenario
            {
                Title = "Bombs: bomber",
                Steps = new[]
                {
                    "Select a full group with a long press, fly level over it and hold the trigger.",
                    "Without a selected target, dive and hold the trigger: a carpet of bombs falls.",
                    "Look at the frames per second.",
                    "The GPO-500 can use the laser of the teammate."
                },
                Player = new Plane { Type = Planes.Darkreach, Weapons = bomber, Mixed = true, Distance = 16000f, Height = 3500f, Speed = 220f },
                Others = new[] { new Plane { Type = Planes.Compass, Weapons = compass48, Distance = 14000f, Height = 2500f, Speed = 200f, Side = 1500f } },
                Groups = new[]
                {
                    new Group { Unit = Ground.Truck, Count = 8, Spacing = 70f, InRow = true },
                    new Group { Unit = Ground.FightingVehicle, Count = 8, Spacing = 70f, InRow = true, Forward = 700f },
                    new Group { Unit = Ground.Factory, Right = 1200f, Forward = 500f }
                }
            },
            new Scenario
            {
                Title = "Bombs: nuclear",
                Steps = new[]
                {
                    "Select a tank, fly level and hold the trigger for more than one second.",
                    "Turn away. The sight shows if you are far enough.",
                    "Restart, and do the same with a loft from low altitude."
                },
                Player = new Plane { Type = Planes.Ifrit, Weapons = ifritNuclear, Distance = 16000f, Height = 3000f, Speed = 260f },
                Groups = new[] { new Group { Unit = Ground.Tank, Count = 16, Spacing = 150f }, new Group { Unit = Ground.Truck, Count = 9, Spacing = 300f, Right = 1200f } }
            },
            new Scenario
            {
                Title = "Rockets: AI runs",
                Steps = new[]
                {
                    "Do not attack. Watch the AI aircraft from outside, or fly behind them.",
                    "Helicopters: they come low, launch two pairs, correct, and launch a ripple. Then they turn away before the target.",
                    "Airplanes: near the air defense at the right, they come low and climb late. At the left, they dive from a larger height.",
                    "Do the pilots act like different persons? Some fly near, others launch from far away or leave after one run."
                },
                Player = new Plane { Type = Planes.Compass, Weapons = compass18, Distance = 9000f, Height = 1500f, Speed = 200f },
                Others = new[]
                {
                    new Plane { Type = Planes.Chicane, Weapons = chicane18, Distance = 5500f, Height = 150f, Speed = 50f, Side = -900f },
                    new Plane { Type = Planes.Chicane, Weapons = chicane24, Distance = 6500f, Height = 150f, Speed = 50f, Side = -300f },
                    new Plane { Type = Planes.Compass, Weapons = compass18, Distance = 11000f, Height = 1500f, Speed = 200f, Side = 1500f },
                    new Plane { Type = Planes.Brawler, Weapons = brawler24, Distance = 13000f, Height = 1500f, Speed = 180f, Side = -1500f }
                },
                Groups = new[]
                {
                    new Group { Unit = Ground.Truck, Count = 9, Spacing = 40f, Right = -900f },
                    new Group { Unit = Ground.Truck, Count = 9, Spacing = 40f, Right = 900f, Forward = 2500f },
                    new Group { Unit = Ground.AntiAirGun, Right = 1100f, Forward = 2700f }
                }
            },
            new Scenario
            {
                Title = "Air: radar missiles",
                Steps = new[]
                {
                    "AAM-29: select one enemy and wait for the lock. Is the dot in the circle easy to understand?",
                    "Launch inside the no-escape range. Turn away up to 50 degrees and keep the dot in the circle until the handoff.",
                    "Select three enemies. One press launches at each one with a lock. Look at the squares below the circle.",
                    "Change the weapon during the support. Then do the same with the AAM-36.",
                    "The enemies have only infrared missiles. The AI pilots do not have their new tactics yet."
                },
                Player = new Plane { Type = Planes.Ifrit, Weapons = ifritRadar, Mixed = true, Distance = 25000f, Height = 5000f, Speed = 270f },
                Others = new[]
                {
                    new Plane { Type = Planes.Revoker, Weapons = revokerHeat, Distance = -20000f, Height = 5000f, Speed = 250f, Enemy = true },
                    new Plane { Type = Planes.Revoker, Weapons = revokerHeat, Distance = -22000f, Height = 4000f, Speed = 250f, Side = 4000f, Enemy = true },
                    new Plane { Type = Planes.Revoker, Weapons = revokerHeat, Distance = -22000f, Height = 6000f, Speed = 250f, Side = -4000f, Enemy = true }
                },
                Groups = new Group[0]
            },
            new Scenario
            {
                Title = "Air: infrared missiles",
                Steps = new[]
                {
                    "IRM-S2: put an enemy into the circle without a selection. Do you get the lock and the sound?",
                    "Look to the side. The circle follows your eyes, and stops with a cross at its limit.",
                    "Select an enemy that is not in the circle. The seeker goes to it.",
                    "Do the same with the MMR-S3. Its circle is smaller and stops earlier.",
                    "Launch from the front, from the side and from behind."
                },
                Player = new Plane { Type = Planes.Ifrit, Weapons = ifritHeat, Mixed = true, Distance = 9000f, Height = 3000f, Speed = 230f },
                Others = new[]
                {
                    new Plane { Type = Planes.Compass, Weapons = compass18, Distance = -4000f, Height = 3000f, Speed = 200f, Enemy = true },
                    new Plane { Type = Planes.Compass, Weapons = compass18, Distance = -6000f, Height = 3500f, Speed = 200f, Side = 2500f, Enemy = true },
                    new Plane { Type = Planes.Revoker, Weapons = revokerHeat, Distance = -9000f, Height = 4000f, Speed = 230f, Side = -2500f, Enemy = true }
                },
                Groups = new Group[0]
            }
        };
    }
}
