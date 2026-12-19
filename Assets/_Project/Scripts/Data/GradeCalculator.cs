using UnityEngine;
using RhythmRogue.Util.Random;

namespace RhythmRogue.Data
{
    /// <summary>A fight's grading at one moment: accuracy (0 to 1), letter grade and clear tag.</summary>
    public readonly struct GradeResult
    {
        public readonly float Accuracy;
        public readonly Grade Grade;
        public readonly ClearTag Tag;
        public readonly int JudgedNotes;

        public GradeResult(float accuracy, Grade grade, ClearTag tag, int judgedNotes)
        {
            Accuracy = accuracy;
            Grade = grade;
            Tag = tag;
            JudgedNotes = judgedNotes;
        }

        /// <summary>True once at least one note has been judged (before that the HUD shows "-").</summary>
        public bool HasNotes => JudgedNotes > 0;
    }

    /// <summary>
    /// Turns judgment counts into accuracy, a grade and a clear tag. Pure functions, numbers from GradeConfig.
    /// Accuracy works like FNF: each note scores its judgment's weight (Perfect 1, Good 0.67, Bad 0.33,
    /// Miss 0) and accuracy is the average, so all Perfect is 100% and all missed is 0%.
    /// </summary>
    public static class GradeCalculator
    {
        /// <summary>Accuracy, grade and tag for these counts. No notes yet gives 100%, S+ and no tag.</summary>
        public static GradeResult Evaluate(int perfect, int good, int bad, int miss, GradeConfig config = null)
        {
            config ??= GradeConfig.LoadDefault();
            int total = perfect + good + bad + miss;
            float accuracy = Accuracy(perfect, good, bad, miss, config);
            return new GradeResult(accuracy, GradeFor(accuracy, perfect, total, config), TagFor(perfect, good, bad, miss, config), total);
        }

        /// <summary>Weighted accuracy in 0..1. 1 when no notes have been judged.</summary>
        public static float Accuracy(int perfect, int good, int bad, int miss, GradeConfig config)
        {
            int total = perfect + good + bad + miss;
            if (total <= 0) return 1f;
            float points = perfect * config.perfectWeight + good * config.goodWeight + bad * config.badWeight;
            return Mathf.Clamp01(points / total);
        }

        /// <summary>The letter grade for an accuracy. S+ only when every judged note is Perfect.</summary>
        public static Grade GradeFor(float accuracy, int perfect, int total, GradeConfig config)
        {
            if (total <= 0 || perfect == total) return Grade.SPlus;
            if (accuracy >= config.sThreshold) return Grade.S;
            if (accuracy >= config.aThreshold) return Grade.A;
            if (accuracy >= config.bThreshold) return Grade.B;
            if (accuracy >= config.cThreshold) return Grade.C;
            return Grade.D;
        }

        /// <summary>
        /// The clear tag for these counts. With no notes judged (only possible with dev commands such as "win")
        /// nothing was missed or off, so it counts as a Perfect Pitch, matching the S+ grade.
        /// </summary>
        public static ClearTag TagFor(int perfect, int good, int bad, int miss, GradeConfig config)
        {
            if (perfect + good + bad + miss <= 0) return ClearTag.PerfectPitch;
            if (miss == 0) return good == 0 && bad == 0 ? ClearTag.PerfectPitch : ClearTag.CleanTake;
            return miss <= config.roughMixMaxMisses ? ClearTag.RoughMix : ClearTag.None;
        }

        /// <summary>
        /// True when a won fight offers a relic pick: always for an elite (GradeConfig.elitesAlwaysGiveRelic),
        /// otherwise when the clear tag reaches GradeConfig.relicRewardTag.
        /// </summary>
        public static bool EarnsRelic(ClearTag tag, bool isElite = false, GradeConfig config = null)
        {
            config ??= GradeConfig.LoadDefault();
            if (isElite && config.elitesAlwaysGiveRelic) return true;
            return config.relicRewardTag == ClearTag.None || tag >= config.relicRewardTag;
        }

        /// <summary>
        /// HP healed after a won fight with this clear tag (see GradeConfig.healTag and healPercent), capped at the
        /// HP the player is missing. 0 when the tag doesn't qualify or the player is at full HP.
        /// </summary>
        public static int CleanPlayHeal(ClearTag tag, int currentHP, int maxHP, GradeConfig config = null)
        {
            config ??= GradeConfig.LoadDefault();
            if (config.healTag != ClearTag.None && tag < config.healTag) return 0;
            int heal = Mathf.Max(1, Mathf.RoundToInt(maxHP * config.healPercent));
            return Mathf.Clamp(heal, 0, Mathf.Max(0, maxHP - currentHP));
        }

        /// <summary>
        /// Encore tokens a won fight with this clear tag drops: 1 when the tag reaches GradeConfig.encoreTag and the
        /// roll hits GradeConfig.encoreChance, otherwise 0.
        /// </summary>
        public static int EncoreDrop(ClearTag tag, ISeededRandom rng, GradeConfig config = null)
        {
            config ??= GradeConfig.LoadDefault();
            if (rng == null || (config.encoreTag != ClearTag.None && tag < config.encoreTag)) return 0;
            return rng.Chance(config.encoreChance) ? 1 : 0;
        }

        /// <summary>The grade's share (0..1) of an encounter's performance bonus in Beats.</summary>
        public static float BonusShare(Grade grade, GradeConfig config = null)
        {
            config ??= GradeConfig.LoadDefault();
            return grade switch
            {
                Grade.SPlus => config.sPlusBonus,
                Grade.S => config.sBonus,
                Grade.A => config.aBonus,
                Grade.B => config.bBonus,
                Grade.C => config.cBonus,
                _ => config.dBonus
            };
        }

        /// <summary>How a grade is written on screen, e.g. "S+".</summary>
        public static string Label(Grade grade) => grade == Grade.SPlus ? "S+" : grade.ToString();

        /// <summary>How a clear tag is written on screen. Empty for None.</summary>
        public static string Label(ClearTag tag) => tag switch
        {
            ClearTag.PerfectPitch => "PERFECT PITCH",
            ClearTag.CleanTake => "CLEAN TAKE",
            ClearTag.RoughMix => "ROUGH MIX",
            _ => ""
        };
    }
}
