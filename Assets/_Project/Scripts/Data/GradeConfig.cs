using UnityEngine;

namespace RhythmRogue.Data
{
    /// <summary>
    /// Tuning for accuracy, grades, clear tags and the grade's share of the Beats bonus.
    /// Loaded from Resources/Configs/DefaultGrade, with in-memory defaults if the asset is missing.
    /// </summary>
    [CreateAssetMenu(fileName = "DefaultGrade", menuName = "RhythmRogue/GradeConfig")]
    public class GradeConfig : ScriptableObject
    {
        [Header("Accuracy (how much each judgment counts, like FNF)")]
        [Range(0f, 1f)] public float perfectWeight = 1f;
        [Range(0f, 1f)] public float goodWeight = 0.67f;
        [Range(0f, 1f)] public float badWeight = 0.33f;

        [Header("Grades (lowest accuracy for each; S+ needs every note Perfect)")]
        [Range(0f, 1f)] public float sThreshold = 0.95f;
        [Range(0f, 1f)] public float aThreshold = 0.90f;
        [Range(0f, 1f)] public float bThreshold = 0.80f;
        [Range(0f, 1f)] public float cThreshold = 0.70f;

        [Header("Clear tags")]
        [Tooltip("Most misses that still earn Rough Mix.")]
        [Min(1)] public int roughMixMaxMisses = 9;

        [Header("Relic rewards")]
        [Tooltip("The clear tag a won fight needs before it offers a relic pick. None = every win offers one.")]
        public ClearTag relicRewardTag = ClearTag.PerfectPitch;
        [Tooltip("When on, winning an elite fight always offers a relic pick, whatever the clear tag.")]
        public bool elitesAlwaysGiveRelic = true;
        [Tooltip("When on, beating an area boss offers a relic pick before the area transition. The last area's boss ends the run without one.")]
        public bool bossesAlwaysGiveRelic = true;

        [Header("Clean play heal")]
        [Tooltip("The clear tag a won fight needs to heal the player. None = every win heals.")]
        public ClearTag healTag = ClearTag.CleanTake;
        [Tooltip("Share of max HP healed after a win with that tag or better.")]
        [Range(0f, 1f)] public float healPercent = 0.1f;

        [Header("Encore tokens")]
        [Tooltip("The clear tag a won fight needs for a chance at an Encore token. None = every win can drop one.")]
        public ClearTag encoreTag = ClearTag.CleanTake;
        [Tooltip("Chance that a won fight with that tag or better drops an Encore token.")]
        [Range(0f, 1f)] public float encoreChance = 0.25f;

        [Header("Beats bonus (share of the encounter's performance bonus)")]
        [Range(0f, 1f)] public float sPlusBonus = 1f;
        [Range(0f, 1f)] public float sBonus = 0.8f;
        [Range(0f, 1f)] public float aBonus = 0.6f;
        [Range(0f, 1f)] public float bBonus = 0.4f;
        [Range(0f, 1f)] public float cBonus = 0.2f;
        [Range(0f, 1f)] public float dBonus = 0f;

        private const string ResourcePath = "Configs/DefaultGrade";
        private static GradeConfig _cached;

        /// <summary>The default grade config from Resources, or in-memory defaults when the asset is missing.</summary>
        public static GradeConfig LoadDefault()
        {
            if (_cached != null) return _cached;
            _cached = Resources.Load<GradeConfig>(ResourcePath);
            if (_cached == null)
            {
                _cached = CreateInstance<GradeConfig>();
                Util.GameLog.Warn($"[GradeConfig] No asset at Resources/{ResourcePath}. Using in-memory defaults.");
            }
            return _cached;
        }
    }
}
