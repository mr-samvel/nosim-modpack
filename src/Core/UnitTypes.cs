namespace NOSim.Core
{
    public static class UnitTypes
    {
        /// <summary>The game includes emplacements, bunkers and radars in "buildings".</summary>
        public static bool IsEmplacementOrRadar(Unit unit) =>
            unit is Building && unit.definition is BuildingDefinition building
            && (building.buildingType == BuildingType.DEF || building.buildingType == BuildingType.RDR);

        /// <summary>The units that a seeker for ground targets can select.</summary>
        public static bool IsGroundTarget(Unit unit) => unit is GroundVehicle || unit is Ship || IsEmplacementOrRadar(unit);

        public static bool IsEmplacement(Unit unit) =>
            unit is Building && unit.definition is BuildingDefinition building && building.buildingType == BuildingType.DEF;
    }
}