using NOSim.Core;

namespace NOSim.Bombs
{
    /// <summary>The weapon names in the game data.</summary>
    internal static class WeaponNames
    {
        internal const string Pab125 = "PAB-125";
        internal const string Pab125Hd = "PAB-125HD";
        internal const string Pab250 = "PAB-250";
        internal const string Pab80Lr = "PAB-80LR";
        internal const string Pab250Lr = "PAB-250LR";
        internal const string Gpo500 = "GPO-500";
        internal const string Gpo2P = "GPO-2P Auger";
        internal const string Gbm500Lr = "GBM-500LR";
        internal const string Demolition = "Demolition Bomb";
        internal const string GpoN = "GPO-N (1.5kt)";
        internal const string GpoNStrategic = "GPO-N (250kt)";
    }

    /// <summary>The texts that this module shows on the HUD (bombs.md, section 4).</summary>
    internal static class BombCues
    {
        internal const string Steer = "STEER", Left = "LEFT", Right = "RIGHT", TooFar = "TOO FAR", OrLoft = "OR LOFT", Drop = "DROP";
        internal const string Hold = "HOLD", Loft = "LOFT", PullUp = "PULL UP", TooLow = "TOO LOW", InRange = "IN RANGE";
        internal const string Safe = "SAFE", Maximum = "MAX";

        internal static readonly GuidanceCue Fall = new GuidanceCue("FALL");
        internal static readonly GuidanceCue Glide = new GuidanceCue("GLIDE");
        internal static readonly GuidanceCue Guided = new GuidanceCue("GPS");
        internal static readonly GuidanceCue LaserIn = new GuidanceCue("LASER IN");
        internal static readonly GuidanceCue Burst = new GuidanceCue("BURST");
    }
}
