namespace RhythmRogue.Data
{
    /// <summary>
    /// Aggregated relic bonuses computed at battle start.
    /// 
    /// Pure data snapshot — computed once by RelicEffectAggregator,
    /// distributed to gameplay systems by BattleManager. No system
    /// knows about individual RelicData or RelicEffect — they just
    /// receive numeric bonuses.
    /// 
    /// Additive effects sum (two +5ms window relics = +10ms).
    /// Multiplicative effects multiply (two 1.25x currency = 1.5625x).
    /// </summary>
    public readonly struct RelicModifiers
    {
        /// <summary>Added to the Perfect timing window (ms). Additive.</summary>
        public readonly float BonusPerfectWindowMs;

        /// <summary>Bonus damage on Perfect hits. Additive.</summary>
        public readonly float BonusPerfectDamage;

        /// <summary>Added to combo multiplier rate per hit. Additive.</summary>
        public readonly float ComboRateBoost;

        /// <summary>Added to combo multiplier cap. Additive.</summary>
        public readonly float ComboCapBoost;

        /// <summary>HP healed at combo milestones. Additive (stacks).</summary>
        public readonly int HealOnMilestoneHP;

        /// <summary>Flat damage reduction on Miss. Additive.</summary>
        public readonly int MissDamageReduction;

        /// <summary>Currency earned multiplier. Multiplicative (base 1.0).</summary>
        public readonly float CurrencyMultiplier;

        /// <summary>Shield charges per battle that absorb Miss damage (non-final halve, final blocks). Additive.</summary>
        public readonly int MissShieldCharges;
        /// <summary>Base damage per on-beat scratch during a hold (Scratch relic). 0 = no scratching. Additive.</summary>
        public readonly int ScratchDamage;
        /// <summary>Beat grid scratches must land on, in beats. Smallest wins.</summary>
        public readonly float ScratchGridBeats;
        /// <summary>Timing window around the grid for an on-beat scratch (ms). Largest wins.</summary>
        public readonly float ScratchWindowMs;
        /// <summary>Extra damage per scratch in a row during one hold. Additive.</summary>
        public readonly int ScratchStreakBonus;
        /// <summary>Scratches in a row after which the streak stops growing. Largest wins.</summary>
        public readonly int ScratchMaxStreak;
        /// <summary>Multiplies all damage dealt to the enemy. Multiplicative (base 1.0).</summary>
        public readonly float DamageMultiplier;
        /// <summary>Distance above the receptor (world units) where notes start to fade. 0 = no fade. Largest wins.</summary>
        public readonly float GhostFadeStart;
        /// <summary>Distance above the receptor (world units) where notes are fully gone. Largest wins.</summary>
        public readonly float GhostFadeEnd;

        /// <summary>Hits needed to charge Mic Snatch. 0 = not held.</summary>
        public readonly int MicSnatchHits;
        /// <summary>The most of an enemy turn one Mic Snatch takes, in beats.</summary>
        public readonly float MicSnatchMaxBeats;

        /// <summary>Whether any relics are active at all.</summary>
        public bool HasAnyEffect =>
            BonusPerfectWindowMs != 0f ||
            BonusPerfectDamage != 0f ||
            ComboRateBoost != 0f ||
            ComboCapBoost != 0f ||
            HealOnMilestoneHP != 0 ||
            MissDamageReduction != 0 ||
            CurrencyMultiplier != 1f ||
            MissShieldCharges != 0 ||
            ScratchDamage != 0 ||
            DamageMultiplier != 1f ||
            GhostFadeStart > 0f ||
            MicSnatchHits > 0;

        public RelicModifiers(
            float bonusPerfectWindowMs,
            float bonusPerfectDamage,
            float comboRateBoost,
            float comboCapBoost,
            int healOnMilestoneHP,
            int missDamageReduction,
            float currencyMultiplier,
            int missShieldCharges,
            int scratchDamage = 0,
            float scratchGridBeats = 0f,
            float scratchWindowMs = 0f,
            int scratchStreakBonus = 0,
            int scratchMaxStreak = 0,
            float damageMultiplier = 1f,
            float ghostFadeStart = 0f,
            float ghostFadeEnd = 0f,
            int micSnatchHits = 0,
            float micSnatchMaxBeats = 0f)
        {
            MicSnatchHits = micSnatchHits;
            MicSnatchMaxBeats = micSnatchMaxBeats;
            BonusPerfectWindowMs = bonusPerfectWindowMs;
            BonusPerfectDamage = bonusPerfectDamage;
            ComboRateBoost = comboRateBoost;
            ComboCapBoost = comboCapBoost;
            HealOnMilestoneHP = healOnMilestoneHP;
            MissDamageReduction = missDamageReduction;
            CurrencyMultiplier = currencyMultiplier;
            MissShieldCharges = missShieldCharges;
            ScratchDamage = scratchDamage;
            ScratchGridBeats = scratchGridBeats;
            ScratchWindowMs = scratchWindowMs;
            ScratchStreakBonus = scratchStreakBonus;
            ScratchMaxStreak = scratchMaxStreak;
            DamageMultiplier = damageMultiplier;
            GhostFadeStart = ghostFadeStart;
            GhostFadeEnd = ghostFadeEnd;
        }

        /// <summary>No bonuses. Used when no relics are active.</summary>
        public static readonly RelicModifiers None = new(0f, 0f, 0f, 0f, 0, 0, 1f, 0);

        public override string ToString()
        {
            if (!HasAnyEffect) return "[No relic effects]";

            return $"[Relics: " +
                   (BonusPerfectWindowMs != 0f ? $"PerfWin+{BonusPerfectWindowMs}ms " : "") +
                   (BonusPerfectDamage != 0f ? $"PerfDmg+{BonusPerfectDamage} " : "") +
                   (ComboRateBoost != 0f ? $"Rate+{ComboRateBoost} " : "") +
                   (ComboCapBoost != 0f ? $"Cap+{ComboCapBoost} " : "") +
                   (HealOnMilestoneHP != 0 ? $"MileHP+{HealOnMilestoneHP} " : "") +
                   (MissDamageReduction != 0 ? $"MissRed-{MissDamageReduction} " : "") +
                   (CurrencyMultiplier != 1f ? $"Curr×{CurrencyMultiplier:F2} " : "") +
                   (MissShieldCharges != 0 ? $"Shield×{MissShieldCharges} " : "") +
                   (ScratchDamage != 0 ? $"Scratch{ScratchDamage} " : "") +
                   (DamageMultiplier != 1f ? $"Dmg×{DamageMultiplier:F2} " : "") +
                   (GhostFadeStart > 0f ? "Ghost " : "") +
                   (MicSnatchHits > 0 ? "MicSnatch" : "") +
                   "]";
        }
    }
}
