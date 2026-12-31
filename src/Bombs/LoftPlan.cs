namespace NOSim.Bombs
{
    /// <summary>BMB-42: tells the player when to pull up. The player starts it with an early press of the trigger.</summary>
    internal sealed class LoftPlan
    {
        internal enum LoftState
        {
            None,
            /// <summary>The target is too far for a loft.</summary>
            Waits,
            /// <summary>The pull-up starts in some seconds.</summary>
            Ready,
            Pull,
            /// <summary>The climb angle is correct.</summary>
            InGate
        }

        internal const float Warning = 2f; // Seconds before the pull-up
        private const float ClimbStarted = 5f, GateSize = 4f; // Degrees

        internal LoftState State { get; private set; }
        /// <summary>Seconds until the pull-up.</summary>
        internal float Seconds { get; private set; }
        /// <summary>From the start of the pull-up until the drop.</summary>
        internal bool IsPulling => State == LoftState.Pull || State == LoftState.InGate;

        internal void Reset() => State = LoftState.None;

        /// <param name="wanted">The player asked for a loft, and the course is correct.</param>
        /// <param name="secondsToRange">Seconds until a loft reaches the target.</param>
        /// <param name="climb">Degrees.</param>
        /// <param name="nearDrop">Without a climb, the bomb drops soon.</param>
        internal void Update(bool wanted, float secondsToRange, float climb, bool nearDrop)
        {
            Seconds = secondsToRange;
            // If the pilot stays level until the normal drop, there is no loft.
            if (!wanted || (nearDrop && climb < ClimbStarted)) State = LoftState.None;
            else if (IsPulling || Seconds <= 0f) State = climb > BombsPlugin.LoftAngle.Value - GateSize ? LoftState.InGate : LoftState.Pull;
            else State = Seconds <= Warning ? LoftState.Ready : LoftState.Waits;
        }
    }
}
