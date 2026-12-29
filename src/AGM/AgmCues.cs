using NOSim.Core;

namespace NOSim.AGM
{
    /// <summary>The weapon names in the game data. They are also the names of the settings sections.</summary>
    internal static class WeaponNames
    {
        internal const string Agm68 = "AGM-68";
        internal const string Agm48 = "AGM-48";
        internal const string Atp1 = "ATP-1";
        internal const string At145 = "AT-145";
    }

    /// <summary>The texts that this module adds to the HUD (agm.md, section 4).</summary>
    internal static class AgmCues
    {
        // Launch texts
        internal static readonly LaunchCue NoLaser = new LaunchCue("NO LASER");
        internal static readonly LaunchCue TooFast = new LaunchCue("TOO FAST");

        // Guidance words
        internal static readonly GuidanceCue Laser = new GuidanceCue("LASER");
        internal static readonly GuidanceCue LaserLost = new GuidanceCue("NO LASER", isWarning: true);
        internal static readonly GuidanceCue Handoff = new GuidanceCue("HANDOFF");
        internal static readonly GuidanceCue Seeker = new GuidanceCue("SEEKER");
        internal static readonly GuidanceCue Search = new GuidanceCue("SEARCH", isWarning: true);
    }
}
