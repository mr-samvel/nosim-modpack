using HarmonyLib;
using UnityEngine;

namespace NOSim.Core
{
    /// <summary>The start of the flight of a weapon that the aircraft launches now.</summary>
    public struct LaunchState
    {
        public Vector3 Position, Velocity;
        public Quaternion Attitude;
    }

    /// <summary>The rail or the pod of the next weapon. The pods of some aircraft do not point in the same direction.</summary>
    public sealed class LaunchRail
    {
        private static readonly AccessTools.FieldRef<MountedMissile, float> railSpeed = AccessTools.FieldRefAccess<MountedMissile, float>(nameof(railSpeed));
        private static readonly AccessTools.FieldRef<MountedMissile, float> railLength = AccessTools.FieldRefAccess<MountedMissile, float>(nameof(railLength));
        private static readonly AccessTools.FieldRef<MountedMissile, MountedMissile.RailDirection> railDirection =
            AccessTools.FieldRefAccess<MountedMissile, MountedMissile.RailDirection>(nameof(railDirection));

        private MountedMissile next;
        private Vector3 position, forward, up, push; // Relative to the aircraft
        private float delay; // The weapon needs some time to leave its rail.

        private void Find(Aircraft aircraft, WeaponStation station)
        {
            if (!(station.Weapons.Find(weapon => weapon != null && weapon.ammo > 0) is MountedMissile found) || found == next) return;
            next = found;
            Transform frame = aircraft.transform, weapon = next.transform;
            position = frame.InverseTransformPoint(weapon.position);
            forward = frame.InverseTransformDirection(weapon.forward);
            up = frame.InverseTransformDirection(weapon.up);
            bool hasRail = railLength(next) > 0f && railSpeed(next) > 0f;
            push = hasRail ? frame.InverseTransformDirection(DirectionOf(weapon)) * railSpeed(next) : Vector3.zero;
            delay = hasRail ? railLength(next) / railSpeed(next) : 0f;
            // The weapons come from the left and from the right. The result stays between them.
            position.x = forward.x = push.x = 0f;
        }

        private Vector3 DirectionOf(Transform weapon)
        {
            switch (railDirection(next))
            {
                case MountedMissile.RailDirection.Down: return -weapon.up;
                case MountedMissile.RailDirection.Up: return weapon.up;
                case MountedMissile.RailDirection.Left: return -weapon.right;
                case MountedMissile.RailDirection.Right: return weapon.right;
                case MountedMissile.RailDirection.Backward: return -weapon.forward;
                default: return weapon.forward;
            }
        }

        /// <summary>The state of the next weapon at the moment when it leaves the rail.</summary>
        public LaunchState Next(Aircraft aircraft, WeaponStation station)
        {
            Find(aircraft, station);
            Transform frame = aircraft.transform;
            Vector3 turnRate = aircraft.rb.angularVelocity;
            Quaternion turn = Quaternion.AngleAxis(turnRate.magnitude * delay * Mathf.Rad2Deg, turnRate); // Until the weapon leaves its rail
            Vector3 speed = turn * aircraft.rb.linearVelocity;
            return new LaunchState
            {
                Position = frame.TransformPoint(position) + speed * delay,
                Attitude = Quaternion.LookRotation(turn * frame.TransformDirection(forward), frame.TransformDirection(up)),
                Velocity = speed + turn * frame.TransformDirection(push)
            };
        }
    }
}