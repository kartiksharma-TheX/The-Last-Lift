using UnityEngine;
using LastLift.Core;
using LastLift.UI;

namespace LastLift.Campaign
{
    /// <summary>
    /// Bilingual presentation for campaign content written directly in code.
    /// The base game localises through strings.csv; chapter scripts carry their
    /// own EN/HI pairs here so new story beats never require a CSV edit and never
    /// trip the CI localisation check.
    /// </summary>
    public static class CampaignText
    {
        /// <summary>Formats a line for the subtitle bar honouring the subtitle setting.</summary>
        public static string Format(string en, string hi)
        {
            switch (GameSettings.Subtitles)
            {
                case SubtitleLanguage.Off: return "";
                case SubtitleLanguage.English: return en;
                case SubtitleLanguage.Hindi: return hi;
                default: return en + "\n" + hi;
            }
        }

        /// <summary>Shows a timed-free subtitle line (caller clears it).</summary>
        public static void Say(string en, string hi)
        {
            HUD.Instance?.SetSubtitle(Format(en, hi));
        }

        public static void ClearSay()
        {
            HUD.Instance?.SetSubtitle("");
        }

        /// <summary>Short transient notice in the toast area.</summary>
        public static void Note(string en, string hi, float seconds = 4f)
        {
            string text = GameSettings.Subtitles == SubtitleLanguage.Hindi ? hi : en;
            HUD.Instance?.Toast(text, seconds);
        }

        /// <summary>Label text for buttons and prompts (single language, no newline).</summary>
        public static string Label(string en, string hi)
        {
            return GameSettings.Subtitles == SubtitleLanguage.Hindi ? hi : en;
        }
    }
}
