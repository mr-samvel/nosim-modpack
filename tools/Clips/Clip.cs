using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NOSim.Playground;
using NOSim.Tools;
using UnityEngine;
using Plane = NOSim.Playground.Plane;

namespace NOSim.Clips
{
    /// <summary>A clip can have more than one part. Each part has its own lines, and its own place for the second camera.</summary>
    internal sealed class Part
    {
        /// <summary>One line below each side: what the base game does, and what the feature adds. Only facts (specs\03-clips.md).</summary>
        internal string Base, Added;
        /// <summary>The type of the units that the second camera looks at.</summary>
        internal string Watched;
        /// <summary>The place of the second camera from the watched units: meters to the right, up, and forward, as the pilot sees it. The recorder turns it if something is in the way.</summary>
        internal Vector3 CameraPlace;
    }

    /// <summary>One feature of the mod: a battle, and what the pilot does in it. The same clip runs in the base game and with the mod.</summary>
    internal sealed class Clip
    {
        private const float Field = -1100f; // Meters to the right of the target area: open fields, where no building hides the targets
        private const float LongestFlight = 120f;

        internal string Name;
        internal Plane Player;
        internal Plane Teammate;
        internal Group[] Groups;
        internal Part[] Parts;
        internal bool CameraFollows;
        /// <summary>Shows the symbol of the selected target larger, in a corner.</summary>
        internal bool HasLens;
        /// <summary>Shows the time, the launches and the destroyed targets, to compare the pace.</summary>
        internal bool HasCount;
        /// <summary>The part of the clip that plays faster, in seconds from its start.</summary>
        internal float FastFrom, FastTo;
        internal Func<Pilot, IEnumerator> Fly;

        internal Scenario Scenario => new Scenario { Title = Name, Steps = new string[0], Player = Player, Groups = Groups, Others = Teammate == null ? new Plane[0] : new[] { Teammate } };

        internal static Clip Find(string name) => All.First(c => c.Name == name);

        internal static readonly Clip[] All =
        {
            new Clip
            {
                Name = "pace-agm-48",
                HasCount = true,
                HasLens = true,
                Player = new Plane { Type = Planes.Compass, Weapons = new[] { Arms.Cannon25, Arms.Agm48, Arms.MmrS3 }, Distance = 11400f, Height = 1500f, Speed = 200f, Side = Field },
                Groups = new[] { new Group { Unit = Ground.FightingVehicle, Count = 4, Spacing = 100f, Right = Field } },
                Parts = new[]
                {
                    new Part
                    {
                        Base = "Four targets selected. One press launches four missiles.",
                        Added = "One target at a time: lock, launch, lase until HANDOFF, next target.",
                        Watched = Ground.FightingVehicle,
                        CameraPlace = new Vector3(160f, 45f, -80f)
                    }
                },
                Fly = FourVehicles
            },
            new Clip
            {
                Name = "core-symbols",
                Player = new Plane { Type = Planes.Compass, Weapons = new[] { Arms.Cannon25, Arms.Agm48, Arms.MmrS3 }, Distance = 17000f, Height = 2000f, Speed = 200f },
                Groups = new[]
                {
                    new Group { Unit = Ground.Tank, Count = 6, Right = Field },
                    new Group { Unit = Ground.FightingVehicle, Count = 6, Right = 1000f },
                    new Group { Unit = Ground.Truck, Count = 4, Forward = 800f },
                    new Group { Unit = Ground.AntiAirGun, Count = 2, Right = 500f, Forward = 900f, Spacing = 800f },
                    new Group { Unit = Ground.Radar, Right = -500f, Forward = 1500f },
                    new Group { Unit = Ground.Tank, Count = 2, Place = Place.BehindHill, Spacing = 60f },
                    new Group { Unit = Ground.Tank, Count = 3, Right = 4500f, Forward = -3000f, Owner = Side.Friend },
                    new Group { Unit = Ground.Truck, Count = 3, Right = -3000f, Forward = -2000f, Owner = Side.Neutral }
                },
                Parts = new[]
                {
                    new Part
                    {
                        Base = "One symbol shape for all enemy ground units.",
                        Added = "The shape shows the type and the sensor. A number shows a group. Far units are small.",
                        Watched = Ground.FightingVehicle,
                        CameraPlace = new Vector3(330f, 90f, -120f)
                    }
                },
                FastFrom = 2f, FastTo = 38f,
                Fly = Approach
            },
            new Clip
            {
                Name = "agm-68",
                HasLens = true,
                Player = new Plane { Type = Planes.Brawler, Weapons = new[] { Arms.Cannon35, Arms.Agm68, Arms.IrmS2 }, Distance = 9500f, Height = 1500f, Speed = 180f, Side = Field },
                Groups = new[] { new Group { Unit = Ground.Tank, Count = 4, Spacing = 100f, Right = Field } },
                Parts = new[]
                {
                    new Part
                    {
                        Base = "No lock is necessary. The datalink guides the missile to the target.",
                        Added = "The seeker must lock the target before the launch. The datalink does not guide the missile.",
                        Watched = Ground.Tank,
                        CameraPlace = new Vector3(160f, 45f, -80f)
                    }
                },
                Fly = SeekerMissiles
            },
            new Clip
            {
                Name = "agm-48",
                HasLens = true,
                Player = new Plane { Type = Planes.Compass, Weapons = new[] { Arms.Cannon25, Arms.Agm48, Arms.MmrS3 }, Distance = 11400f, Height = 1500f, Speed = 200f, Side = Field },
                Groups = new[] { new Group { Unit = Ground.FightingVehicle, Count = 4, Spacing = 100f, Right = Field } },
                Parts = new[]
                {
                    new Part
                    {
                        Base = "No lock is necessary. The datalink guides the missile to the target.",
                        Added = "The laser of the aircraft guides the missile until HANDOFF. Then its seeker finds the target.",
                        Watched = Ground.FightingVehicle,
                        CameraPlace = new Vector3(160f, 45f, -80f)
                    }
                },
                Fly = LaserMissiles
            },
            new Clip
            {
                Name = "rockets-agr18",
                Player = new Plane { Type = Planes.Compass, Weapons = new[] { Arms.Cannon25, Arms.Agr18, Arms.MmrS3 }, Distance = 5000f, Height = 900f, Speed = 190f, Side = Field - 900f },
                Groups = new[] { new Group { Unit = Ground.Truck, Count = 9, Spacing = 35f, Right = Field } },
                Parts = new[]
                {
                    new Part
                    {
                        Base = "The rockets fly straight. The HUD does not show the impact point.",
                        Added = "The rockets fall with a spread. The HUD shows the impact point and the spread.",
                        Watched = Ground.Truck,
                        CameraPlace = new Vector3(130f, 40f, -90f)
                    }
                },
                Fly = pilot => DiveAttack(pilot, Ground.Truck, 2100f, 1f, 14f)
            },
            new Clip
            {
                Name = "rockets-agr24",
                Player = new Plane { Type = Planes.Brawler, Weapons = new[] { Arms.Cannon35, Arms.Agr24, Arms.IrmS2 }, Distance = 6000f, Height = 1300f, Speed = 180f, Side = Field },
                Groups = new[]
                {
                    new Group { Unit = Ground.Truck, Count = 9, Spacing = 35f, Right = Field },
                    new Group { Unit = Ground.Tank, Count = 2, Spacing = 130f, Right = Field, Forward = 2300f }
                },
                Parts = new[]
                {
                    new Part
                    {
                        Base = "Without a target: the rockets fly straight. The HUD does not show the impact point.",
                        Added = "Without a target: the rockets fall freely. The HUD shows the impact point.",
                        Watched = Ground.Truck,
                        CameraPlace = new Vector3(130f, 40f, -90f)
                    },
                    new Part
                    {
                        Base = "With a target: one rocket launches each 0.1 seconds.",
                        Added = "With a target: one rocket launches each 0.7 seconds.",
                        Watched = Ground.Tank,
                        CameraPlace = new Vector3(170f, 50f, -110f)
                    },
                    new Part
                    {
                        Base = "New target: the rockets in flight lose the laser and drift from the first target.",
                        Added = "New target: the rockets in flight follow the laser to it.",
                        Watched = Ground.Tank,
                        CameraPlace = new Vector3(170f, 50f, -110f)
                    }
                },
                Fly = AllRocketModes
            },
            new Clip
            {
                Name = "bombs-dive",
                Player = new Plane { Type = Planes.Brawler, Weapons = new[] { Arms.Cannon35, Arms.Pab250, Arms.IrmS2 }, Distance = 6000f, Height = 2300f, Speed = 190f, Side = Field - 900f },
                Groups = new[] { new Group { Unit = Ground.Truck, Count = 9, Spacing = 40f, Right = Field } },
                Parts = new[]
                {
                    new Part
                    {
                        Base = "The bomb steers to the impact point of the sight during the full fall.",
                        Added = "The bomb falls without guidance. In the last 3 seconds, a seeker corrects 40 m or less.",
                        Watched = Ground.Truck,
                        CameraPlace = new Vector3(190f, 55f, -110f)
                    }
                },
                Fly = pilot => DiveAttack(pilot, Ground.Truck, 2900f, 0.05f, 28f)
            },
            new Clip
            {
                Name = "bombs-level",
                Player = new Plane { Type = Planes.Brawler, Weapons = new[] { Arms.Cannon35, Arms.Pab250, Arms.IrmS2 }, Distance = 4500f, Height = 600f, Speed = 200f, Side = Field },
                Groups = new[] { new Group { Unit = Ground.Truck, Count = 6, Spacing = 90f, InRow = true, Right = Field } },
                Parts = new[]
                {
                    new Part
                    {
                        Base = "One release time for all selected targets. The bombs steer to the targets.",
                        Added = "One release time for each selected target. One bomb drops for each target.",
                        Watched = Ground.Truck,
                        CameraPlace = new Vector3(330f, 90f, -120f)
                    }
                },
                Fly = LevelDrop
            },
            new Clip
            {
                Name = "bombs-loft",
                Player = new Plane { Type = Planes.Brawler, Weapons = new[] { Arms.Cannon35, Arms.Pab250, Arms.IrmS2 }, Distance = 9000f, Height = 300f, Speed = 250f, Side = Field },
                Groups = new[] { new Group { Unit = Ground.FightingVehicle, Count = 4, Spacing = 60f, Right = Field } },
                Parts = new[]
                {
                    new Part
                    {
                        Base = "The HUD shows the time to the release.",
                        Added = "The HUD shows the pull-up time and the climb angle for a loft. The release is automatic.",
                        Watched = Ground.FightingVehicle,
                        CameraPlace = new Vector3(190f, 55f, -110f)
                    }
                },
                FastFrom = 19f, FastTo = 40f,
                Fly = Loft
            },
            new Clip
            {
                Name = "bombs-glide",
                Player = new Plane { Type = Planes.Ifrit, Weapons = new[] { Arms.Cannon35, Arms.Pab250Lr, Arms.MmrS3 }, Distance = 9000f, Height = 1500f, Speed = 250f, Side = Field },
                Groups = new[] { new Group { Unit = Ground.FightingVehicle, Count = 4, Spacing = 130f, Right = Field } },
                Parts = new[]
                {
                    new Part
                    {
                        Base = "The datalink gives the target position to the bomb during the flight.",
                        Added = "The HUD shows how many targets are in reach. Each bomb gets one position at the drop.",
                        Watched = Ground.FightingVehicle,
                        CameraPlace = new Vector3(230f, 65f, -130f)
                    }
                },
                FastFrom = 7f, FastTo = 38f,
                Fly = GlideDrop
            },
            new Clip
            {
                Name = "bombs-laser",
                HasLens = true,
                Player = new Plane { Type = Planes.Brawler, Weapons = new[] { Arms.Cannon35, Arms.Gpo500, Arms.IrmS2 }, Distance = 5700f, Height = 1500f, Speed = 200f, Side = Field },
                Groups = new[] { new Group { Unit = Ground.Tank, Right = Field } },
                Parts = new[]
                {
                    new Part
                    {
                        Base = "The GPO-500 steers to the selected target without a laser.",
                        Added = "The GPO-500 falls without guidance. It follows a laser in the last 10 seconds.",
                        Watched = Ground.Tank,
                        CameraPlace = new Vector3(110f, 35f, -80f)
                    }
                },
                Fly = LaserBomb
            },
            new Clip
            {
                Name = "core-structures",
                HasLens = true,
                Player = new Plane { Type = Planes.Brawler, Weapons = new[] { Arms.Cannon35, Arms.Gpo500, Arms.IrmS2 }, Distance = 9000f, Height = 1300f, Speed = 200f, Side = Field },
                Groups = new[]
                {
                    new Group { Unit = Ground.Factory, Right = Field - 250f },
                    new Group { Unit = Ground.Shelter, Count = 2, Spacing = 150f, Right = Field + 200f },
                    new Group { Unit = Ground.Bunker, Right = Field - 600f, Forward = 300f },
                    new Group { Unit = Ground.FightingVehicle, Count = 2, Spacing = 100f, Right = Field, Forward = -400f }
                },
                Parts = new[]
                {
                    new Part
                    {
                        Base = "Structures have the same symbol as other units.",
                        Added = "Structures have wide symbols. A thick roof shows a hard structure.",
                        Watched = Ground.Factory,
                        CameraPlace = new Vector3(430f, 150f, -330f)
                    }
                },
                Fly = SelectStructures
            },
            new Clip
            {
                Name = "core-keys",
                HasLens = true,
                Player = new Plane { Type = Planes.Compass, Weapons = new[] { Arms.Cannon25, Arms.Agm48, Arms.MmrS3 }, Distance = 9500f, Height = 1500f, Speed = 190f, Side = Field },
                Groups = new[]
                {
                    new Group { Unit = Ground.Tank, Right = Field - 700f },
                    new Group { Unit = Ground.FightingVehicle, Right = Field },
                    new Group { Unit = Ground.Radar, Right = Field, Forward = 900f },
                    new Group { Unit = Ground.Truck, Right = Field + 700f }
                },
                Parts = new[]
                {
                    new Part
                    {
                        Base = "The pilot selects a target with the designator at the center of the view.",
                        Added = "Four keys also select the next target: up, down, left or right.",
                        Watched = Ground.FightingVehicle,
                        CameraPlace = new Vector3(60f, 20f, -50f)
                    }
                },
                Fly = SelectInTurn
            },
            new Clip
            {
                Name = "agm-hidden",
                HasLens = true,
                Player = new Plane { Type = Planes.Brawler, Weapons = new[] { Arms.Cannon35, Arms.Agm68, Arms.IrmS2 }, Distance = 10000f, Height = 900f, Speed = 190f },
                Groups = new[] { new Group { Unit = Ground.Tank, Count = 2, Place = Place.BehindHill, Spacing = 60f } },
                Parts = new[]
                {
                    new Part
                    {
                        Base = "A launch at a hidden target is possible. The datalink position is sufficient.",
                        Added = "A launch at a hidden target is not possible. The seeker must see the target.",
                        Watched = Ground.Tank,
                        CameraPlace = new Vector3(110f, 45f, -80f)
                    }
                },
                Fly = HiddenTarget
            },
            new Clip
            {
                Name = "agm-48-switch",
                HasLens = true,
                Player = new Plane { Type = Planes.Compass, Weapons = new[] { Arms.Cannon25, Arms.Agm48, Arms.MmrS3 }, Distance = 11600f, Height = 1500f, Speed = 200f, Side = Field },
                Groups = new[] { new Group { Unit = Ground.FightingVehicle, Count = 2, Spacing = 220f, Right = Field } },
                Parts = new[]
                {
                    new Part
                    {
                        Base = "The missile keeps the target that was selected at the launch.",
                        Added = "Before HANDOFF, the missile follows the laser to a new target.",
                        Watched = Ground.FightingVehicle,
                        CameraPlace = new Vector3(200f, 60f, -140f)
                    }
                },
                Fly = SwitchTarget
            },
            new Clip
            {
                Name = "bombs-steer",
                Player = new Plane { Type = Planes.Brawler, Weapons = new[] { Arms.Cannon35, Arms.Pab250, Arms.IrmS2 }, Distance = 5600f, Height = 700f, Speed = 200f, Side = Field - 1500f },
                Groups = new[] { new Group { Unit = Ground.FightingVehicle, Right = Field } },
                Parts = new[]
                {
                    new Part
                    {
                        Base = "The HUD shows a line to the target and the time to the release.",
                        Added = "If the course is wrong, the HUD shows the angle and the side of the turn.",
                        Watched = Ground.FightingVehicle,
                        CameraPlace = new Vector3(110f, 35f, -80f)
                    }
                },
                Fly = CorrectCourse
            },
            new Clip
            {
                Name = "bombs-moving",
                Player = new Plane { Type = Planes.Ifrit, Weapons = new[] { Arms.Cannon35, Arms.Pab250Lr, Arms.MmrS3 }, Distance = 7000f, Height = 1800f, Speed = 230f, Side = Field - 800f },
                Groups = new[] { new Group { Unit = Ground.FastTruck, Right = Field, Moves = true } },
                Parts = new[]
                {
                    new Part
                    {
                        Base = "The bomb follows a target that moves.",
                        Added = "The bomb glides to the position that the target had at the drop.",
                        Watched = Ground.FastTruck,
                        CameraPlace = new Vector3(420f, 130f, 250f)
                    }
                },
                CameraFollows = true,
                FastFrom = 9f, FastTo = 20f,
                Fly = MovingTarget
            },
            new Clip
            {
                Name = "bombs-submunitions",
                Player = new Plane { Type = Planes.Ifrit, Weapons = new[] { Arms.Cannon35, Arms.Gbm500Lr, Arms.MmrS3 }, Distance = 8500f, Height = 2000f, Speed = 240f, Side = Field - 800f },
                Groups = new[] { new Group { Unit = Ground.Truck, Count = 9, Spacing = 60f, Right = Field } },
                Parts = new[]
                {
                    new Part
                    {
                        Base = "The GBM-500LR opens 2.5 km from the target.",
                        Added = "The GBM-500LR opens 1 km from the target. The circle shows the search area.",
                        Watched = Ground.Truck,
                        CameraPlace = new Vector3(230f, 80f, -160f)
                    }
                },
                FastFrom = 9f, FastTo = 27f,
                Fly = Submunitions
            },
            new Clip
            {
                Name = "bombs-nuclear",
                Player = new Plane { Type = Planes.Ifrit, Weapons = new[] { Arms.Cannon35, Arms.GpoN, Arms.MmrS3 }, Distance = 9000f, Height = 2600f, Speed = 260f, Side = Field },
                Groups = new[] { new Group { Unit = Ground.Tank, Count = 9, Spacing = 120f, Right = Field } },
                Parts = new[]
                {
                    new Part
                    {
                        Base = "The GPO-N steers to the target.",
                        Added = "The GPO-N falls without guidance. The HUD shows if the aircraft is far enough away.",
                        Watched = Ground.Tank,
                        CameraPlace = new Vector3(1500f, 420f, -700f)
                    }
                },
                FastFrom = 12f, FastTo = 26f,
                Fly = Nuclear
            },
            new Clip
            {
                Name = "bombs-teammate",
                HasLens = true,
                Player = new Plane { Type = Planes.Darkreach, Weapons = new[] { Arms.Gpo500, Arms.Gpo500 }, Distance = 8300f, Height = 1500f, Speed = 200f, Side = Field },
                Teammate = new Plane { Type = Planes.Compass, Weapons = new[] { Arms.Cannon25, Arms.MmrS3 }, Distance = 5200f, Height = 2600f, Speed = 190f, Side = Field + 900f },
                Groups = new[] { new Group { Unit = Ground.Tank, Right = Field } },
                Parts = new[]
                {
                    new Part
                    {
                        Base = "The GPO-500 steers to the selected target without a laser.",
                        Added = "The GPO-500 can follow the laser of a teammate. A blue mark shows this target.",
                        Watched = Ground.Tank,
                        CameraPlace = new Vector3(110f, 35f, -80f)
                    }
                },
                FastFrom = 18f, FastTo = 28f,
                Fly = TeammateLaser
            }
        };

        // ---- What the pilot does ----

        private static IEnumerator Approach(Pilot pilot)
        {
            yield return new WaitForSeconds(5f);
            pilot.Select(pilot.Enemies(Ground.FightingVehicle)[0]);
            yield return new WaitForSeconds(35f);
        }

        /// <summary>Two tanks, one after the other. Then the pilot leaves.</summary>
        private static IEnumerator SeekerMissiles(Pilot pilot)
        {
            const string locked = "LOCK";
            const float longestWait = 8f;
            List<Unit> tanks = pilot.Enemies(Ground.Tank);
            for (int i = 0; i < 2; i++)
            {
                pilot.Select(tanks[i]);
                pilot.PointAt(tanks[i]);
                float end = Time.time + longestWait;
                yield return new WaitForSeconds(1.5f);
                if (pilot.HasMod) yield return new WaitUntil(() => pilot.HudShows(locked) || Time.time > end);
                yield return pilot.Press(pilot.HasMod ? 0.4f : 0.05f);
            }
            pilot.Break(110f, 0f);
            yield return pilot.WaitForWeapons(LongestFlight);
        }

        private static IEnumerator SelectStructures(Pilot pilot)
        {
            yield return new WaitForSeconds(3f);
            foreach (string type in new[] { Ground.Factory, Ground.Shelter, Ground.Bunker })
            {
                Unit structure = pilot.Enemies(type)[0];
                pilot.Select(structure);
                pilot.LooksAt = structure;
                yield return new WaitForSeconds(3f);
            }
        }

        private static IEnumerator SelectInTurn(Pilot pilot)
        {
            Unit center = pilot.Enemies(Ground.FightingVehicle)[0];
            pilot.PointAt(center);
            yield return new WaitForSeconds(1.5f);
            pilot.Select(center);
            yield return new WaitForSeconds(2f);
            // Left, back, up, back, right
            (string Type, Vector2 Key)[] sequence =
            {
                (Ground.Tank, Vector2.left), (Ground.FightingVehicle, Vector2.right), (Ground.Radar, Vector2.up), (Ground.FightingVehicle, Vector2.down), (Ground.Truck, Vector2.right)
            };
            foreach ((string type, Vector2 key) in sequence)
            {
                Unit next = pilot.Enemies(type)[0];
                if (pilot.HasMod) pilot.PressTargetKey(key);
                else
                {
                    // The designator is at the center of the view, so the pilot must look at the target.
                    pilot.LooksAt = next;
                    yield return new WaitForSeconds(1f);
                    pilot.Select(next);
                }
                yield return new WaitForSeconds(pilot.HasMod ? 2.2f : 1.2f);
            }
        }

        private static IEnumerator HiddenTarget(Pilot pilot)
        {
            Unit tank = pilot.Enemies(Ground.Tank)[0];
            pilot.Select(tank);
            yield return new WaitForSeconds(2f);
            yield return pilot.Press(pilot.HasMod ? 0.6f : 0.05f);
            if (!pilot.HasMod)
            {
                pilot.Break(110f, 0f);
                yield return pilot.WaitForWeapons(LongestFlight);
                yield break;
            }
            // The HUD gives the reason. The pilot tries again from a nearer position, then leaves.
            yield return new WaitForSeconds(3f);
            yield return pilot.Press(0.6f);
            yield return new WaitForSeconds(2f);
            pilot.Break(110f, 0.1f);
            yield return new WaitForSeconds(6f);
        }

        private static IEnumerator SwitchTarget(Pilot pilot)
        {
            const string locked = "LOCK", handoff = "HANDOFF";
            const float longestWait = 12f;
            List<Unit> vehicles = pilot.Enemies(Ground.FightingVehicle);
            pilot.Select(vehicles[0]);
            pilot.PointAt(vehicles[0]);
            float end = Time.time + longestWait;
            yield return new WaitForSeconds(1.5f);
            if (pilot.HasMod) yield return new WaitUntil(() => pilot.HudShows(locked) || Time.time > end);
            yield return pilot.Press(pilot.HasMod ? 0.4f : 0.05f);
            pilot.KeepInView(vehicles[0], 30f);
            yield return new WaitForSeconds(1f);
            pilot.LooksAt = vehicles[0];
            yield return new WaitForSeconds(2f);
            pilot.Select(vehicles[1]);
            pilot.LooksAt = vehicles[1];
            if (pilot.HasMod) yield return new WaitUntil(() => pilot.HudShows(handoff) || Time.time > end + longestWait);
            yield return new WaitForSeconds(1f);
            yield return pilot.WaitForWeapons(6f);
            yield return pilot.WaitForWeapons(LongestFlight);
        }

        private static IEnumerator CorrectCourse(Pilot pilot)
        {
            Unit target = pilot.Enemies(Ground.FightingVehicle)[0];
            pilot.Select(target);
            yield return new WaitForSeconds(3f);
            pilot.FlyLevel(target.transform.position);
            yield return HoldForDrop(pilot, () => target.transform.position, 1, () => pilot.Break(-80f, 0.1f));
        }

        private static IEnumerator DropOne(Pilot pilot, string type)
        {
            List<Unit> group = pilot.Enemies(type);
            Unit center = group.OrderBy(u => (u.transform.position - pilot.Middle(group)).sqrMagnitude).First();
            yield return new WaitForSeconds(0.5f);
            pilot.Select(center);
            pilot.FlyLevel(center.transform.position);
            yield return new WaitForSeconds(3f);
            yield return pilot.Press(pilot.HasMod ? 0.3f : 0.05f);
            pilot.KeepInView(center, 45f);
            pilot.LooksAt = center;
            yield return pilot.WaitForWeapons(LongestFlight);
        }

        private static IEnumerator Submunitions(Pilot pilot)
        {
            yield return DropOne(pilot, Ground.Truck);
            yield return new WaitForSeconds(9f); // They fall after the bomb opens.
        }

        private static IEnumerator MovingTarget(Pilot pilot) => DropOne(pilot, Ground.FastTruck);

        private static IEnumerator Nuclear(Pilot pilot)
        {
            List<Unit> tanks = pilot.Enemies(Ground.Tank);
            Unit center = tanks.OrderBy(u => (u.transform.position - pilot.Middle(tanks)).sqrMagnitude).First();
            pilot.Select(center);
            pilot.FlyLevel(center.transform.position);
            yield return HoldForDrop(pilot, () => center.transform.position, 1, () => pilot.Break(150f, -0.05f));
            yield return new WaitForSeconds(4f);
        }

        private static IEnumerator TeammateLaser(Pilot pilot)
        {
            Unit target = pilot.Enemies(Ground.Tank)[0];
            Pilot teammate = Pilot.TakeTeammate(pilot.FindTeammate());
            teammate.Select(target);
            teammate.Orbit(target, 3500f, true);
            pilot.Select(target);
            pilot.FlyLevel(target.transform.position);
            yield return new WaitForSeconds(0.5f);
            pilot.LooksAt = target; // The mark of the laser
            yield return new WaitForSeconds(3.8f);
            pilot.LooksAt = null;
            yield return HoldForDrop(pilot, () => target.transform.position, 1, () =>
            {
                pilot.KeepInView(target, 50f);
                pilot.LooksAt = target;
            });
        }

        private static IEnumerator DiveAttack(Pilot pilot, string type, float distance, float press, float depression)
        {
            const float goodAim = 0.2f, nearest = 0.6f; // Degrees, and a part of the distance
            List<Unit> group = pilot.Enemies(type);
            Unit center = group.OrderBy(u => (u.transform.position - pilot.Middle(group)).sqrMagnitude).First();
            pilot.LooksAt = center;
            if (!pilot.HasMod) distance *= 1.25f; // The sight of the base game decides: the pilot presses when it reaches the target.
            yield return pilot.RollIn(center, -900f, depression);
            pilot.LooksAt = null;
            yield return new WaitUntil(() => pilot.DistanceTo(center) < distance && pilot.AimError < goodAim || pilot.DistanceTo(center) < distance * nearest);
            yield return pilot.Press(press);
            pilot.Break(-70f, 0.15f);
            yield return pilot.WaitForWeapons(LongestFlight);
        }

        /// <summary>Unguided at the trucks, then guided at a tank behind them, then a second tank while the rockets are in flight.</summary>
        private static IEnumerator AllRocketModes(Pilot pilot)
        {
            const float unguidedDistance = 2700f, guidedDistance = 3300f, goodAim = 0.2f;
            List<Unit> trucks = pilot.Enemies(Ground.Truck), tanks = pilot.Enemies(Ground.Tank);
            Unit center = trucks.OrderBy(u => (u.transform.position - pilot.Middle(trucks)).sqrMagnitude).First();
            pilot.AimAt(center);
            yield return new WaitUntil(() => pilot.DistanceTo(center) < unguidedDistance && pilot.AimError < goodAim || pilot.DistanceTo(center) < unguidedDistance * 0.7f);
            yield return pilot.Press(1f);
            yield return new WaitForSeconds(1.5f);

            pilot.Part = 1;
            pilot.Select(tanks[0]);
            pilot.PointAt(tanks[0]);
            yield return new WaitForSeconds(1.5f);
            yield return new WaitUntil(() => pilot.DistanceTo(tanks[0]) < guidedDistance);
            yield return pilot.Press(1.6f);

            pilot.Part = 2;
            pilot.Select(tanks[1]);
            pilot.KeepInView(tanks[1], 25f, 300f); // The laser must stay on the target until the impact.
            pilot.LooksAt = tanks[1];
            yield return pilot.WaitForWeapons(LongestFlight);
        }

        /// <summary>Six trucks in a row, all selected. The pilot follows the sight of each game.</summary>
        private static IEnumerator LevelDrop(Pilot pilot)
        {
            List<Unit> row = pilot.Enemies(Ground.Truck);
            pilot.Select(row.ToArray());
            // The sight of the base game shows the time for the middle of the targets.
            yield return HoldForDrop(pilot, () => pilot.HasMod ? row[0].transform.position : pilot.Middle(row), row.Count, () => pilot.Break(-80f, 0.1f));
        }

        private static IEnumerator LaserBomb(Pilot pilot)
        {
            Unit target = pilot.Enemies(Ground.Tank)[0];
            pilot.Select(target);
            pilot.FlyLevel(target.transform.position);
            yield return HoldForDrop(pilot, () => target.transform.position, 1, () =>
            {
                // The laser must see the target until the impact. The pilot of the base game can leave.
                if (!pilot.HasMod)
                {
                    pilot.Break(-90f, 0.05f);
                    return;
                }
                pilot.Orbit(target, 2300f, true);
                pilot.LooksAt = target;
            });
        }

        /// <summary>Two vehicles, one after the other.</summary>
        private static IEnumerator LaserMissiles(Pilot pilot) => LaserMissiles(pilot, 2);

        private static IEnumerator FourVehicles(Pilot pilot)
        {
            const float launchDistance = 9800f; // The same as with the mod: there, the launch range is 10 km.
            if (pilot.HasMod) return LaserMissiles(pilot, 4);
            return All();

            IEnumerator All()
            {
                List<Unit> vehicles = pilot.Enemies(Ground.FightingVehicle);
                pilot.Select(vehicles.ToArray());
                pilot.PointAt(vehicles[0]);
                yield return new WaitUntil(() => pilot.DistanceTo(vehicles[0]) < launchDistance);
                yield return pilot.Press(0.05f);
                pilot.Break(110f, 0f);
                yield return pilot.WaitForWeapons(LongestFlight);
            }
        }

        private static IEnumerator LaserMissiles(Pilot pilot, int count)
        {
            const string locked = "LOCK", handoff = "HANDOFF";
            const float longestWait = 14f, press = 0.4f;
            List<Unit> vehicles = pilot.Enemies(Ground.FightingVehicle);
            yield return new WaitForSeconds(0.5f);
            for (int i = 0; i < count; i++)
            {
                Unit target = vehicles[i];
                pilot.Select(target);
                pilot.LooksAt = null;
                pilot.PointAt(target);
                float end = Time.time + longestWait;
                yield return new WaitForSeconds(1.5f);
                if (pilot.HasMod) yield return new WaitUntil(() => pilot.HudShows(locked) || Time.time > end);
                yield return pilot.Press(pilot.HasMod ? press : 0.05f);
                if (!pilot.HasMod) continue;
                pilot.KeepInView(target, 25f);
                yield return new WaitForSeconds(1.5f);
                pilot.LooksAt = target;
                yield return new WaitUntil(() => pilot.HudShows(handoff) || Time.time > end + longestWait);
                yield return new WaitForSeconds(0.7f);
            }
            pilot.LooksAt = null;
            pilot.Break(110f, 0f);
            yield return pilot.WaitForWeapons(LongestFlight);
        }

        /// <summary>In the base game, the pilot presses at zero. The computer of the mod needs a held trigger before that.</summary>
        private static IEnumerator HoldForDrop(Pilot pilot, Func<Vector3> target, int bombs, Action afterDrop = null)
        {
            const float early = 4f, longest = 40f;
            yield return new WaitUntil(() => pilot.TimeToDrop(target()) < (pilot.HasMod ? early : 0f));
            if (!pilot.HasMod && bombs == 1) yield return pilot.Press(0.05f);
            pilot.Trigger = pilot.Launched < bombs;
            float end = Time.time + longest;
            yield return new WaitUntil(() => pilot.Launched >= bombs || Time.time > end);
            pilot.Trigger = false;
            yield return new WaitForSeconds(0.8f);
            afterDrop?.Invoke();
            yield return pilot.WaitForWeapons(LongestFlight);
        }

        private static IEnumerator Loft(Pilot pilot)
        {
            const string pullUp = "PULL UP";
            const float angle = 30f, longest = 30f, basePullUp = 5600f; // The base game has no cue. The pilot pulls up at this distance.
            Unit target = pilot.Enemies(Ground.FightingVehicle)[0];
            pilot.Select(target);
            pilot.FlyLevel(target.transform.position);
            yield return new WaitForSeconds(1f);
            pilot.Trigger = pilot.HasMod;
            float end = Time.time + longest;
            yield return new WaitUntil(() => (pilot.HasMod ? pilot.HudShows(pullUp) : pilot.DistanceTo(target) < basePullUp) || Time.time > end);
            pilot.Climb(target, angle);
            if (!pilot.HasMod)
            {
                yield return new WaitUntil(() => pilot.TimeToDrop(target.transform.position) < 0f || Time.time > end);
                yield return pilot.Press(0.05f);
            }
            yield return new WaitUntil(() => pilot.Launched > 0 || Time.time > end);
            pilot.Trigger = false;
            yield return new WaitForSeconds(0.5f);
            pilot.Break(150f, -0.05f); // After a loft, the pilot turns away from the target.
            yield return pilot.WaitForWeapons(LongestFlight);
        }

        private static IEnumerator GlideDrop(Pilot pilot)
        {
            const float longest = 6f;
            List<Unit> vehicles = pilot.Enemies(Ground.FightingVehicle);
            yield return new WaitForSeconds(1f);
            pilot.Select(vehicles.ToArray());
            yield return new WaitForSeconds(2.5f);
            if (!pilot.HasMod) yield return pilot.Press(0.05f); // One press launches at all targets.
            pilot.Trigger = pilot.HasMod;
            float end = Time.time + longest;
            yield return new WaitUntil(() => pilot.Launched >= vehicles.Count || Time.time > end);
            pilot.Trigger = false;
            yield return new WaitForSeconds(1f);
            pilot.Break(120f, 0f);
            yield return pilot.WaitForWeapons(LongestFlight);
        }
    }
}