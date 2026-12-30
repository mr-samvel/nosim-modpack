using System;
using System.Collections.Generic;
using System.Linq;
using NOSim.Tools;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NOSim.FiringRange
{
    /// <summary>An attack on units on the ground or on ships.</summary>
    internal sealed class GroundTrial : Trial
    {
        private const float PlaneHeight = 2000f, PlaneSpeed = 194f, HelicopterHeight = 300f, HelicopterSpeed = 50f;
        private const float StandoffHeight = 4000f, StandoffSpeed = 250f;
        private const float DropHeight = 1f, ShipSpacing = 400f, CleanRadius = 1500f;
        private const float GiveUpDistance = 1000f; // The aircraft turns away, also if it did not launch.
        private const float CrewSkill = 1f;
        private const float RippleDive = 15f * Mathf.Deg2Rad;

        private readonly GroundCase test;
        private readonly FactionHQ defenders;
        private readonly bool targetIsLarge;
        private readonly ImpactSight sight; // Only for a ripple with the mod

        protected override float ArriveDistance => 60f;
        protected override float Settle => test.Target.AtSea ? 30f : 4f; // A ship needs time to sink.
        protected override float LongestTrial => test.Munition.Standoff ? 400f : base.LongestTrial;
        internal override IEnumerable<object> ExtraValues => test.Munition.Standoff ? new object[] { DamageOf(Target) } : base.ExtraValues;
        internal override bool UnitsCanShoot => test.TargetCanShoot;

        internal GroundTrial(GroundCase test, Site site, FactionHQ attackers, FactionHQ defenders) : base(test, site, attackers)
        {
            this.test = test;
            this.defenders = defenders;
            PutOutFires();
            SpawnFormation(test.Target, site.Center, TargetUnits);
            SpawnFormation(test.Defense, site.Center - site.Forward * Site.DefenseDistance, DefenseUnits);
            Unit target = TargetUnits[test.AimAt];
            targetIsLarge = target is Building || target is Ship;

            Munition munition = test.Munition;
            float height = munition.Standoff ? StandoffHeight : munition.Helicopter ? HelicopterHeight : PlaneHeight;
            if (munition.Release == Release.Ripple)
            {
                height = munition.Distance * Mathf.Sin(RippleDive);
                sight = ImpactSight.TryCreate();
            }
            float speed = munition.Standoff ? StandoffSpeed : munition.Helicopter ? HelicopterSpeed : PlaneSpeed;
            Vector3 aim = target.transform.position;
            Vector3 launch = aim - site.Forward * GroundDistance(munition, height, speed) + Vector3.up * height;
            Begin(target, launch, munition.Release == Release.Dive || HoldsTrigger ? (aim - launch).normalized : site.Forward, speed);
        }

        private void SpawnFormation(Formation formation, Vector3 middle, List<Unit> units)
        {
            int inRow = formation.Units.Length / formation.Rows;
            float spacing = formation.AtSea ? ShipSpacing : formation.Spacing;
            for (int i = 0; i < formation.Units.Length; i++)
            {
                float side = (i % inRow - (inRow - 1) / 2f) * spacing, ahead = (i / inRow - (formation.Rows - 1) / 2f) * spacing;
                Unit unit = Spawn(Armory.FindSurfaceUnit(formation.Units[i]), middle + Site.Right * side + Site.Forward * ahead, Quaternion.LookRotation(-Site.Forward));
                units.Add(unit);
                WatchDefender(unit);
                Referee.Add(unit, this);
            }
        }

        private Unit Spawn(UnitDefinition definition, Vector3 position, Quaternion rotation)
        {
            Spawner spawner = NetworkSceneSingleton<Spawner>.i;
            GlobalPosition place = (definition is ShipDefinition ? position : Land.GroundAt(position)).ToGlobalPosition();
            switch (definition)
            {
                case BuildingDefinition _:
                    return spawner.SpawnBuilding(definition.unitPrefab, place, rotation, defenders, null, NewId(), false, null);
                case ShipDefinition _:
                    place.y = definition.spawnOffset.y;
                    Ship ship = spawner.SpawnShip(definition.unitPrefab, place, rotation, defenders, NewId(), CrewSkill, true);
                    // The physics do not know the new position yet. Without this, the ship goes back to the height of its prefab.
                    ship.rb.position = ship.transform.position;
                    ship.rb.rotation = ship.transform.rotation;
                    Physics.SyncTransforms();
                    return ship;
                default:
                    place.y += DropHeight;
                    return spawner.SpawnVehicle(definition.unitPrefab, place, rotation, Vector3.zero, defenders, NewId(), CrewSkill, true, null);
            }
        }

        /// <summary>The wrecks of the previous trial can burn for a long time. The fire can destroy the subsequent target.</summary>
        private void PutOutFires()
        {
            RemoveRuins();
            foreach (DamageParticles fire in Object.FindObjectsByType<DamageParticles>(FindObjectsSortMode.None))
                if (Vector3.Distance(fire.transform.position, Site.Center) < CleanRadius) Object.Destroy(fire.gameObject);
        }

        /// <summary>The ruins of a building stay after the building is removed. They protect the subsequent target.</summary>
        private void RemoveRuins()
        {
            const float radius = 200f;
            const string made = "(Clone)"; // The name of all objects that the game made after the start
            HashSet<GameObject> ruins = new HashSet<GameObject>();
            foreach (Collider part in Physics.OverlapSphere(Site.Center, radius))
            {
                Transform top = part.transform;
                while (top.parent != null && top.parent != Datum.origin) top = top.parent;
                if (part.GetComponentInParent<Unit>() == null && part.sharedMaterial != GameAssets.i.terrainMaterial && top.name.EndsWith(made)) ruins.Add(top.gameObject);
            }
            foreach (GameObject ruin in ruins)
            {
                ruin.SetActive(false);
                Object.Destroy(ruin);
            }
            Physics.SyncTransforms();
        }

        /// <summary>The part of the structure that the unit lost, in percent.</summary>
        private static float DamageOf(Unit unit)
        {
            const float whole = 100f;
            if (unit == null) return whole;
            return unit.partLookup.Average(part => part == null || part.IsDetached() ? whole : whole - Mathf.Clamp(part.hitPoints, 0f, whole));
        }
        private float GroundDistance(Munition munition, float height, float speed) => munition.Release == Release.Drop
            ? speed * (Kinematics.FallTime(height, 0f) + HalfSalvo)
            : Mathf.Sqrt(munition.Distance * munition.Distance - height * height);

        /// <summary>The middle of a stick of bombs must fall on the target.</summary>
        private float HalfSalvo => HasDropComputer ? PressEarly : (test.Weapons - 1) * PressInterval / 2f;

        protected override bool InLaunchZone(Vector3 toTarget)
        {
            if (test.Munition.Release != Release.Drop) return toTarget.magnitude <= test.Munition.Distance;
            Vector3 velocity = Shooter.rb.linearVelocity;
            return Flat(toTarget) / Flat(velocity) <= Kinematics.FallTime(-toTarget.y, velocity.y) + HalfSalvo;
        }

        private const string BombsModule = "NOSim.Bombs";
        private const float PressEarly = 2f; // Seconds. The AI pilots of the game press the trigger before the correct moment.
        private static readonly bool hasBombsModule = AppDomain.CurrentDomain.GetAssemblies().Any(assembly => assembly.GetName().Name == BombsModule);

        protected override bool HasDropComputer => hasBombsModule && Munition.Bombs.Contains(test.Munition);

        protected override bool HoldsTrigger => test.Munition.Release == Release.Ripple;

        /// <summary>An unguided ripple has no selected target. In the original game, the pilot selects the full group for the laser.</summary>
        protected override IEnumerable<Unit> TargetsToSelect => !HoldsTrigger ? base.TargetsToSelect
            : sight != null ? Enumerable.Empty<Unit>() : TargetUnits.Where(unit => unit != null && !unit.disabled);

        protected override Vector3? HeadingFor(Vector3 toTarget) => !HoldsTrigger ? (Vector3?)null : sight != null ? sight.HeadingTo(Shooter, toTarget) : toTarget;

        protected override bool MustGiveUp(Vector3 toTarget) => Flat(toTarget) < GiveUpDistance;

        protected override float SizeOfTarget => targetIsLarge && Target != null ? Target.maxRadius : 0f;

        private static float Flat(Vector3 vector) => new Vector2(vector.x, vector.z).magnitude;
    }
}