namespace NOSim.Core
{
    /// <summary>One launch text on the HUD (core.md, "Launch text"). A module can create its own cues.</summary>
    public sealed class LaunchCue
    {
        public static readonly LaunchCue None = new LaunchCue("");
        public static readonly LaunchCue NoTarget = new LaunchCue("NO TARGET");
        public static readonly LaunchCue Friendly = new LaunchCue("FRIENDLY");
        public static readonly LaunchCue NoLineOfSight = new LaunchCue("NO LOS");
        public static readonly LaunchCue OldPosition = new LaunchCue("OLD POSITION");
        public static readonly LaunchCue DatalinkOnly = new LaunchCue("DATALINK ONLY");
        /// <summary>Too far or too near. The range scale shows which one.</summary>
        public static readonly LaunchCue NoRange = new LaunchCue("NO RANGE");
        public static readonly LaunchCue OutOfArc = new LaunchCue("OUT OF ARC");
        public static readonly LaunchCue Locking = new LaunchCue("LOCKING");
        /// <summary>The lock is complete, or the weapon can guide itself to the target.</summary>
        public static readonly LaunchCue Shoot = new LaunchCue("SHOOT");
        public static readonly LaunchCue NoLaser = new LaunchCue("NO LASER");

        public string Text { get; }

        public LaunchCue(string text) => Text = text;

        public override string ToString() => Text;
    }

    /// <summary>What guides a missile now (core.md, "Missile status"). A module can create its own cues.</summary>
    public sealed class GuidanceCue
    {
        public static readonly GuidanceCue Laser = new GuidanceCue("LASER");
        public static readonly GuidanceCue NoLaser = new GuidanceCue("NO LASER", isWarning: true);
        public static readonly GuidanceCue Seeker = new GuidanceCue("SEEKER");

        public string Text { get; }

        /// <summary>The missile needs help or lost its target. The HUD shows the line in the warning color.</summary>
        public bool IsWarning { get; }

        public GuidanceCue(string text, bool isWarning = false)
        {
            Text = text;
            IsWarning = isWarning;
        }

        public override string ToString() => Text;
    }
}
