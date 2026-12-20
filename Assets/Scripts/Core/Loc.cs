using System.Collections.Generic;
using UnityEngine;

namespace LastLift.Core
{
    /// <summary>
    /// Localisation from a single CSV shipped in Resources. Columns: key,en,hi.
    /// Devanagari is rendered by the bundled Noto Sans Devanagari dynamic font
    /// (Unity's default font falls back automatically for missing glyphs on Android).
    /// </summary>
    public static class Loc
    {
        static readonly Dictionary<string, string> En = new Dictionary<string, string>();
        static readonly Dictionary<string, string> Hi = new Dictionary<string, string>();
        static bool _loaded;

        public static void Load()
        {
            if (_loaded) return;
            _loaded = true;
            var asset = Resources.Load<TextAsset>("Localization/strings");
            if (asset == null)
            {
                Debug.LogWarning("[Loc] Resources/Localization/strings.csv missing — falling back to keys.");
                return;
            }
            var lines = asset.text.Replace("\r\n", "\n").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                var parts = SplitCsv(line);
                if (parts.Count < 2) continue;
                string key = parts[0];
                if (key == "key") continue;
                if (!En.ContainsKey(key)) En[key] = parts[1];
                if (parts.Count > 2 && !Hi.ContainsKey(key)) Hi[key] = parts[2];
            }
            Debug.Log("[Loc] loaded " + En.Count + " keys, " + Hi.Count + " Hindi strings");
        }

        static List<string> SplitCsv(string line)
        {
            var result = new List<string>(3);
            var current = new System.Text.StringBuilder();
            bool inQuotes = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '"')
                {
                    if (inQuotes && i + 1 < line.Length && line[i + 1] == '"') { current.Append('"'); i++; }
                    else inQuotes = !inQuotes;
                }
                else if (c == ',' && !inQuotes)
                {
                    result.Add(current.ToString());
                    current.Length = 0;
                }
                else current.Append(c);
            }
            result.Add(current.ToString());
            return result;
        }

        public static string Get(string key)
        {
            Load();
            bool wantHindi = GameSettings.Subtitles == SubtitleLanguage.Hindi;
            if (wantHindi)
            {
                if (Hi.TryGetValue(key, out var hi)) return hi;
            }
            if (En.TryGetValue(key, out var en)) return en;
            if (Hi.TryGetValue(key, out var hi2)) return hi2;
            return key;
        }

        public static string Get(string key, params object[] args)
        {
            string s = Get(key);
            try { return string.Format(s, args); }
            catch { return s; }
        }

        /// <summary>Returns "english\nhindi" when both subtitles are requested.</summary>
        public static string GetSubtitle(string key)
        {
            Load();
            En.TryGetValue(key, out var en);
            Hi.TryGetValue(key, out var hi);
            switch (GameSettings.Subtitles)
            {
                case SubtitleLanguage.Off: return "";
                case SubtitleLanguage.Hindi: return hi ?? en ?? key;
                case SubtitleLanguage.Both:
                    if (string.IsNullOrEmpty(en)) return hi ?? key;
                    if (string.IsNullOrEmpty(hi)) return en;
                    return en + "\n" + hi;
                default: return en ?? hi ?? key;
            }
        }
    }
}
