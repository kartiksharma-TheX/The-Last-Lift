using System.Collections;
using UnityEngine;
using LastLift.Core;
using LastLift.World;

namespace LastLift.Campaign
{
    /// <summary>
    /// The five endings. Unlocks persist in PlayerPrefs so the Extras gallery
    /// can count them across playthroughs even though each save carries only
    /// its own final outcome.
    /// </summary>
    public static class EndingsManager
    {
        public const string Escape = "escape";
        public const string Replacement = "replacement";
        public const string Sacrifice = "sacrifice";
        public const string Endless = "endless";
        public const string Truth = "truth";

        /// <summary>The secret ending's five requirements, straight from the brief.</summary>
        public static bool TruthEligible()
        {
            var d = GameManager.Instance != null ? GameManager.Instance.Data : null;
            if (d == null) return false;
            return d.collectedIdentities.Count >= 12
                && d.HasFlag("medical_evidence")
                && d.HasFlag("confession")
                && d.HasFlag("separator")
                && d.HasFlag("rejected_other_elias");
        }

        public static bool IsUnlocked(string which)
        {
            return PlayerPrefs.GetInt("ll.ending." + which, 0) == 1;
        }

        public static void Unlock(string which)
        {
            PlayerPrefs.SetInt("ll.ending." + which, 1);
            PlayerPrefs.Save();
        }

        public static int UnlockedCount()
        {
            return (IsUnlocked(Escape) ? 1 : 0) + (IsUnlocked(Replacement) ? 1 : 0)
                 + (IsUnlocked(Sacrifice) ? 1 : 0) + (IsUnlocked(Endless) ? 1 : 0)
                 + (IsUnlocked(Truth) ? 1 : 0);
        }

        /// <summary>choice: 0 escape, 1 replacement, 2 sacrifice, 3 endless, 4 truth.</summary>
        public static IEnumerator Run(int choice, CampaignDirector dir)
        {
            var gm = GameManager.Instance;
            var lift = ElevatorController.Instance;
            var hd = LastLift.Horror.HorrorDirector.Instance;
            var audio = LastLift.Audio.AudioDirector.Instance;
            ChoiceUI.Hide();

            string which;
            switch (choice)
            {
                case 1: which = Replacement; break;
                case 2: which = Sacrifice; break;
                case 3: which = Endless; break;
                case 4: which = Truth; break;
                default: which = Escape; break;
            }

            Unlock(which);
            if (gm != null) gm.Data.endingUnlocked = which;
            Debug.Log("[Ending] " + which + " chosen (chapter " +
                      (gm != null ? gm.Data.chapter : -1) + ")");

            if (choice == 2 && lift != null)
            {
                // The Sacrifice: kill the lift, seal the doors, red light only.
                lift.EmergencyStop();
                lift.SetDoorsLocked(true);
                lift.SetMainLight(0f);
                lift.SetEmergencyLight(1.35f);
            }

            audio?.PlayMusic("mus_dread", 2.5f);

            switch (choice)
            {
                case 1: // ------------------------------------------------ replacement
                    CampaignText.Say(
                        "In the lobby, Elias thanks Sarah by name. He has never met her.",
                        "लॉबी में, एलियस सारा को नाम से धन्यवाद देता है। उसने उसे कभी देखा नहीं।");
                    yield return new WaitForSeconds(5f);
                    CampaignText.Say(
                        "On the street, a taxi window shows a reflection that smiles a half-second late.",
                        "सड़क पर, टैक्सी की खिड़की में एक परावर्तन दिखता है जो आधा सेकंड देर से मुस्कुराता है।");
                    audio?.PlayAt("whisper_low", Vector3.zero, 0.9f);
                    yield return new WaitForSeconds(5f);
                    CampaignText.Say(
                        "The technician walks into the city. Veyra Heights keeps his shape a while longer.",
                        "तकनीशियन शहर में चला जाता है। वेयरा हाइट्स उसका आकार थोड़ी देर और रखती है।");
                    hd?.AddFear(30f);
                    yield return new WaitForSeconds(5f);
                    CampaignText.Note("ENDING 2 — THE REPLACEMENT",
                        "एंडिंग 2 — प्रतिस्थापन", 6f);
                    break;

                case 2: // -------------------------------------------------- sacrifice
                    CampaignText.Say(
                        "Elias pulls the emergency stop. E-07 will never move again.",
                        "एलियस इमरजेंसी स्टॉप खींचता है। E-07 अब कभी नहीं चलेगी।");
                    audio?.Play2D("alarm_bell", 0.7f);
                    yield return new WaitForSeconds(5f);
                    CampaignText.Say(
                        "Some floors were never built. He will keep them company.",
                        "कुछ मंज़िलें कभी बनी ही नहीं थीं। वह उनकी संगति करेगा।");
                    hd?.AddFear(35f);
                    yield return new WaitForSeconds(5.5f);
                    CampaignText.Say(
                        "Sarah: Elias? ... Elias, the lift is dark. Answer me.",
                        "सारा: एलियस? ... एलियस, लिफ्ट अंधेरी है। मुझे जवाब दो।");
                    yield return new WaitForSeconds(5f);
                    CampaignText.Note("ENDING 3 — THE SACRIFICE",
                        "एंडिंग 3 — बलिदान", 6f);
                    break;

                case 3: // ---------------------------------------------------- endless
                    CampaignText.Say(
                        "The indicator falls: 19 … 7 … 1 … then climbs back to 47.",
                        "इंडिकेटर नीचे आता है: 19 … 7 … 1 … फिर 47 पर वापस चढ़ता है।");
                    audio?.PlayAt("lift_arrive", Vector3.zero, 0.9f);
                    yield return new WaitForSeconds(4.5f);
                    hd?.Fire("reflection_desync");
                    CampaignText.Say(
                        "02:17 AM. October 17, 2029. Storm. Floor 47. You wake in E-07 again.",
                        "02:17 AM. 17 अक्टूबर 2029. तूफ़ान। फ़्लोर 47। तुम फिर E-07 में उठते हो।");
                    yield return new WaitForSeconds(5f);
                    CampaignText.Note("ENDING 4 — THE ENDLESS SHIFT — the story begins again",
                        "एंडिंग 4 — अनंत शिफ़्ट — कहानी फिर से शुरू", 6f);
                    yield return new WaitForSeconds(2f);
                    dir.RestartLoop();   // stays in the game — the shift never ends
                    yield break;

                case 4: // ----------------------------------------------------- truth
                    LastLift.UI.HUD.Instance?.SetSubtitle(
                        LastLift.Core.Loc.GetSubtitle("sub.final_secret"));
                    audio?.Play2D("music_box", 0.8f, 0.9f);
                    yield return new WaitForSeconds(5.5f);
                    CampaignText.Say(
                        "The twelve walk out of the glass, through the walls, toward wherever the dead go.",
                        "बारह काँच से बाहर निकलते हैं, दीवारों के पार, मरे हुए लोगों की ओर।");
                    hd?.AddFear(-40f);
                    yield return new WaitForSeconds(5.5f);
                    CampaignText.Say(
                        "Elias and the survivors ride E-07 down together. The lift counts only living weight.",
                        "एलियस और बचे हुए लोग साथ में E-07 से नीचे आते हैं। लिफ्ट सिर्फ़ जीवित वज़न गिनती है।");
                    yield return new WaitForSeconds(5.5f);
                    CampaignText.Say(
                        "Some floors were never built. They do not need them anymore.",
                        "कुछ मंज़िलें कभी बनी ही नहीं थीं। अब उन्हें उनकी ज़रूरत नहीं।");
                    yield return new WaitForSeconds(5f);
                    CampaignText.Note("ENDING 5 — THE TRUTH (SECRET)",
                        "एंडिंग 5 — सच (गुप्त)", 7f);
                    break;

                default: // --------------------------------------------------- escape
                    CampaignText.Say(
                        "The survivors step out of E-07 into the lobby. Rain. Real rain.",
                        "बचे हुए लोग E-07 से लॉबी में निकलते हैं। बारिश। असली बारिश।");
                    audio?.PlayAmbient("amb_rain", 0.6f);
                    yield return new WaitForSeconds(5f);
                    CampaignText.Say(
                        "Sarah: All units clear. Veyra Heights is empty.",
                        "सारा: सब इकाइयाँ खाली। वेयरा हाइट्स खाली है।");
                    yield return new WaitForSeconds(5f);
                    // …but the building gets the last word
                    hd?.Fire("nonexistent_floor_call");
                    CampaignText.Say(
                        "Behind them, the floor indicator ticks to 13 — with the doors still open.",
                        "पीछे, फ़्लोर इंडिकेटर 13 पर चला जाता है — दरवाज़े अभी भी खुले हैं।");
                    hd?.AddFear(20f);
                    yield return new WaitForSeconds(5.5f);
                    CampaignText.Note("ENDING 1 — THE ESCAPE",
                        "एंडिंग 1 — बचाव", 6f);
                    break;
            }

            yield return new WaitForSeconds(3f);

            if (gm != null)
            {
                // Persist the outcome, then return to the atmospheric menu.
                gm.QuitToMenu();
            }
        }
    }
}
