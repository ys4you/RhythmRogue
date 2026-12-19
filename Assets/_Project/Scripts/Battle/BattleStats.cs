using RhythmRogue.Data;

namespace RhythmRogue.Battle
{
    /// <summary>
    /// Results from a completed battle. Stored by BattleManager,
    /// read by the run summary screen (PROTO-022).
    /// </summary>
    public class BattleStats
    {
        /// <summary>Whether the player won.</summary>
        public bool Victory;

        /// <summary>Player HP remaining after battle.</summary>
        public int PlayerHPRemaining;

        /// <summary>Enemy HP remaining (0 if won).</summary>
        public int EnemyHPRemaining;

        /// <summary>Highest combo achieved.</summary>
        public int MaxCombo;

        /// <summary>Number of combo resets (misses that broke a streak).</summary>
        public int ComboResets;

        /// <summary>Weighted accuracy 0.0-1.0, like FNF (see GradeCalculator).</summary>
        public float Accuracy;

        /// <summary>Total notes in the chart.</summary>
        public int TotalNotes;

        /// <summary>Notes successfully hit (not missed).</summary>
        public int NotesHit;

        /// <summary>Enemy name for display.</summary>
        public string EnemyName;

        /// <summary>Whether this was a boss fight.</summary>
        public bool WasBoss;

        /// <summary>Letter grade for the fight.</summary>
        public Grade Grade;

        /// <summary>Clear tag for the fight (Perfect Pitch, Clean Take, Rough Mix or none).</summary>
        public ClearTag Tag;

        /// <summary>Judgment counts.</summary>
        public int PerfectCount, GoodCount, BadCount, MissCount;

        /// <summary>Average timing offset of the player's hits in ms: negative is early, positive is late.</summary>
        public float AverageOffsetMs;

        /// <summary>Beats paid for a win (0 on a loss), already including the grade bonus and relics.</summary>
        public int BeatsAward;

        /// <summary>The part of <see cref="BeatsAward"/> that came from the grade.</summary>
        public int BeatsGradeBonus;

        /// <summary>True when the win offers a relic pick (by default an elite or a Perfect Pitch).</summary>
        public bool EarnedRelic;

        /// <summary>HP healed for clean play (by default a Clean Take or better), applied when the battle is left.</summary>
        public int HealAward;

        /// <summary>Encore tokens dropped for clean play (by default a 25% chance on a Clean Take or better).</summary>
        public int EncoreAward;
    }
}
