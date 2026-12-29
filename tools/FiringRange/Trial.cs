using System.Collections.Generic;
using System.Linq;
using NOSim.Tools;
using UnityEngine;

namespace NOSim.FiringRange
{
    /// <summary>One attack of one aircraft at one site.</summary>
    internal sealed class Trial
    {
        internal const float ArriveDistance = 60f;

        private const float PlaneHeight = 2000f, PlaneSpeed = 194f, HelicopterHeight = 300f, HelicopterSpeed = 50f;
        private const float RunIn = 5f;             // Seconds from the start to the launch distance
        private const float PressInterval = 0.5f;   // Seconds from a launch to the next press of the trigger
        private const float GiveUpDistance = 1000f; // The aircraft turns away, also if it did not launch.
        private const float Settle = 4f;            // Seconds from the last impact to the result
        private const float LongestTrial = 150f;
        private const float DatalinkInterval = 1f;
        private const float CrewSkill = 1f;
        private const float RemoveDelay = 3f;       // Seconds that a unit stays after the trial

        private const float NeighborTime = 1f, NeighborDistance = 30f;

        /// <summary>If it is off, the aircraft continues to the target after the launch.</summary>
        internal static bool TurnAway = true;

        private static int unitNumber;

        internal readonly Case Case;
        internal readonly Site Site;
        internal readonly List<Weapon> Weapons = new List<Weapon>();
        internal readonly List<Unit> TargetUnits = new List<Unit>(), DefenseUnits = new List<Unit>();

        private readonly List<Missile> bomblets = new List<Missile>();
        private readonly FactionHQ attackers, defenders;
        private readonly Unit target;
        private readonly Aircraft aircraft;
        private readonly Rails rails;
        private readonly float start;
        private readonly bool targetIsLarge;

        private GlobalPosition targetPosition;
        private float nextPress, nextDatalink, lastEvent;
        private bool turnedAway;
        private int pressed; // Weapons that the aircraft released. A weapon in a bay appears later.

        internal bool Finished { get; private set; }
        internal bool TimeOver { get; private set; }
        internal float FirstLaunch { get; private set; } = -1f;
        internal float LaunchDistance { get; private set; }
        internal float TargetDestroyedAt { get; private set; } = -1f;
        internal bool UnitsCanShoot => Case.TargetCanShoot;
        internal string StateOfAircraft
        {
            get
            {
                if (AircraftLost) return "aircraft lost";
                WeaponStation station = aircraft.weaponManager.currentWeaponStation;
                return station == null ? "no weapon" : $"{station.WeaponInfo.weaponName}, ammunition {station.Ammo}, safety {station.SafetyIsOn(aircraft)}, ready {station.Ready()}";
            }
        }
        internal bool AircraftLost => aircraft == null || aircraft.disabled;

        private static float Now => Time.timeSinceLevelLoad;

        internal sealed class Weapon
        {
            internal Missile Missile;
            internal float Launched, Ended = -1f, Closest = float.MaxValue, Last;
            internal bool Destroyed, Opened, TargetWasGone;
            internal GlobalPosition Position;
            internal string DestroyedBy;

            internal bool Done => Ended >= 0f;
            internal bool Arrived => !Destroyed && (Opened || Closest < ArriveDistance);
        }

        internal Trial(Case test, Site site, FactionHQ attackers, FactionHQ defenders)
        {
            Case = test;
            Site = site;
            this.attackers = attackers;
            this.defenders = defenders;
            start = lastEvent = Now;

            SpawnFormation(test.Target, site.Center, TargetUnits);
            SpawnFormation(test.Defense, site.Center - site.Forward * Site.DefenseDistance, DefenseUnits);
            target = TargetUnits[test.AimAt];
            targetPosition = target.GlobalPosition();
            targetIsLarge = target is Building;

            aircraft = SpawnAircraft(out Vector3 heading, out float speed);
            rails = Rails.Attach(aircraft, heading, speed);
            aircraft.onRegisterMissile += OnLaunch;
        }

        // ---- Preparation ----

        private static string NewId() => $"{FiringRangePlugin.Name} {++unitNumber}";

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

        private Aircraft SpawnAircraft(out Vector3 heading, out float speed)
        {
            Munition munition = Case.Munition;
            float height = munition.Helicopter ? HelicopterHeight : PlaneHeight;
            speed = munition.Helicopter ? HelicopterSpeed : PlaneSpeed;
            Vector3 aim = targetPosition.ToLocalPosition();
            Vector3 launch = aim - Site.Forward * GroundDistance(munition, height, speed) + Vector3.up * height;
            heading = munition.Release == Release.Dive ? (aim - launch).normalized : Site.Forward;

            AircraftDefinition definition = Armory.FindPlane(munition.Plane);
            Aircraft spawned = NetworkSceneSingleton<Spawner>.i.SpawnAircraft(null, definition.unitPrefab, Armory.Load(definition, munition.Weapon), 0.8f, default,
                (launch - heading * speed * RunIn).ToGlobalPosition(), Quaternion.LookRotation(heading), heading * speed, null, attackers, NewId(), 1f, 1f);
            Referee.Add(spawned, this);
            return spawned;
        }

        private float GroundDistance(Munition munition, float height, float speed) => munition.Release == Release.Drop
            ? speed * (Kinematics.FallTime(height, 0f) + HalfSalvo)
            : Mathf.Sqrt(munition.Distance * munition.Distance - height * height);

        /// <summary>The middle of a stick of bombs must fall on the target.</summary>
        private float HalfSalvo => (Case.Weapons - 1) * PressInterval / 2f;

        // ---- Attack ----

        internal void Step()
        {
            if (Finished) return;
            WatchTarget();
            foreach (Weapon weapon in Weapons) Watch(weapon);
            if (!AircraftLost) Fly();

            bool attackIsOver = (AircraftLost || turnedAway) && (Weapons.Count >= pressed || AircraftLost);
            if (!attackIsOver || Weapons.Any(w => !w.Done) || bomblets.Any(b => b != null && !b.disabled)) lastEvent = Now;
            TimeOver = Now - start > LongestTrial;
            Finished = TimeOver || Now - lastEvent > Settle;
        }

        private void WatchTarget()
        {
            if (target != null && !target.disabled) targetPosition = target.GlobalPosition();
            else if (TargetDestroyedAt < 0f) TargetDestroyedAt = Now;
        }

        private void Watch(Weapon weapon)
        {
            if (weapon.Done) return;
            if (weapon.Missile != null)
            {
                weapon.Last = Vector3.Distance(weapon.Missile.transform.position, targetPosition.ToLocalPosition()) - (targetIsLarge && target != null ? target.maxRadius : 0f);
                weapon.Closest = Mathf.Min(weapon.Closest, weapon.Last);
                weapon.Position = weapon.Missile.GlobalPosition();
                if (!weapon.Missile.disabled) return;
            }
            weapon.Ended = Now;
            weapon.TargetWasGone = TargetDestroyedAt >= 0f && TargetDestroyedAt < Now;
        }

        private void Fly()
        {
            if (Now >= nextDatalink)
            {
                nextDatalink = Now + DatalinkInterval;
                foreach (Unit unit in TargetUnits.Concat(DefenseUnits))
                    if (unit != null && !unit.disabled) attackers.RpcUpdateTrackingInfo(unit.persistentID);
                Armory.RetractGear(aircraft);
            }
            if (turnedAway) return;
            Vector3 toTarget = targetPosition.ToLocalPosition() - aircraft.transform.position;
            bool allLaunched = pressed >= Case.Weapons;
            if (allLaunched || TargetDestroyedAt >= 0f || new Vector2(toTarget.x, toTarget.z).magnitude < GiveUpDistance)
            {
                turnedAway = true;
                if (Case.Munition.Helicopter) rails.Hover();
                else if (TurnAway) rails.Heading = Site.Right;
                return;
            }
            if (aircraft.weaponManager.GetTargetList().Count == 0)
            {
                Armory.SelectWeapon(aircraft, Case.Munition.Weapon);
                aircraft.weaponManager.AddTargetList(target);
            }
            if (Now >= nextPress && InLaunchZone(toTarget)) Press();
        }

        private void Press()
        {
            int before = aircraft.weaponManager.currentWeaponStation.Ammo;
            aircraft.weaponManager.Fire();
            if (aircraft.weaponManager.currentWeaponStation.Ammo >= before) return; // With the mod, the pilot must hold the trigger.
            pressed++;
            nextPress = Now + PressInterval;
        }

        private bool InLaunchZone(Vector3 toTarget)
        {
            if (Case.Munition.Release != Release.Drop) return toTarget.magnitude <= Case.Munition.Distance;
            Vector3 velocity = aircraft.rb.linearVelocity;
            float flight = new Vector2(toTarget.x, toTarget.z).magnitude / new Vector2(velocity.x, velocity.z).magnitude;
            return flight <= Kinematics.FallTime(-toTarget.y, velocity.y) + HalfSalvo;
        }

        private void OnLaunch(Missile missile)
        {
            Weapon weapon = new Weapon { Missile = missile, Launched = Now };
            Weapons.Add(weapon);
            if (FirstLaunch < 0f)
            {
                FirstLaunch = Now;
                LaunchDistance = Vector3.Distance(aircraft.transform.position, targetPosition.ToLocalPosition());
            }
            missile.onRegisterMissile += bomblet =>
            {
                weapon.Opened = true;
                bomblets.Add(bomblet);
            };
        }

        /// <summary>The referee calls this when damage destroys a weapon. "Source" is null if the weapon broke without a shooter.</summary>
        internal void WeaponDestroyed(Missile missile, string source)
        {
            Weapon weapon = Weapons.Find(w => w.Missile == missile);
            if (weapon == null || weapon.Opened) return;
            weapon.Destroyed = true;
            weapon.DestroyedBy = source;
        }

        /// <summary>Weapons from one bay fly side by side. If a defense destroys one of them, the other one can hit its wreck.</summary>
        internal bool LostWithNeighbor(Weapon weapon) => weapon.Done && !weapon.Destroyed && !weapon.Arrived && Weapons.Any(other => other.Destroyed
            && Mathf.Abs(other.Ended - weapon.Ended) < NeighborTime && FastMath.InRange(other.Position, weapon.Position, NeighborDistance));

        // ---- End ----

        internal void Remove()
        {
            List<Unit> units = TargetUnits.Concat(DefenseUnits).Concat(bomblets).Concat(Weapons.Select(w => (Unit)w.Missile)).ToList();
            units.Add(aircraft);
            foreach (Unit unit in units)
            {
                if (unit is null) continue;
                Referee.Remove(unit);
                if (unit == null) continue;
                if (!unit.disabled) unit.DisableUnit();
                Object.Destroy(unit.gameObject, RemoveDelay);
            }
        }
    }
}
