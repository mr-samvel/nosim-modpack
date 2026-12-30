using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;

namespace NOSim.Core
{
    /// <summary>The kill distances of one weapon as settings (RKT-15 and BMB-30). Each value is a multiple of the original distance.</summary>
    public sealed class KillDistances
    {
        public const string MultipleOfOriginal = "Multiple of the original value.";
        private const string NamePrefix = "Kill distance: ";

        private readonly ConfigFile config;
        private readonly string weapon;
        private readonly Dictionary<BlastTarget, ConfigEntry<float>> factors = new Dictionary<BlastTarget, ConfigEntry<float>>();

        public KillDistances(ConfigFile config, string weapon)
        {
            this.config = config;
            this.weapon = weapon;
        }

        /// <param name="targets">The name of these targets in the settings.</param>
        /// <param name="examples">The start of the description, if the name is not clear.</param>
        public KillDistances Add(BlastTarget type, string targets, float factor, string examples = "")
        {
            factors[type] = config.Bind(weapon, NamePrefix + targets, factor, examples + MultipleOfOriginal);
            return this;
        }

        /// <summary>1 for a target without its own distance.</summary>
        public float Of(BlastTarget type) => factors.TryGetValue(type, out ConfigEntry<float> factor) ? factor.Value : 1f;

        public bool ChangeSomething => factors.Values.Any(factor => factor.Value != 1f);
    }
}
