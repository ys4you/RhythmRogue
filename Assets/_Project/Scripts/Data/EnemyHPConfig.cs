using UnityEngine;

namespace RhythmRogue.Data
{
    /// <summary>
    /// How enemy HP is sized from the song. The battle plays the chart through with a reference
    /// player and sets HP so that player kills the enemy at a set point in the song. Player damage
    /// never changes; only HP does. Relics are left out, so damage relics still shorten fights.
    /// Loaded from Resources/Configs/DefaultEnemyHP when not assigned.
    /// </summary>
    [CreateAssetMenu(fileName = "EnemyHPConfig", menuName = "RhythmRogue/EnemyHPConfig")]
    public sealed class EnemyHPConfig : ScriptableObject
    {
        [Tooltip("Off = the old HP from the Area (base HP, depth gain, boss HP).")]
        public bool sizeHPFromSong = true;

        [Header("Target")]
        [Tooltip("Point in the song (0 to 1) where the reference player kills the enemy. Better " +
                 "players kill earlier, weaker players later or not at all. For a boss with Last " +
                 "Stand this is the final kill, revive included.")]
        [Range(0.3f, 1f)] public float killAtSongFraction = 0.85f;

        [Header("Reference player")]
        [Tooltip("Share of notes the reference player hits. The rest are misses, which break the combo.")]
        [Range(0.5f, 1f)] public float hitRate = 0.92f;

        [Tooltip("Share of those hits that are Perfect. The rest are Good.")]
        [Range(0f, 1f)] public float perfectShare = 0.6f;
    }
}
