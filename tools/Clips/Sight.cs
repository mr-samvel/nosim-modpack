using HarmonyLib;
using NOSim.Core;
using NuclearOption.PhysicalHUD;
using UnityEngine;

namespace NOSim.Clips
{
    /// <summary>What the pilot uses to aim an unguided weapon.</summary>
    internal abstract class Sight
    {
        internal virtual void Update(Aircraft aircraft) { }

        /// <summary>The impact point moves with the flight path. If not, it moves with the nose.</summary>
        internal virtual bool FollowsPath => false;

        /// <summary>The direction from the aircraft to the impact point.</summary>
        internal abstract bool TryGetDirection(Aircraft aircraft, out Vector3 direction);
    }

    /// <summary>Bombs: the sight of the base game. Rockets: the base game has no sight, so the pilot points the nose.</summary>
    internal sealed class BaseSight : Sight
    {
        private const float RocketDrop = -0.08f; // Degrees below the nose. With this value, the rockets of the clip land at the target.

        private static readonly AccessTools.FieldRef<PhysicalHUDBombingState, Vector3> ccipImpactPointSmoothed = AccessTools.FieldRefAccess<PhysicalHUDBombingState, Vector3>(nameof(ccipImpactPointSmoothed));
        private static readonly AccessTools.FieldRef<PhysicalHUDBombingState, MeshRenderer> ccipPipper = AccessTools.FieldRefAccess<PhysicalHUDBombingState, MeshRenderer>(nameof(ccipPipper));

        private PhysicalHUDBombingState bombs;

        internal override bool FollowsPath => bombs != null;

        internal override bool TryGetDirection(Aircraft aircraft, out Vector3 direction)
        {
            if (bombs == null) bombs = Object.FindFirstObjectByType<PhysicalHUDBombingState>();
            direction = bombs == null
                ? Quaternion.AngleAxis(RocketDrop, aircraft.transform.right) * aircraft.transform.forward
                : (ccipImpactPointSmoothed(bombs) + Datum.origin.position - aircraft.transform.position).normalized;
            return bombs == null || ccipPipper(bombs).enabled;
        }
    }

    internal static class ModKeys
    {
        private const string SelectMethod = "NOSim.Core.TargetKeys:Select"; // It is not public.
        private static readonly System.Action<Vector2> select = AccessTools.MethodDelegate<System.Action<Vector2>>(AccessTools.Method(SelectMethod));

        internal static void Select(Vector2 direction) => select(direction);
    }

    internal static class ModLoft
    {
        private const string ComputerName = "NOSim.Bombs.DropComputer", LoftName = "Loft", IsPullingName = "IsPulling"; // They are not public.
        private static readonly System.Type computer = AccessTools.TypeByName(ComputerName);

        internal static bool IsPulling(Aircraft aircraft)
        {
            if (!aircraft.TryGetComponent(computer, out Component found)) return false;
            object loft = AccessTools.Property(computer, LoftName).GetValue(found);
            return (bool)AccessTools.Property(loft.GetType(), IsPullingName).GetValue(loft);
        }
    }

    /// <summary>The same calculation as in the sights of the modules.</summary>
    internal sealed class ModSight : Sight
    {
        private static readonly MissileFlight.Limits bombLimits = new MissileFlight.Limits { Distance = 60000f, Time = 120f, StepSize = 3 };

        private readonly ImpactPoint impact = new ImpactPoint();

        internal override void Update(Aircraft aircraft)
        {
            WeaponStation station = aircraft.weaponManager.currentWeaponStation;
            if (station == null || station.WeaponInfo.weaponPrefab == null) return;
            impact.Limits = station.WeaponInfo.bomb ? bombLimits : (MissileFlight.Limits?)null;
            impact.Update(aircraft, station);
        }

        internal override bool TryGetDirection(Aircraft aircraft, out Vector3 direction)
        {
            direction = impact.DirectionFrom(aircraft);
            return impact.Valid;
        }
    }
}