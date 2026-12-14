using UnityEngine;

namespace RhythmRogue.Data
{
    /// <summary>
    /// A meter a boss shows under its HP bar, moved by how the player plays (the Mayor's Approval,
    /// later Ritual progress, Sugar rush, Lucidity). Pure config: the battle keeps the live value,
    /// so this asset is never changed at runtime. Boss rules read the value to decide what to do.
    /// </summary>
    [CreateAssetMenu(fileName = "BossMeter", menuName = "RhythmRogue/Boss Meter", order = 35)]
    public sealed class BossMeter : ScriptableObject
    {
        [Header("Display")]
        [Tooltip("Label next to the bar, e.g. 'Approval'.")]
        public string displayName = "Approval";

        public Color fillColor = new(0.941f, 0.808f, 0.431f);

        [Tooltip("Marks drawn on the bar (0 to 1). Crossing one plays a sound cue. Keep them in line " +
                 "with the meter ranges on the boss's rules so the marks show where they change.")]
        public float[] marks = { 0.35f, 0.75f };

        [Header("Movement")]
        [Range(0f, 1f)] public float startValue = 0.5f;

        [Tooltip("Added to the meter per judgment. Keep these small: the bar should move slowly, " +
                 "so the player can choose when to glance at it.")]
        [Range(-0.1f, 0.1f)] public float perPerfect = -0.005f;
        [Range(-0.1f, 0.1f)] public float perGood = -0.004f;
        [Range(-0.1f, 0.1f)] public float perBad = -0.002f;
        [Range(-0.1f, 0.1f)] public float perMiss = 0.025f;

        [Header("Sound cues")]
        [Tooltip("Played when the meter rises past a mark (for the Mayor: the crowd cheers him on).")]
        public AudioClip riseSound;

        [Tooltip("Played when the meter falls past a mark (for the Mayor: the crowd boos him).")]
        public AudioClip fallSound;

        [Range(0f, 1f)] public float cueVolume = 0.8f;

        /// <summary>How much one judgment moves the meter. Grade: 0 Perfect, 1 Good, 2 Bad, 3 Miss.</summary>
        public float DeltaFor(int grade) => grade switch
        {
            ModifierJudgment.Perfect => perPerfect,
            ModifierJudgment.Good => perGood,
            ModifierJudgment.Bad => perBad,
            _ => perMiss
        };
    }
}
