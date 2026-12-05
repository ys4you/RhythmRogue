using System;
using System.Collections.Generic;
using UnityEngine;

namespace RhythmRogue.Data
{
    /// <summary>
    /// One entry of an enemy's chart signature: makes fragments of a family more (or less) likely.
    /// Only changes which eligible fragment is picked; difficulty and density rules still apply.
    /// </summary>
    [Serializable]
    public struct PatternFamilyBias
    {
        [Tooltip("NotePattern familyId, e.g. jack, burst, pulse.")]
        public string familyId;

        [Tooltip("Weight multiplier. 2 = twice as likely, 0.5 = half as likely, 1 = no change.")]
        [Min(0f)] public float multiplier;

        public PatternFamilyBias(string familyId, float multiplier)
        {
            this.familyId = familyId;
            this.multiplier = multiplier;
        }

        /// <summary>Combined multiplier for a family across a bias list. 1 when nothing matches.</summary>
        public static float For(IReadOnlyList<PatternFamilyBias> biases, string family)
        {
            if (biases == null || string.IsNullOrEmpty(family)) return 1f;

            float result = 1f;
            for (int i = 0; i < biases.Count; i++)
                if (biases[i].familyId == family) result *= biases[i].multiplier;
            return result;
        }
    }
}
