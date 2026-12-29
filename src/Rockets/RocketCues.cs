using NOSim.Core;

namespace NOSim.Rockets
{
    /// <summary>The weapon names in the game data.</summary>
    internal static class WeaponNames
    {
        internal const string Agr18 = "AGR-18 Lynchpin";
        internal const string Agr24 = "AGR-24 Kingpin";
    }

    /// <summary>The launch texts that this module adds to the HUD (rockets.md, section 4).</summary>
    internal static class RocketCues
    {
        internal static readonly LaunchCue Unguided = new LaunchCue("UNGUIDED");
        internal static readonly LaunchCue Shoot = new LaunchCue("SHOOT");
    }
}
