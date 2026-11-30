using System.Collections.Generic;
using UnityEngine;
using RhythmRogue.Data;
using RhythmRogue.Util;
using RhythmRogue.Util.Events;

namespace RhythmRogue.Core
{
    /// <summary>
    /// Owns the player's permanent unlocks. Answers <see cref="IsUnlocked"/> for the pools,
    /// unlocks content, and saves the profile on every change. Achievements and dev tools
    /// unlock content through here.
    /// </summary>
    public sealed class UnlockService : IUnlockState
    {
        private const string HardTierPath = "Unlocks/HardDifficulty";

        private static UnlockService _instance;

        /// <summary>The shared service, backed by <see cref="ProfileService.Current"/>.</summary>
        public static UnlockService Instance => _instance ??= new UnlockService(ProfileService.Current);

        private readonly ProfileData _profile;
        private readonly HashSet<string> _unlocked;
        private UnlockFlag _hardTier;
        private bool _hardTierLoaded;

        private UnlockService(ProfileData profile)
        {
            _profile = profile;
            _unlocked = new HashSet<string>(profile.unlockedIds);
        }

        // Domain reload can be off in the Editor, so drop the cached instance every play session.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _instance = null;

        /// <inheritdoc/>
        public bool IsUnlocked(IUnlockable item)
        {
            if (item == null) return false;
            return !item.StartsLocked || _unlocked.Contains(item.UnlockId);
        }

        /// <summary>The unlock that gates a difficulty tier, or null when the tier is always open.</summary>
        public IUnlockable TierUnlock(DifficultyTier tier)
        {
            if (tier != DifficultyTier.Hard) return null;
            if (!_hardTierLoaded)
            {
                _hardTier = Resources.Load<UnlockFlag>(HardTierPath);
                _hardTierLoaded = true;
            }
            return _hardTier;
        }

        /// <summary>True if the tier can be picked. A tier without an unlock asset is always open.</summary>
        public bool IsTierUnlocked(DifficultyTier tier)
        {
            IUnlockable gate = TierUnlock(tier);
            return gate == null || IsUnlocked(gate);
        }

        /// <summary>
        /// Permanently unlocks an item and saves. Returns true if it was newly unlocked.
        /// Publishes <see cref="UnlockAcquiredEvent"/> so UI can react.
        /// </summary>
        public bool Unlock(IUnlockable item)
        {
            if (!TryAdd(item)) return false;
            Save();
            Publish(item.UnlockId);
            return true;
        }

        /// <summary>Unlocks several items with a single save. Returns how many were new.</summary>
        public int UnlockMany(IEnumerable<IUnlockable> items)
        {
            var added = new List<string>();
            foreach (var item in items)
                if (TryAdd(item)) added.Add(item.UnlockId);

            if (added.Count == 0) return 0;

            Save();
            foreach (string id in added) Publish(id);
            return added.Count;
        }

        /// <summary>Relocks everything and saves. For testing only.</summary>
        public void ResetAll()
        {
            _unlocked.Clear();
            Save();
            GameLog.Info("[UnlockService] All unlocks reset.");
        }

        private bool TryAdd(IUnlockable item)
        {
            if (item == null || string.IsNullOrEmpty(item.UnlockId))
            {
                GameLog.Warn("[UnlockService] Tried to unlock an item without an unlock id.");
                return false;
            }

            if (!_unlocked.Add(item.UnlockId)) return false;

            GameLog.Info($"[UnlockService] Unlocked {item.UnlockId}.");
            return true;
        }

        private void Save()
        {
            _profile.unlockedIds = new List<string>(_unlocked);
            ProfileService.Save();
        }

        private static void Publish(string id)
        {
            var provider = EventBusProvider.Instance;
            if (provider == null || provider.Bus == null) return;
            provider.Bus.Publish(new UnlockAcquiredEvent { UnlockId = id });
        }
    }
}
