using System.Collections.Generic;
using UnityEngine;
using RhythmRogue.Data;
using RhythmRogue.Util;
using RhythmRogue.Util.Events;

namespace RhythmRogue.Core
{
    /// <summary>
    /// Keeps lifetime stats, checks every achievement whenever something is reported, and grants
    /// rewards through <see cref="UnlockService"/>. Saves the profile after every report.
    /// </summary>
    public sealed class AchievementService
    {
        private static AchievementService _instance;

        /// <summary>The shared service. Loads the achievement list from Resources on first use.</summary>
        public static AchievementService Instance =>
            _instance ??= new AchievementService(ProfileService.Current, AchievementList.Load());

        private readonly ProfileData _profile;
        private readonly HashSet<string> _completed;
        private readonly List<AchievementData> _all = new();

        private AchievementService(ProfileData profile, AchievementList list)
        {
            _profile = profile;
            _completed = new HashSet<string>(profile.completedAchievements);

            if (list == null)
            {
                GameLog.Warn("[AchievementService] No AchievementList in Resources. " +
                             "Run RhythmRogue > Create Starter Achievements in the editor.");
                return;
            }

            foreach (var a in list.achievements)
                if (a != null) _all.Add(a);
        }

        // Domain reload can be off in the Editor, so drop the cached instance every play session.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _instance = null;

        /// <summary>Every achievement, in display order.</summary>
        public IReadOnlyList<AchievementData> All => _all;

        /// <summary>The lifetime counters achievements read.</summary>
        public ProfileStats Stats => _profile.stats;

        /// <summary>How many achievements are complete.</summary>
        public int CompletedCount
        {
            get
            {
                int n = 0;
                foreach (var a in _all) if (IsCompleted(a)) n++;
                return n;
            }
        }

        /// <summary>True if the achievement has been earned.</summary>
        public bool IsCompleted(AchievementData a) => a != null && _completed.Contains(a.id);

        /// <summary>The achievement that unlocks this item, or null if none does.</summary>
        public AchievementData FindByReward(IUnlockable item)
        {
            if (item == null) return null;
            foreach (var a in _all)
            {
                IUnlockable reward = a.Reward;
                if (reward != null && reward.UnlockId == item.UnlockId) return a;
            }
            return null;
        }

        /// <summary>Records a finished fight in the lifetime stats, then checks every achievement.</summary>
        public void ReportFight(FightFacts facts)
        {
            ProfileStats s = _profile.stats;
            if (facts.Victory) s.fightsWon++;
            if (facts.MaxCombo > s.bestCombo) s.bestCombo = facts.MaxCombo;
            s.enemyNotesBlocked += facts.EnemyNotesBlocked;
            CheckAll(facts);
        }

        /// <summary>Records a shop purchase, then checks every achievement.</summary>
        public void ReportShopPurchase()
        {
            _profile.stats.shopPurchases++;
            CheckAll(null);
        }

        /// <summary>Records a finished event by its unlock id, then checks every achievement.</summary>
        public void ReportEventSeen(string eventId)
        {
            if (string.IsNullOrEmpty(eventId)) return;
            if (!_profile.stats.eventsSeen.Contains(eventId)) _profile.stats.eventsSeen.Add(eventId);
            CheckAll(null);
        }

        /// <summary>Completes an achievement and grants its reward. Returns true if it was newly completed.</summary>
        public bool Complete(AchievementData a)
        {
            if (!MarkComplete(a)) return false;
            ProfileService.Save();
            Announce(a);
            return true;
        }

        /// <summary>Clears achievements, stats and unlocks for a fresh profile. For testing only.</summary>
        public void ResetAll()
        {
            _completed.Clear();
            _profile.completedAchievements.Clear();
            _profile.stats = new ProfileStats();
            UnlockService.Instance.ResetAll();
            GameLog.Info("[AchievementService] Achievements, stats and unlocks reset.");
        }

        private void CheckAll(FightFacts? fight)
        {
            List<AchievementData> newlyDone = null;
            foreach (var a in _all)
            {
                if (IsCompleted(a) || a.condition == null) continue;

                bool met = a.condition.IsMetBy(_profile.stats)
                           || (fight.HasValue && a.condition.IsMetBy(fight.Value));
                if (!met || !MarkComplete(a)) continue;

                newlyDone ??= new List<AchievementData>();
                newlyDone.Add(a);
            }

            ProfileService.Save();
            if (newlyDone == null) return;
            foreach (var a in newlyDone) Announce(a);
        }

        private bool MarkComplete(AchievementData a)
        {
            if (a == null || string.IsNullOrEmpty(a.id) || !_completed.Add(a.id)) return false;

            _profile.completedAchievements.Add(a.id);
            IUnlockable reward = a.Reward;
            if (reward != null) UnlockService.Instance.Unlock(reward);

            GameLog.Info($"[AchievementService] Completed {a.id}" +
                         (reward != null ? $", unlocked {reward.UnlockId}." : "."));
            return true;
        }

        private static void Announce(AchievementData a)
        {
            var provider = EventBusProvider.Instance;
            if (provider == null || provider.Bus == null) return;

            IUnlockable reward = a.Reward;
            provider.Bus.Publish(new AchievementUnlockedEvent
            {
                AchievementId = a.id,
                Title = a.title,
                RewardName = reward != null ? reward.UnlockName : ""
            });
        }
    }
}
