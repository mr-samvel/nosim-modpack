namespace NOSim.Core
{
    /// <summary>One part of the flight of a weapon, for example the fall, the laser or the seeker. A weapon has one active phase.</summary>
    public abstract class GuidancePhase
    {
        /// <summary>The seeker of the game guides the weapon in this phase.</summary>
        public virtual bool GameSteers => false;

        /// <summary>The laser of the launch aircraft must stay on the target.</summary>
        public virtual bool NeedsLaser => false;

        /// <summary>The word in the missile status.</summary>
        public abstract GuidanceCue Cue { get; }

        /// <summary>The time in the missile status.</summary>
        public abstract float Seconds { get; }

        /// <summary>Called one time, before the first update. It is not called for the first phase of a weapon.</summary>
        public virtual void Start() { }

        /// <summary>Guides the weapon for one physics step. Returns the next phase, or this one if it continues.</summary>
        public abstract GuidancePhase Update();
    }

    /// <summary>A phase of one type of guidance.</summary>
    public abstract class GuidancePhase<T> : GuidancePhase where T : WeaponGuidance
    {
        protected readonly T weapon;

        protected GuidancePhase(T weapon) => this.weapon = weapon;
    }

    /// <summary>The weapon falls without steering until a different phase starts.</summary>
    public abstract class FallPhase<T> : GuidancePhase<T> where T : WeaponGuidance
    {
        protected FallPhase(T weapon) : base(weapon) { }

        /// <summary>Null if the weapon continues to fall.</summary>
        protected abstract GuidancePhase FindNext();

        public sealed override GuidancePhase Update()
        {
            GuidancePhase next = FindNext();
            if (next != null) return next;
            weapon.Fall();
            return this;
        }
    }
}
