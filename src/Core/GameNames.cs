namespace NOSim.Core
{
    /// <summary>
    /// Names of private members of the game. The compiler cannot examine them.
    /// After a game update, examine this list first.
    /// </summary>
    internal static class GameMembers
    {
        internal const string TargetSelect = "TargetSelect";                // CombatHUD
        internal const string UpdateTargetInfo = "UpdateTargetInfo"; // PhysicalHMDCenter
        internal const string Awake = "Awake";                              // LaserDesignator
        internal const string Update = "Update", OnDestroy = "OnDestroy";   // Shockwave
        internal const string InfluencedObject = "InfluencedObject", HasShockwaveReached = "HasShockwaveReached"; // Shockwave
        internal const string AfterLoad = "AfterLoad";                      // Encyclopedia
        internal const string LateUpdate = "LateUpdate";                    // PhysicalHUDMarkerManager
        internal const string GetAllSprites = "GetAllSprites";              // PhysicalHUDMarkerAtlas
        internal const string SetupMarkerForUnit = "SetupMarkerForUnit";    // PhysicalHUDMarkerManager
        internal const string EvaluateMinimized = "EvaluateMinimized";      // PhysicalHUDMarkerManager
        internal const string DisplayText = "DisplayText";                  // PhysicalHUDMissileState, PhysicalHUDLaserGuidedState
        internal const string CalcWeaponRange = "CalcWeaponRange";          // PhysicalHUDMissileState, PhysicalHUDLaserGuidedState
    }

    /// <summary>Names of the controls in the input settings of the game.</summary>
    internal static class InputActions
    {
        internal const string Fire = "Fire";
    }

    public static class Units
    {
        public const float MetersPerKilometer = 1000f;
        public const float KmhPerMeterPerSecond = 3.6f;
    }
}
