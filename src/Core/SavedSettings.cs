using System.Collections.Generic;
using System.IO;
using BepInEx.Configuration;

namespace NOSim.Core
{
    /// <summary>
    /// BepInEx saves all settings, also the ones that the user did not change. Thus a new default in a new version has no effect.
    /// The settings file also has the old default of each setting. If the saved value is the same as the old default, we use the new default.
    /// </summary>
    public sealed class SavedSettings
    {
        private const string DefaultMark = "# Default value: ", Separator = " = ";
        private const char SectionStart = '[', SectionEnd = ']', CommentStart = '#';

        private readonly HashSet<ConfigDefinition> unchanged = new HashSet<ConfigDefinition>();

        /// <summary>Call this before the first setting, because BepInEx then writes the file again.</summary>
        public static SavedSettings Read(ConfigFile config)
        {
            SavedSettings saved = new SavedSettings();
            if (!File.Exists(config.ConfigFilePath)) return saved;
            string section = string.Empty, oldDefault = null;
            foreach (string line in File.ReadLines(config.ConfigFilePath))
            {
                if (line.StartsWith(DefaultMark)) oldDefault = line.Substring(DefaultMark.Length).Trim();
                if (line.Length == 0 || line[0] == CommentStart) continue;
                if (line[0] == SectionStart)
                {
                    section = line.Trim(SectionStart, SectionEnd);
                    continue;
                }
                int separator = line.IndexOf(Separator, System.StringComparison.Ordinal);
                if (separator > 0 && line.Substring(separator + Separator.Length).Trim() == oldDefault)
                    saved.unchanged.Add(new ConfigDefinition(section, line.Substring(0, separator)));
                oldDefault = null;
            }
            return saved;
        }

        /// <summary>Call this after the last setting.</summary>
        public void UseNewDefaults(ConfigFile config)
        {
            foreach (ConfigDefinition definition in new List<ConfigDefinition>(config.Keys))
            {
                ConfigEntryBase setting = config[definition];
                if (unchanged.Contains(definition) && !Equals(setting.BoxedValue, setting.DefaultValue)) setting.BoxedValue = setting.DefaultValue;
            }
        }
    }
}
