using System.Collections.Generic;
using UnityEngine;

namespace RhythmRogue.Data
{
    /// <summary>
    /// Every achievement in the game, in display order. Lives in a Resources folder so systems
    /// can load it without scene wiring.
    /// </summary>
    [CreateAssetMenu(fileName = "AchievementList", menuName = "RhythmRogue/Data/Achievement List")]
    public class AchievementList : ScriptableObject
    {
        /// <summary>Resources path the game loads this list from.</summary>
        public const string ResourcePath = "AchievementList";

        public List<AchievementData> achievements = new();

        /// <summary>Loads the list from Resources. Returns null if it doesn't exist yet.</summary>
        public static AchievementList Load() => Resources.Load<AchievementList>(ResourcePath);
    }
}
