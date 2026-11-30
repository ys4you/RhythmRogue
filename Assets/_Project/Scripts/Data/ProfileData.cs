using System;
using System.Collections.Generic;

namespace RhythmRogue.Data
{
    /// <summary>
    /// Everything that persists between runs, saved as JSON by <c>ProfileStore</c>.
    /// Unlocks only for now; achievements and lifetime stats get added here later.
    /// </summary>
    [Serializable]
    public class ProfileData
    {
        /// <summary>Format version. Bump it when the layout changes so old saves can be migrated.</summary>
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;

        /// <summary>Ids of unlocked content. A List because JsonUtility can't serialize a HashSet.</summary>
        public List<string> unlockedIds = new();
    }
}
