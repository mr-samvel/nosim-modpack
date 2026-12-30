using System;
using HarmonyLib;
using UnityEngine;

namespace NOSim.FiringRange
{
    /// <summary>The impact point of the Rockets module. This tool has no reference to the mod, because it also measures the original game.</summary>
    internal sealed class ImpactSight
    {
        // Names in the Rockets module
        private const string PointType = "NOSim.Rockets.ImpactPoint", UpdateMethod = "Update", ValidProperty = "Valid", DirectionMethod = "DirectionFrom";

        private readonly Action<Aircraft, WeaponStation> update;
        private readonly Func<bool> valid;
        private readonly Func<Aircraft, Vector3> direction;

        // The rails always stay some tenths of a degree away from their heading. The correction removes this error.
        private const float CorrectionSpeed = 3f, CorrectionAngle = 3f;
        private Quaternion correction = Quaternion.identity;

        /// <summary>Returns null in the original game.</summary>
        internal static ImpactSight TryCreate()
        {
            Type type = AccessTools.TypeByName(PointType);
            return type == null ? null : new ImpactSight(type);
        }

        private ImpactSight(Type type)
        {
            object point = Activator.CreateInstance(type);
            update = AccessTools.MethodDelegate<Action<Aircraft, WeaponStation>>(AccessTools.Method(type, UpdateMethod), point);
            valid = AccessTools.MethodDelegate<Func<bool>>(AccessTools.PropertyGetter(type, ValidProperty), point);
            direction = AccessTools.MethodDelegate<Func<Aircraft, Vector3>>(AccessTools.Method(type, DirectionMethod), point);
        }

        /// <summary>The direction of the nose that puts the sight on the target.</summary>
        internal Vector3 HeadingTo(Aircraft aircraft, Vector3 toTarget)
        {
            update(aircraft, aircraft.weaponManager.currentWeaponStation);
            if (!valid()) return toTarget;
            Quaternion error = Quaternion.FromToRotation(direction(aircraft), toTarget);
            if (Quaternion.Angle(error, Quaternion.identity) < CorrectionAngle)
                correction = Quaternion.Slerp(Quaternion.identity, error, CorrectionSpeed * Time.deltaTime) * correction;
            return correction * error * aircraft.transform.forward;
        }
    }
}