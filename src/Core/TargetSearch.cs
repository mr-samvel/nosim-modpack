using System.Collections.Generic;

namespace NOSim.Core
{
    /// <summary>Which units a weapon can attack.</summary>
    public static class TargetSearch
    {
        /// <summary>A target that a pilot can select. Neutral units are possible.</summary>
        public static bool IsPossible(Unit unit, FactionHQ own) => unit != null && !unit.disabled && unit.NetworkHQ != own;

        /// <summary>A target that a weapon can select itself. A neutral unit has no HQ.</summary>
        public static bool IsEnemy(Unit unit, FactionHQ own) => IsPossible(unit, own) && unit.NetworkHQ != null;

        /// <summary>The newest target of the pilot, or null.</summary>
        public static Unit Newest(Aircraft aircraft)
        {
            List<Unit> targets = aircraft.weaponManager.GetTargetList();
            return targets.Count > 0 ? targets[0] : null;
        }

        /// <summary>Fills the list with the selected targets that are still possible. The newest one is the first.</summary>
        public static void Selected(Aircraft aircraft, List<Unit> result)
        {
            result.Clear();
            foreach (Unit unit in aircraft.weaponManager.GetTargetList())
                if (IsPossible(unit, aircraft.NetworkHQ)) result.Add(unit);
        }

        /// <summary>Fills the list with the enemies on the ground. Some of them can be farther away, because the game searches in squares.</summary>
        public static void EnemiesOnGround(GlobalPosition center, float range, FactionHQ own, List<Unit> result)
        {
            BattlefieldGrid.GetUnitsInRangeNonAlloc(center, range, result);
            for (int i = result.Count - 1; i >= 0; i--)
            {
                if (IsEnemy(result[i], own) && UnitTypes.IsGroundTarget(result[i])) continue;
                result[i] = result[result.Count - 1]; // The sequence is not important.
                result.RemoveAt(result.Count - 1);
            }
        }
    }
}
