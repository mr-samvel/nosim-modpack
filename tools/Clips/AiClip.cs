using System.Linq;
using NOSim.Playground;
using NOSim.Tools;
using UnityEngine;
using Plane = NOSim.Playground.Plane;

namespace NOSim.Clips
{
    /// <summary>A clip of two AI pilots in the same battle. They have the same aircraft, the same start and the same targets, but they are different persons.</summary>
    internal sealed class AiClip
    {
        internal const string Prefix = "ai-";
        private const float Field = -1100f, Between = 450f; // Meters to the right of the target area: open fields. And from the center to each pilot

        internal string Name { get; private set; }
        internal Scenario Scenario { get; private set; }

        private static readonly AiClip[] all =
        {
            Make("ai-helicopters", Planes.Chicane, new[] { Arms.Cannon30, Arms.Agr18, Arms.IrmS1 }, 5500f, 150f, 50f, false),
            Make("ai-helicopters-defended", Planes.Chicane, new[] { Arms.Cannon30, Arms.Agr18, Arms.IrmS1 }, 5500f, 150f, 50f, true),
            Make("ai-airplanes", Planes.Compass, new[] { Arms.Cannon25, Arms.Agr18, Arms.MmrS3 }, 9000f, 1200f, 200f, false),
            Make("ai-airplanes-defended", Planes.Compass, new[] { Arms.Cannon25, Arms.Agr18, Arms.MmrS3 }, 10000f, 900f, 200f, true)
        };

        internal static AiClip Find(string name) => all.First(c => c.Name == name);

        private static AiClip Make(string name, string type, string[] weapons, float distance, float height, float speed, bool defended)
        {
            float[] sides = { Field - Between, Field + Between };
            Plane Pilot(float side) => new Plane { Type = type, Weapons = weapons, Distance = distance, Height = height, Speed = speed, Side = side };
            Group trucks = new Group { Unit = Ground.Truck, Count = 9, Spacing = 38f, Right = Field };
            Group gun = new Group { Unit = Ground.AntiAirGun, Right = Field + 90f, Forward = 130f };
            return new AiClip
            {
                Name = name,
                Scenario = new Scenario
                {
                    Title = name, Steps = new string[0],
                    Player = new Plane { Type = Planes.Compass, Weapons = new[] { Arms.Cannon25, Arms.Agr18, Arms.MmrS3 }, Distance = 14000f, Height = 3500f, Speed = 200f, Side = 9000f }, // Far from the battle
                    Others = sides.Select(Pilot).ToArray(),
                    Groups = defended ? new[] { trucks, gun } : new[] { trucks }
                }
            };
        }
    }
}
