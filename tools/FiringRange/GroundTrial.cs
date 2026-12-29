using System.Collections.Generic;
using NOSim.Tools;
using UnityEngine;

namespace NOSim.FiringRange
{
    /// <summary>An attack on units on the ground.</summary>
    internal sealed class GroundTrial : Trial
    {
        private const float PlaneHeight = 2000f, PlaneSpeed = 194f, HelicopterHeight = 300f, HelicopterSpeed = 50f;
        private const float GiveUpDistance = 1000f; // The aircraft turns away, also if it did not launch.
        private const float CrewSkill = 1f;

        private readonly GroundCase test;
        private readonly FactionHQ defenders;
        private readonly bool targetIsLarge;

        protected override float ArriveDistance => 60f;
        protected override float Settle => 4f;
        internal override bool UnitsCanShoot => test.TargetCanShoot;

        internal GroundTrial(GroundCase test, Site site, FactionHQ attackers, FactionHQ defenders) : base(test, site, attackers)
        {
            this.test = test;
            this.defenders = defenders;
            SpawnFormation(test.Target, site.Center, TargetUnits);
            SpawnFormation(test.Defense, site.Center - site.Forward * Site.DefenseDistance, DefenseUnits);
            Unit target = TargetUnits[test.AimAt];
            targetIsLarge = target is Building;

            Munition munition = test.Munition;
            float height = munition.Helicopter ? HelicopterHeight : PlaneHeight, speed = munition.Helicopter ? HelicopterSpeed : PlaneSpeed;
            Vector3 aim = target.transform.position;
            Vector3 launch = aim - site.Forward * GroundDistance(munition, height, speed) + Vector3.up * height;
            Begin(target, launch, munition.Release == Release.Dive ? (aim - launch).normalized : site.Forward, speed);
        }

        private void SpawnFormation(Formation formation, Vector3 middle, List<Unit> units)
        {
            for (int i = 0; i < formation.Units.Length; i++)
            {
                UnitDefinition definition = Armory.FindGroundUnit(formation.Units[i]);
                Vector3 place = Land.GroundAt(middle + Site.Right * ((i - (formation.Units.Length - 1) / 2f) * Site.Spacing));
                Quaternion rotation = Quaternion.LookRotation(-Site.Forward);
                Spawner spawner = NetworkSceneSingleton<Spawner>.i;
                Unit unit = definition is BuildingDefinition
                    ? (Unit)spawner.SpawnBuilding(definition.unitPrefab, place.ToGlobalPosition(), rotation, defenders, null, NewId(), false, null)
                    : spawner.SpawnVehicle(definition.unitPrefab, (place + Vector3.up).ToGlobalPosition(), rotation, Vector3.zero, defenders, NewId(), CrewSkill, true, null);
                units.Add(unit);
                Referee.Add(unit, this);
            }
        }

        private float GroundDistance(Munition munition, float height, float speed) => munition.Release == Release.Drop
            ? speed * (Kinematics.FallTime(height, 0f) + HalfSalvo)
            : Mathf.Sqrt(munition.Distance * munition.Distance - height * height);

        /// <summary>The middle of a stick of bombs must fall on the target.</summary>
        private float HalfSalvo => (test.Weapons - 1) * PressInterval / 2f;

        protected override bool InLaunchZone(Vector3 toTarget)
        {
            if (test.Munition.Release != Release.Drop) return toTarget.magnitude <= test.Munition.Distance;
            Vector3 velocity = Shooter.rb.linearVelocity;
            return Flat(toTarget) / Flat(velocity) <= Kinematics.FallTime(-toTarget.y, velocity.y) + HalfSalvo;
        }

        protected override bool MustGiveUp(Vector3 toTarget) => Flat(toTarget) < GiveUpDistance;

        protected override float SizeOfTarget => targetIsLarge && Target != null ? Target.maxRadius : 0f;

        private static float Flat(Vector3 vector) => new Vector2(vector.x, vector.z).magnitude;
    }
}