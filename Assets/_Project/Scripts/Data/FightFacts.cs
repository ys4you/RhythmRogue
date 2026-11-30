namespace RhythmRogue.Data
{
    /// <summary>
    /// What happened in one finished fight, as achievement conditions see it. Filled by the
    /// battle's achievement tracker and passed to AchievementService.
    /// </summary>
    public struct FightFacts
    {
        public bool Victory;
        public bool IsBoss;
        public bool IsElite;
        public int Misses;
        public int MaxCombo;
        public int RelicCount;
        public int ShopPurchasesThisRun;
        public DifficultyTier Tier;
        public int EnemyNotesBlocked;

        /// <summary>True if the enemy came back from death this fight (Last Stand).</summary>
        public bool EnemyRevived;

        /// <summary>True if the enemy died before the song's last chorus began.</summary>
        public bool KilledBeforeFinalChorus;

        /// <summary>True if the player hit only Perfects through at least one whole chorus.</summary>
        public bool PerfectChorus;

        /// <summary>True if the player got through at least one counter-attack burst without taking damage.</summary>
        public bool CleanCounterAttack;
    }
}
