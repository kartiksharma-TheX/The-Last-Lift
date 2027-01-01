using UnityEngine;

namespace Apex.Gameplay
{
    /// <summary>
    /// Cross-scene event selection. Menu screens set the Resources path of the
    /// chosen RaceConfig; RaceBootstrap loads it. Defaults to the Tokyo
    /// quick race so the game is playable with zero setup.
    /// </summary>
    public static class RaceSelection
    {
        public const string DefaultConfig = "Races/DefaultRace_Tokyo";

        public static string ConfigPath { get; private set; } = DefaultConfig;

        public static void Select(string resourcesPath)
        {
            ConfigPath = string.IsNullOrEmpty(resourcesPath) ? DefaultConfig : resourcesPath;
        }

        public static Racing.RaceConfig Load()
        {
            var cfg = Resources.Load<Racing.RaceConfig>(ConfigPath);
            if (cfg == null && ConfigPath != DefaultConfig)
                cfg = Resources.Load<Racing.RaceConfig>(DefaultConfig);
            return cfg;
        }
    }
}
