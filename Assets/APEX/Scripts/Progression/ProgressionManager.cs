using System;
using System.Collections.Generic;
using UnityEngine;
using Apex.Core;
using Apex.Racing;

namespace Apex.Progression
{
    /// <summary>
    /// Player progression: XP/levels, credits, career completion, best times,
    /// achievements, daily seed. Owns SaveSystem writes for gameplay data.
    /// </summary>
    public class ProgressionManager : PersistentSingleton<ProgressionManager>
    {
        public SaveData Save => SaveSystem.Data;

        public event Action<int, int> CreditsChanged; // (credits, delta)
        public event Action<int> LevelUp;              // new level
        public event Action<string> AchievementUnlocked;

        private readonly Dictionary<string, AchievementDef> _achievements =
            new Dictionary<string, AchievementDef>();

        protected override void OnSingletonAwake()
        {
            RegisterAchievements();
        }

        public void SubmitRaceResult(RaceConfig cfg, int playerPosition, bool won,
            int score, float raceTime, bool abandoned)
        {
            var payout = RewardsCalculator.Compute(cfg, playerPosition, won, score, raceTime, abandoned);
            var s = Save;

            AddCredits(payout.Credits);
            AddXp(payout.Xp);
            s.Profile.TotalRaces++;
            if (won) s.Profile.TotalWins++;

            if (!abandoned)
            {
                if (!s.Career.CompletedEventIds.Contains(cfg.EventId))
                    s.Career.CompletedEventIds.Add(cfg.EventId);

                if (cfg.Mode == RaceMode.TimeTrial)
                {
                    if (!s.Career.BestTimes.TryGetValue(cfg.EventId, out float best) || raceTime < best)
                        s.Career.BestTimes[cfg.EventId] = raceTime;
                }
                if (cfg.Mode == RaceMode.DriftChallenge || cfg.Mode == RaceMode.NitroChallenge)
                {
                    if (!s.Career.BestScores.TryGetValue(cfg.EventId, out int bs) || score > bs)
                        s.Career.BestScores[cfg.EventId] = score;
                }
                if (cfg.Mode == RaceMode.RivalShowdown && won
                    && cfg.RivalIds != null && cfg.RivalIds.Length > 0)
                {
                    foreach (var r in cfg.RivalIds)
                        if (!s.Career.DefeatedRivals.Contains(r))
                            s.Career.DefeatedRivals.Add(r);
                }
                if (cfg.Mode == RaceMode.Championship)
                    s.Career.ChampionshipPoints += RaceRules.PointsForPosition(playerPosition, 8);
            }

            CheckAchievements(cfg, playerPosition, won, score);
            SaveSystem.Save();
            EventBus.Publish(new RewardEvent
            {
                Credits = payout.Credits, Xp = payout.Xp,
                Reason = won ? "Victory" : "Finished"
            });
        }

        public void AddCredits(int amount)
        {
            Save.Profile.Credits = Mathf.Max(0, Save.Profile.Credits + amount);
            CreditsChanged?.Invoke(Save.Profile.Credits, amount);
        }

        public bool SpendCredits(int amount)
        {
            if (Save.Profile.Credits < amount) return false;
            AddCredits(-amount);
            SaveSystem.Save();
            return true;
        }

        public void AddXp(int amount)
        {
            var p = Save.Profile;
            p.Xp += amount;
            while (p.Level < 50 && p.Xp >= RewardsCalculator.XpForLevel(p.Level + 1))
            {
                p.Xp -= RewardsCalculator.XpForLevel(p.Level + 1);
                p.Level++;
                AddCredits(2000); // level bonus
                LevelUp?.Invoke(p.Level);
            }
        }

        public void RecordTopSpeed(float kmh)
        {
            if (kmh > Save.Profile.BestTopSpeedKmh)
            {
                Save.Profile.BestTopSpeedKmh = kmh;
                if (kmh >= 300f) Unlock("SPEED_300");
                if (kmh >= 340f) Unlock("SPEED_340");
            }
        }

        public int DailySeedUtc()
        {
            var today = DateTime.UtcNow.Date;
            return today.Year * 10000 + today.Month * 100 + today.Day;
        }

        public bool DailyAvailable()
        {
            string today = DateTime.UtcNow.Date.ToString("yyyy-MM-dd");
            return Save.LastDailyClaimUtc != today;
        }

        public void ClaimDaily() => Save.LastDailyClaimUtc = DateTime.UtcNow.Date.ToString("yyyy-MM-dd");

        public void FlushPendingSave() => SaveSystem.Save();

        // ---- Achievements ----

        private struct AchievementDef
        {
            public string Id;
            public string Title;
            public int CreditBonus;
        }

        private void RegisterAchievements()
        {
            Add("FIRST_RACE", "Finish your first race", 500);
            Add("FIRST_WIN", "Win your first race", 1500);
            Add("SPEED_300", "Reach 300 km/h", 1000);
            Add("SPEED_340", "Reach 340 km/h", 2500);
            Add("DRIFT_50K", "Score 50,000 drift points in one event", 1500);
            Add("RIVAL_DOWN", "Defeat a rival in a showdown", 2000);
            Add("CHAMPION", "Complete a championship event", 2000);
            Add("COLLECTOR_5", "Own 5 vehicles", 3000);
            Add("BOSS_SLAYER", "Defeat APEX PRIME", 10000);
        }

        private void Add(string id, string title, int bonus)
            => _achievements[id] = new AchievementDef { Id = id, Title = title, CreditBonus = bonus };

        private void CheckAchievements(RaceConfig cfg, int pos, bool won, int score)
        {
            if (Save.Profile.TotalRaces >= 1) Unlock("FIRST_RACE");
            if (won) Unlock("FIRST_WIN");
            if (score >= 50000) Unlock("DRIFT_50K");
            if (cfg.Mode == RaceMode.RivalShowdown && won) Unlock("RIVAL_DOWN");
            if (cfg.Mode == RaceMode.Championship) Unlock("CHAMPION");
            if (cfg.Mode == RaceMode.FinalBoss && won) Unlock("BOSS_SLAYER");
            if (Save.Garage.Owned.Count >= 5) Unlock("COLLECTOR_5");
        }

        public void Unlock(string id)
        {
            if (Save.Achievements.UnlockedIds.Contains(id)) return;
            if (!_achievements.TryGetValue(id, out var def)) return;
            Save.Achievements.UnlockedIds.Add(id);
            AddCredits(def.CreditBonus);
            AchievementUnlocked?.Invoke(def.Title);
        }
    }
}
