using System;
using UnityEngine;

namespace RhythmRogue.Data
{
    /// <summary>Lifetime counters a Stat condition can read.</summary>
    public enum LifetimeStat { FightsWon, ShopPurchases, EnemyNotesBlocked, DistinctEvents, BestCombo }

    /// <summary>
    /// What it takes to earn an achievement: either a lifetime stat reaching an amount, or one
    /// fight that meets every ticked requirement. Plain data, authored in the Inspector.
    /// </summary>
    [Serializable]
    public class AchievementCondition
    {
        public enum ConditionKind { Stat, Fight }

        [Tooltip("Stat: a lifetime counter reaches Amount. Fight: one fight meets every ticked requirement.")]
        public ConditionKind Kind = ConditionKind.Stat;

        [Header("Stat")]
        public LifetimeStat Stat = LifetimeStat.FightsWon;
        [Min(1)] public int Amount = 1;

        [Header("Fight requirements")]
        [Tooltip("Off for challenges that count even in a lost fight.")]
        public bool RequireWin = true;
        public bool RequireBoss;
        public bool RequireElite;
        public bool RequireNoMisses;
        public bool RequireNoRelics;
        public bool RequireNoShopPurchases;
        public bool RequireHardTier;
        public bool RequireNoEnemyRevive;
        public bool RequireKillBeforeFinalChorus;
        public bool RequirePerfectChorus;
        public bool RequireCleanCounterAttack;

        /// <summary>True if the lifetime stats meet a Stat condition. Always false for Fight conditions.</summary>
        public bool IsMetBy(ProfileStats stats)
        {
            if (Kind != ConditionKind.Stat || stats == null) return false;
            return Read(stats) >= Amount;
        }

        /// <summary>True if the fight meets every ticked requirement. Always false for Stat conditions.</summary>
        public bool IsMetBy(in FightFacts f)
        {
            if (Kind != ConditionKind.Fight) return false;
            if (RequireWin && !f.Victory) return false;
            if (RequireBoss && !f.IsBoss) return false;
            if (RequireElite && !f.IsElite) return false;
            if (RequireNoMisses && f.Misses > 0) return false;
            if (RequireNoRelics && f.RelicCount > 0) return false;
            if (RequireNoShopPurchases && f.ShopPurchasesThisRun > 0) return false;
            if (RequireHardTier && f.Tier != DifficultyTier.Hard) return false;
            if (RequireNoEnemyRevive && f.EnemyRevived) return false;
            if (RequireKillBeforeFinalChorus && !f.KilledBeforeFinalChorus) return false;
            if (RequirePerfectChorus && !f.PerfectChorus) return false;
            if (RequireCleanCounterAttack && !f.CleanCounterAttack) return false;
            return true;
        }

        /// <summary>Progress such as "12/25" for Stat conditions, or empty for Fight conditions.</summary>
        public string Progress(ProfileStats stats)
        {
            if (Kind != ConditionKind.Stat || stats == null) return "";
            return $"{Mathf.Min(Read(stats), Amount)}/{Amount}";
        }

        private int Read(ProfileStats s) => Stat switch
        {
            LifetimeStat.FightsWon => s.fightsWon,
            LifetimeStat.ShopPurchases => s.shopPurchases,
            LifetimeStat.EnemyNotesBlocked => s.enemyNotesBlocked,
            LifetimeStat.DistinctEvents => s.eventsSeen != null ? s.eventsSeen.Count : 0,
            LifetimeStat.BestCombo => s.bestCombo,
            _ => 0
        };
    }
}
