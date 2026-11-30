using System;
using System.Collections.Generic;

namespace RhythmRogue.Data
{
    /// <summary>
    /// Everything that persists between runs, saved as JSON by <c>ProfileStore</c>: unlocks,
    /// completed achievements and lifetime stats.
    /// </summary>
    [Serializable]
    public class ProfileData
    {
        /// <summary>Format version. Bump it when the layout changes in a way old saves can't load.</summary>
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;

        /// <summary>Ids of unlocked content. A List because JsonUtility can't serialize a HashSet.</summary>
        public List<string> unlockedIds = new();

        /// <summary>Ids of completed achievements.</summary>
        public List<string> completedAchievements = new();

        /// <summary>Lifetime counters that achievements read.</summary>
        public ProfileStats stats = new();
    }

    /// <summary>Lifetime counters across all runs, saved with the profile.</summary>
    [Serializable]
    public class ProfileStats
    {
        public int fightsWon;
        public int shopPurchases;
        public int enemyNotesBlocked;
        public int bestCombo;

        /// <summary>Unlock ids of every event the player has finished at least once.</summary>
        public List<string> eventsSeen = new();
    }
}
