using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace NOSim.Core
{
    /// <summary>Lock, trigger and laser of one aircraft. The player and the AI use the same code.</summary>
    public class SimAircraft : MonoBehaviour
    {
        private const float CheckInterval = 0.1f;
        private const float LockGrace = 0.4f; // CORE-4
        private const float LaserInterval = 0.25f;
        private const float RefusedTime = 0.5f;
        private const float FarAimpoint = 50000f; // The game uses the same distance for a launch without a target.

        private static readonly AccessTools.FieldRef<WeaponStation, int> weaponIndex = AccessTools.FieldRefAccess<WeaponStation, int>(nameof(weaponIndex));
        private static readonly FieldInfo onStationFiring = AccessTools.Field(typeof(WeaponManager), nameof(WeaponManager.OnStationFiring));

        public Aircraft Aircraft { get; private set; }

        /// <summary>The list that the laser designator of the game reads. It has one target at most (CORE-11).</summary>
        internal readonly List<Unit> LaserList = new List<Unit>(1);
        private readonly List<ILaserUser> laserUsers = new List<ILaserUser>();

        private int preparedStations;
        private WeaponStation lockStation;
        private Unit lockTarget;
        private float lastCheck = -1000f, conditionsSince = -1f, lastGood = -1000f;
        private float lockChance; // 0 gives the shortest lock time, and 1 gives the longest one.

        private bool triggerHeld, launchedThisPress;
        private float holdStart, lastLaunch = -1000f, lastRefused = -1000f, lastLaserNote = -1000f;

        private Missile rangeMissile;
        private Unit rangeTarget;
        private float rangeTime = -1000f, kinematicRange;

        private bool sentAny;
        private Unit lastSentTarget;
        private WeaponStation lastSentStation;

        public bool Locked { get; private set; }
        private bool conditionsSatisfied;
        /// <summary>The weapon can guide itself to the target. For a weapon with a lock, this is the lock.</summary>
        public bool Ready => Locked || conditionsSatisfied;
        public Unit LockTarget => lockTarget;
        public LaunchCue Cue { get; private set; } = LaunchCue.None;
        public bool RecentlyRefused => Time.timeSinceLevelLoad - lastRefused < RefusedTime;
        public bool IsLocal => GameManager.IsLocalAircraft(Aircraft);

        public static SimAircraft Get(Aircraft aircraft)
        {
            if (aircraft.TryGetComponent(out SimAircraft sim)) return sim;
            sim = aircraft.gameObject.AddComponent<SimAircraft>();
            sim.Aircraft = aircraft;
            return sim;
        }

        private void Update()
        {
            if (Aircraft == null || Aircraft.disabled || Aircraft.weaponManager == null) return;
            PrepareWeapons();
            UpdateLaser();
            if (!IsLocal) return;

            if (triggerHeld && (GameManager.playerInput == null || !GameManager.playerInput.GetButton(InputActions.Fire))) triggerHeld = false;
            List<Unit> targets = Aircraft.weaponManager.GetTargetList();
            UpdateLock(targets.Count > 0 ? targets[0] : null);
            if (Time.timeSinceLevelLoad - lastLaserNote > LaserInterval)
            {
                lastLaserNote = Time.timeSinceLevelLoad;
                Sensors.NoteOwn(Aircraft, LasedTarget);
            }
        }

        /// <summary>The modules can change weapon data. This must occur before an AI pilot compares its weapons.</summary>
        private void PrepareWeapons()
        {
            if (preparedStations == Aircraft.weaponStations.Count) return;
            preparedStations = Aircraft.weaponStations.Count;
            foreach (WeaponStation station in Aircraft.weaponStations) Weapons.Get(station);
        }

        // ---- Laser ----

        /// <summary>The target that the laser of this aircraft is on now, or null.</summary>
        public Unit LasedTarget
        {
            get
            {
                LaserDesignator laser = Aircraft.GetLaserDesignator();
                if (laser == null) return null;
                List<Unit> lased = laser.GetLasedTargets();
                return lased != null && lased.Count > 0 ? lased[0] : null;
            }
        }

        public void AddLaserUser(ILaserUser user) => laserUsers.Add(user);

        /// <summary>The target of a missile in flight that needs the laser, or null.</summary>
        public Unit SupportedTarget
        {
            get
            {
                for (int i = laserUsers.Count - 1; i >= 0; i--)
                {
                    Unit target = laserUsers[i].LaserTarget;
                    if (target != null && !target.disabled) return target;
                    laserUsers.RemoveAt(i);
                }
                return null;
            }
        }

        private void UpdateLaser()
        {
            // CORE-19: the laser of an AI pilot stays on the target of its missile.
            Unit target = IsLocal ? null : SupportedTarget;
            if (target == null)
            {
                foreach (Unit unit in Aircraft.weaponManager.GetTargetList())
                {
                    if (unit == null || unit.disabled || unit.NetworkHQ == Aircraft.NetworkHQ) continue; // A neutral unit has no HQ.
                    target = unit;
                    break;
                }
            }
            if (LaserList.Count == 1 && LaserList[0] == target) return;
            LaserList.Clear();
            if (target != null) LaserList.Add(target);
        }

        // ---- Lock ----

        public void UpdateLock(Unit target)
        {
            WeaponStation station = Aircraft.weaponManager.currentWeaponStation;
            float now = Time.timeSinceLevelLoad;
            if (station != lockStation || target != lockTarget)
            {
                lockStation = station;
                lockTarget = target;
                ResetLock();
            }
            else if (now - lastCheck < CheckInterval) return;
            lastCheck = now;

            WeaponRules rules = Weapons.Get(station);
            if (rules == null)
            {
                ResetLock();
                Cue = LaunchCue.None;
                return;
            }

            LockCheck check;
            if (target == null || target.disabled) check = LockCheck.No(rules.NoTargetCue);
            else if (target.NetworkHQ == Aircraft.NetworkHQ) check = LockCheck.No(LaunchCue.Friendly);
            else check = rules.Check(this, station, target);

            if (!rules.HasLock)
            {
                conditionsSatisfied = check.Ok;
                Cue = check.Ok ? rules.ReadyCue : check.Reason;
                return;
            }
            if (check.Ok)
            {
                lastGood = now;
                if (conditionsSince < 0f)
                {
                    conditionsSince = now;
                    lockChance = UnityEngine.Random.value;
                }
                if (now - conditionsSince >= Mathf.Lerp(check.ShortestTime, check.LongestTime, lockChance) && !Locked)
                {
                    Locked = true;
                    if (IsLocal) Sounds.Play(SoundCue.Lock);
                }
                Cue = Locked ? LaunchCue.Lock : LaunchCue.Locking;
            }
            else if (now - lastGood > LockGrace)
            {
                bool targetGone = target == null || target.disabled;
                if (Locked && !targetGone && IsLocal) Sounds.Play(SoundCue.LockLost);
                ResetLock();
                Cue = check.Reason;
            }
        }

        private void ResetLock()
        {
            Locked = conditionsSatisfied = false;
            conditionsSince = -1f;
            lastGood = -1000f;
        }

        /// <summary>The range of the missile from its energy, as the HUD of the game calculates it.</summary>
        public float KinematicRange(WeaponStation station, Unit target, GlobalPosition knownPosition)
        {
            GameObject prefab = station.WeaponInfo.weaponPrefab;
            Missile missile = prefab != null ? prefab.GetComponent<Missile>() : null;
            if (missile == null) return float.MaxValue;
            float now = Time.timeSinceLevelLoad;
            if (missile != rangeMissile || target != rangeTarget || now - rangeTime > 1f)
            {
                rangeMissile = missile;
                rangeTarget = target;
                rangeTime = now;
                GlobalPosition own = Aircraft.GlobalPosition();
                kinematicRange = missile.CalcRange(Aircraft.speed, own.y, knownPosition.y, FastMath.Distance(own, knownPosition), target.speed, out _);
            }
            return kinematicRange;
        }

        // ---- Trigger ----

        /// <summary>Returns true if the module rules used this press, and false if the original game must do the launch.</summary>
        internal bool Fire()
        {
            WeaponManager manager = Aircraft.weaponManager;
            WeaponStation station = manager.currentWeaponStation;
            WeaponRules rules = Weapons.Get(station);
            if (rules == null || station.SafetyIsOn(Aircraft)) return false;
            if (Aircraft.remoteSim) return true;

            List<Unit> targets = manager.GetTargetList();
            UpdateLock(targets.Count > 0 ? targets[0] : null);
            if (rules.HasOwnTrigger)
            {
                bool starts = !IsLocal || !triggerHeld;
                if (starts) holdStart = Time.timeSinceLevelLoad;
                triggerHeld = IsLocal;
                rules.Pull(this, station, new TriggerPull(starts, Time.timeSinceLevelLoad - holdStart));
                return true;
            }
            bool permitted = Locked || !rules.HasLock;
            TriggerValues trigger = rules.Trigger(lockTarget != null);
            float now = Time.timeSinceLevelLoad;
            if (!IsLocal)
            {
                if (permitted && station.Ready() && now - lastLaunch >= trigger.Interval) Launch(station, trigger.Quantity); // CORE-16: no hold time
                return true;
            }

            if (!triggerHeld)
            {
                triggerHeld = true;
                launchedThisPress = false;
                holdStart = now;
            }
            if (launchedThisPress && trigger.Mode == TriggerMode.Single) return true; // CORE-6
            if (!permitted)
            {
                holdStart = now; // CORE-5
                Refuse(now);
                return true;
            }
            if (now - holdStart < trigger.HoldTime) return true;
            if (launchedThisPress && now - lastLaunch < trigger.Interval) return true; // CORE-7
            if (station.Ready()) Launch(station, trigger.Quantity);
            return true;
        }

        private void Launch(WeaponStation station, int quantity)
        {
            launchedThisPress = true;
            Launch(station, quantity, lockTarget);
        }

        /// <summary>Launches at this target, or without a target. A friend is never a target.</summary>
        public void Launch(WeaponStation station, int quantity, Unit target)
        {
            lastLaunch = Time.timeSinceLevelLoad;
            (onStationFiring?.GetValue(Aircraft.weaponManager) as Action)?.Invoke();
            if (target != null && target.NetworkHQ == Aircraft.NetworkHQ) target = null;
            for (int i = 0; i < quantity && station.Ammo > 0; i++)
            {
                if (i > 0) TakeOtherSide(station);
                station.LaunchMount(Aircraft, target, Aircraft.GlobalPosition() + Aircraft.transform.forward * FarAimpoint);
            }
        }

        /// <summary>The next weapon of the same launch comes from the other side of the aircraft, if there is one.</summary>
        private void TakeOtherSide(WeaponStation station)
        {
            int next = weaponIndex(station);
            if (next < 1 || next >= station.Weapons.Count) return;
            bool lastSide = IsRight(station.Weapons[next - 1]);
            int other = station.Weapons.FindIndex(next, weapon => weapon != null && IsRight(weapon) != lastSide);
            if (other > next) (station.Weapons[next], station.Weapons[other]) = (station.Weapons[other], station.Weapons[next]);
        }

        private bool IsRight(Weapon weapon) => Aircraft.transform.InverseTransformPoint(weapon.transform.position).x > 0f;

        private void Refuse(float now)
        {
            bool first = now - lastRefused > RefusedTime;
            lastRefused = now;
            if (first) Sounds.Play(SoundCue.LaunchRefused);
            if (first && !Hud.IsPhysical && SceneSingleton<AircraftActionsReport>.i != null)
                SceneSingleton<AircraftActionsReport>.i.ReportText(Cue.Text, 2f);
        }

        // ---- Target list ----

        /// <summary>AI pilots can ask for the same target in each frame. Send it to the game only if it changed.</summary>
        internal bool TargetChanged()
        {
            List<Unit> targets = Aircraft.weaponManager.GetTargetList();
            WeaponStation station = Aircraft.weaponManager.currentWeaponStation;
            Unit target = targets.Count > 0 ? targets[0] : null;
            if (sentAny && target == lastSentTarget && station == lastSentStation) return false;
            sentAny = true;
            lastSentTarget = target;
            lastSentStation = station;
            return true;
        }
    }
}
