using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using NOSim.Tools;
using UnityEngine;

namespace NOSim.FiringRange
{
    /// <summary>One attack of one aircraft at one site.</summary>
    internal abstract class Trial
    {
        protected const float RunIn = 5f;             // Seconds from the start to the launch distance
        protected const float PressInterval = 0.5f;   // Seconds from a launch to the next press of the trigger
        private const float DatalinkInterval = 1f;
        private const float Fuel = 0.8f;
        private const float RemoveDelay = 3f;       // Seconds that a unit stays after the trial

        private const string DamageField = "damageCredit"; // The game keeps it private.
        private const float NeighborTime = 1f, NeighborDistance = 30f;

        /// <summary>If it is off, the aircraft continues to the target after the launch.</summary>
        internal static bool TurnAway = true;

        private static int unitNumber;

        internal readonly Case Case;
        internal readonly Site Site;
        internal readonly List<Weapon> Weapons = new List<Weapon>();
        internal readonly List<Unit> TargetUnits = new List<Unit>(), DefenseUnits = new List<Unit>();

        /// <summary>The missiles that the defenses launched.</summary>
        internal readonly List<Missile> Interceptors = new List<Missile>();

        private readonly List<Missile> bomblets = new List<Missile>();
        private readonly FactionHQ attackers;
        private readonly float start;

        private Aircraft aircraft;
        private Rails rails;
        private GlobalPosition targetPosition;
        private float nextPress, nextDatalink, lastEvent;
        private bool turnedAway;
        private int ammoAtStart = -1;
        private int pressed; // Weapons that the aircraft released. A weapon in a bay appears later.

        internal bool Finished { get; private set; }
        internal bool TimeOver { get; private set; }
        internal float FirstLaunch { get; private set; } = -1f;
        internal float LaunchDistance { get; private set; }
        internal float TargetDestroyedAt { get; private set; } = -1f;
        internal abstract bool UnitsCanShoot { get; }

        /// <summary>A weapon that comes nearer than this arrives. Meters.</summary>
        protected abstract float ArriveDistance { get; }

        /// <summary>Seconds from the last impact to the result.</summary>
        protected abstract float Settle { get; }

        /// <summary>Seconds. A trial that is longer stops without a result for the weapons in flight.</summary>
        protected virtual float LongestTrial => 150f;

        /// <summary>The values for the columns that only some parts of the test plan have. The case gives the names.</summary>
        internal virtual IEnumerable<object> ExtraValues => Enumerable.Empty<object>();

        protected Unit Target { get; private set; }
        protected Aircraft Shooter => aircraft;
        protected virtual float SizeOfTarget => 0f;
        protected virtual bool TargetIsDown => Target == null || Target.disabled;

        protected abstract bool InLaunchZone(Vector3 toTarget);
        protected virtual bool MustGiveUp(Vector3 toTarget) => false;

        /// <summary>The pilot holds the trigger and does not stop when the first target is destroyed.</summary>
        protected virtual bool HoldsTrigger => false;
        protected virtual IEnumerable<Unit> TargetsToSelect => new[] { Target };

        /// <summary>The new direction of the nose, or null if the aircraft continues on its path.</summary>
        protected virtual Vector3? HeadingFor(Vector3 toTarget) => null;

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

        protected static float Now => Time.timeSinceLevelLoad;

        internal sealed class Weapon
        {
            internal Missile Missile;
            internal float NextTrace;
            internal float Launched, Ended = -1f, Closest = float.MaxValue;
            internal bool Destroyed, Opened, TargetWasGone, CameNear;
            internal Vector3? ToTarget;
            internal GlobalPosition Position;
            internal string DestroyedBy;

            internal bool Done => Ended >= 0f;
            internal bool Arrived => !Destroyed && (Opened || CameNear);
        }

        protected Trial(Case test, Site site, FactionHQ attackers)
        {
            Case = test;
            Site = site;
            this.attackers = attackers;
            start = lastEvent = Now;
        }

        // ---- Preparation ----

        protected static string NewId() => $"{FiringRangePlugin.Name} {++unitNumber}";

        /// <summary>Starts the attack. The aircraft arrives at the launch position after the run-in.</summary>
        protected void Begin(Unit target, Vector3 launchPosition, Vector3 heading, float speed)
        {
            Target = target;
            targetPosition = target.GlobalPosition();
            aircraft = SpawnAircraft(Case.Munition.Plane, attackers, launchPosition - heading * speed * RunIn, heading, speed, Case.Munition.Weapon);
            rails = Rails.Attach(aircraft, heading, speed);
            aircraft.onRegisterMissile += OnLaunch;
        }

        protected Aircraft SpawnAircraft(string code, FactionHQ side, Vector3 position, Vector3 heading, float speed, params string[] weapons)
        {
            AircraftDefinition definition = Armory.FindPlane(code);
            Aircraft spawned = NetworkSceneSingleton<Spawner>.i.SpawnAircraft(null, definition.unitPrefab, Armory.Load(definition, weapons), Fuel, default,
                position.ToGlobalPosition(), Quaternion.LookRotation(heading), heading * speed, null, side, NewId(), 1f, 1f);
            Referee.Add(spawned, this);
            return spawned;
        }
        // ---- Attack ----

        internal virtual void Step()
        {
            if (Finished) return;
            WatchTarget();
            foreach (Weapon weapon in Weapons) Watch(weapon);
            ReportTargets();
            if (!AircraftLost) Fly();

            bool attackIsOver = (AircraftLost || turnedAway) && (Weapons.Count >= pressed || AircraftLost);
            if (!attackIsOver || Weapons.Any(w => !w.Done) || bomblets.Any(b => b != null && !b.disabled)) lastEvent = Now;
            TimeOver = Now - start > LongestTrial;
            Finished = TimeOver || Now - lastEvent > Settle;
        }

        private void WatchTarget()
        {
            if (Target != null && !Target.disabled) targetPosition = Target.GlobalPosition();
            if (!TargetIsDown || TargetDestroyedAt >= 0f) return;
            TargetDestroyedAt = Now;
            if (!Weapons.Any(w => w.Arrived)) UnexpectedEnd = StateOfTarget();
        }

        /// <summary>If the target is destroyed before a weapon arrives, this tells why. The cause can be a fault of the test.</summary>
        internal string UnexpectedEnd { get; private set; }

        private string StateOfTarget()
        {
            if (Target == null) return "the target does not exist";
            Dictionary<PersistentID, float> damage = Traverse.Create(Target).Field<Dictionary<PersistentID, float>>(DamageField).Value ?? new Dictionary<PersistentID, float>();
            IEnumerable<string> sources = damage.Select(d => $"{(UnitRegistry.TryGetPersistentUnit(d.Key, out PersistentUnit unit) ? unit.definition.unitName : "unknown")} {d.Value:0}");
            return $"{Now - start:0} s after the start, height {Target.GlobalPosition().y:0.0}, upright {Target.transform.up.y:0.00}, damage by [{string.Join("; ", sources)}]";
        }

        private void Watch(Weapon weapon)
        {
            if (weapon.Done) return;
            if (weapon.Missile != null)
            {
                Vector3 toTarget = targetPosition.ToLocalPosition() - weapon.Missile.transform.position;
                weapon.Closest = Mathf.Min(weapon.Closest, NearestOnPath(weapon.ToTarget ?? toTarget, toTarget) - SizeOfTarget);
                weapon.CameNear = weapon.Closest < ArriveDistance;
                weapon.ToTarget = toTarget;
                weapon.Position = weapon.Missile.GlobalPosition();
                Trace.Write(this, weapon, Target);
                if (!weapon.Missile.disabled) return;
            }
            weapon.Ended = Now;
            weapon.TargetWasGone = TargetDestroyedAt >= 0f && TargetDestroyedAt < Now;
        }

        /// <summary>A fast weapon can pass the target between two pictures.</summary>
        private static float NearestOnPath(Vector3 before, Vector3 now)
        {
            Vector3 path = now - before;
            float part = path.sqrMagnitude > 0f ? Mathf.Clamp01(-Vector3.Dot(before, path) / path.sqrMagnitude) : 0f;
            return (before + path * part).magnitude;
        }

        /// <summary>Does the work of a scout: the attackers always know the positions.</summary>
        private void ReportTargets()
        {
            if (Now < nextDatalink) return;
            nextDatalink = Now + DatalinkInterval;
            foreach (Unit unit in TargetUnits.Concat(DefenseUnits))
                if (unit != null && !unit.disabled) attackers.RpcUpdateTrackingInfo(unit.persistentID);
            if (!AircraftLost) Armory.RetractGear(aircraft);
        }

        private void Fly()
        {
            if (turnedAway) return;
            Vector3 toTarget = targetPosition.ToLocalPosition() - aircraft.transform.position;
            bool allLaunched = pressed >= Case.Weapons;
            if (allLaunched && HoldsTrigger && Weapons.Count < pressed) return; // The last rocket is still on its rail.
            if (allLaunched || (TargetDestroyedAt >= 0f && !HoldsTrigger) || MustGiveUp(toTarget))
            {
                turnedAway = true;
                if (Case.Munition.Helicopter) rails.Hover();
                else if (TurnAway) rails.Heading = Site.Right;
                return;
            }
            if (aircraft.weaponManager.GetTargetList().Count == 0)
            {
                Armory.SelectWeapon(aircraft, Case.Munition.Weapon);
                foreach (Unit unit in TargetsToSelect.ToList()) aircraft.weaponManager.AddTargetList(unit);
                if (ammoAtStart < 0) ammoAtStart = aircraft.weaponManager.currentWeaponStation.Ammo; // A ripple has no selected target, and comes here in each step.
                // The AI pilots of the game also put a target into the list one time for each bomb.
                if (HasDropComputer) aircraft.weaponManager.GetTargetList().AddRange(Enumerable.Repeat(Target, Case.Weapons - 1));
            }
            CountLaunches();
            rails.Heading = HeadingFor(toTarget) ?? rails.Heading;
            if (Now >= nextPress && InLaunchZone(toTarget)) Press();
        }

        private void Press()
        {
            aircraft.weaponManager.Fire(); // With the mod, the pilot must hold the trigger, and a bomb can fall some time after the press.
            CountLaunches();
        }

        private void CountLaunches()
        {
            int launched = ammoAtStart - aircraft.weaponManager.currentWeaponStation.Ammo;
            if (launched <= pressed) return;
            pressed = launched;
            nextPress = HoldsTrigger ? Now : Now + PressInterval;
        }

        /// <summary>The Bombs module drops the bombs at the correct moment.</summary>
        protected virtual bool HasDropComputer => false;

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

        internal bool IsFarFromTarget(Missile missile)
        {
            Weapon weapon = Weapons.Find(w => w.Missile == missile);
            return weapon != null && !weapon.CameNear;
        }

        /// <summary>The trial must know the missiles that this unit launches.</summary>
        protected void WatchDefender(Unit unit) => unit.onRegisterMissile += Interceptors.Add;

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
