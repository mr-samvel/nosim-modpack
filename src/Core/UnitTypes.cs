namespace NOSim.Core
{
    public static class UnitTypes
    {
        /// <summary>The game includes emplacements, bunkers and radars in "buildings".</summary>
        public static bool IsEmplacementOrRadar(Unit unit) =>
            unit is Building && unit.definition is BuildingDefinition building
            && (building.buildingType == BuildingType.DEF || building.buildingType == BuildingType.RDR);

        public static bool IsEmplacement(Unit unit) =>
            unit is Building && unit.definition is BuildingDefinition building && building.buildingType == BuildingType.DEF;
    }
}