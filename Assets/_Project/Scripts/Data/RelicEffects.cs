using System;
using UnityEngine;

namespace RhythmRogue.Data
{
    // The concrete relic effects. Each is a small, self-describing unit: its fields ARE its
    // parameters (named for what they do), and it knows how to contribute to battle modifiers
    // and/or act on pickup, plus how to describe itself to a designer. Adding one here makes it
    // appear in the relic inspector's Add Effect menu and in the aggregator automatically.
    //
    // Stat effects (most) override Contribute(). Pickup effects (Max HP) override OnAcquired().

    [Serializable]
    public sealed class WiderPerfectWindowEffect : RelicEffectDef
    {
        [Tooltip("Milliseconds added to the Perfect timing window.")]
        public float bonusMilliseconds = 5f;

        public override string DisplayName => "Wider Perfect Window";
        public override string ShortValue => bonusMilliseconds != 0f ? $"+{bonusMilliseconds:0.##}ms" : "";
        public override string Describe() => $"Widens the Perfect timing window by {bonusMilliseconds:0.##} ms.";
        public override void Contribute(RelicModifiersBuilder b) => b.BonusPerfectWindowMs += bonusMilliseconds;
    }

    [Serializable]
    public sealed class BonusPerfectDamageEffect : RelicEffectDef
    {
        [Tooltip("Extra damage added to each Perfect hit.")]
        public float bonusDamage = 2f;

        public override string DisplayName => "Bonus Perfect Damage";
        public override string ShortValue => bonusDamage != 0f ? $"+{bonusDamage:0.##} dmg" : "";
        public override string Describe() => $"Perfect hits deal {bonusDamage:0.##} extra damage.";
        public override void Contribute(RelicModifiersBuilder b) => b.BonusPerfectDamage += bonusDamage;
    }

    [Serializable]
    public sealed class ComboRateBoostEffect : RelicEffectDef
    {
        [Tooltip("Added to the combo multiplier gained per hit.")]
        public float ratePerHit = 0.05f;

        public override string DisplayName => "Combo Rate Boost";
        public override string ShortValue => ratePerHit != 0f ? $"+{ratePerHit:0.##}/hit" : "";
        public override string Describe() => $"The combo multiplier rises {ratePerHit:0.##} faster per hit.";
        public override void Contribute(RelicModifiersBuilder b) => b.ComboRateBoost += ratePerHit;
    }

    [Serializable]
    public sealed class ComboCapBoostEffect : RelicEffectDef
    {
        [Tooltip("Added to the maximum combo multiplier.")]
        public float capIncrease = 1f;

        public override string DisplayName => "Combo Cap Boost";
        public override string ShortValue => capIncrease != 0f ? $"+{capIncrease:0.##}x cap" : "";
        public override string Describe() => $"Raises the combo multiplier cap by {capIncrease:0.##}x.";
        public override void Contribute(RelicModifiersBuilder b) => b.ComboCapBoost += capIncrease;
    }

    [Serializable]
    public sealed class HealOnComboMilestoneEffect : RelicEffectDef
    {
        [Tooltip("HP healed each time a combo milestone is reached.")]
        [Min(0)] public int healAmount = 3;

        public override string DisplayName => "Heal On Combo Milestone";
        public override string ShortValue => healAmount != 0 ? $"+{healAmount} HP" : "";
        public override string Describe() => $"Heals {healAmount} HP at each combo milestone.";
        public override void Contribute(RelicModifiersBuilder b) => b.HealOnMilestoneHP += healAmount;
    }

    [Serializable]
    public sealed class ReduceMissDamageEffect : RelicEffectDef
    {
        [Tooltip("Flat damage removed from each Miss.")]
        [Min(0)] public int reduction = 2;

        public override string DisplayName => "Reduce Miss Damage";
        public override string ShortValue => reduction != 0 ? $"-{reduction} dmg" : "";
        public override string Describe() => $"Misses deal {reduction} less damage.";
        public override void Contribute(RelicModifiersBuilder b) => b.MissDamageReduction += reduction;
    }

    [Serializable]
    public sealed class CurrencyMultiplierEffect : RelicEffectDef
    {
        [Tooltip("Fractional currency bonus, e.g. 0.25 = +25%. Stacks multiplicatively.")]
        public float bonusFraction = 0.25f;

        public override string DisplayName => "Currency Multiplier";
        public override string ShortValue => bonusFraction != 0f ? $"+{bonusFraction * 100f:0}%" : "";
        public override string Describe() => $"Earn {bonusFraction * 100f:0}% more currency.";
        public override void Contribute(RelicModifiersBuilder b) => b.CurrencyMultiplier *= (1f + bonusFraction);
    }

    [Serializable]
    public sealed class MissShieldEffect : RelicEffectDef
    {
        [Tooltip("Shield charges granted at the start of each battle. Non-final charges halve a Miss; the final charge fully blocks it.")]
        [Min(0)] public int charges = 2;

        public override string DisplayName => "Miss Shield";
        public override string ShortValue => charges != 0 ? $"{charges} shield" : "";
        public override string Describe() => $"Start each battle with {charges} shield charge(s) that absorb Misses (then refresh on a clean hit).";
        public override void Contribute(RelicModifiersBuilder b) => b.MissShieldCharges += charges;
    }

    [Serializable]
    public sealed class ScratchEffect : RelicEffectDef
    {
        [Tooltip("Damage of the first on-beat scratch in a hold, scaled by the combo multiplier.")]
        [Min(0)] public int damagePerScratch = 3;

        [Tooltip("Extra damage for each on-beat scratch in a row during the same hold.")]
        [Min(0)] public int streakBonus = 2;

        [Tooltip("The streak stops growing after this many scratches in a row.")]
        [Min(1)] public int maxStreak = 8;

        [Tooltip("The beat grid scratches must land on, in beats. 0.5 = eighth notes, 1 = every beat.")]
        [Min(0.125f)] public float gridBeats = 0.5f;

        [Tooltip("How far from the grid (ms) a scratch may land and still count as on the beat.")]
        [Min(10f)] public float windowMs = 70f;

        public override string DisplayName => "Scratch";
        public override string ShortValue => damagePerScratch != 0 ? $"{damagePerScratch}+{streakBonus} dmg/scratch" : "";
        public override string Describe() =>
            $"While holding a hold note, tap an empty lane on the beat to scratch for {damagePerScratch} damage, " +
            $"+{streakBonus} for each scratch in a row (up to {maxStreak}). An off-beat scratch misses the hold note.";

        public override void Contribute(RelicModifiersBuilder b)
        {
            b.ScratchDamage += damagePerScratch;
            b.ScratchStreakBonus += streakBonus;
            b.ScratchMaxStreak = Mathf.Max(b.ScratchMaxStreak, maxStreak);
            b.ScratchGridBeats = b.ScratchGridBeats > 0f ? Mathf.Min(b.ScratchGridBeats, gridBeats) : gridBeats;
            b.ScratchWindowMs = Mathf.Max(b.ScratchWindowMs, windowMs);
        }
    }

    /// <summary>Notes dither away before the receptor, in exchange for more damage.</summary>
    [Serializable]
    public sealed class GhostNotesEffect : RelicEffectDef
    {
        [Tooltip("Distance above the receptor (world units) where notes start to fade.")]
        [Min(0.1f)] public float fadeStartUnits = 3f;

        [Tooltip("Distance above the receptor (world units) where notes are fully gone.")]
        [Min(0f)] public float fadeEndUnits = 1.5f;

        [Tooltip("Multiplies all damage dealt to the enemy.")]
        [Min(1f)] public float damageMultiplier = 2f;

        public override string DisplayName => "Ghost Notes";
        public override string ShortValue => $"x{damageMultiplier:0.##} dmg";
        public override string Describe() => $"Notes vanish before you hit them. You deal x{damageMultiplier:0.##} damage.";

        public override void Contribute(RelicModifiersBuilder b)
        {
            b.DamageMultiplier *= damageMultiplier;
            b.GhostFadeStart = Mathf.Max(b.GhostFadeStart, fadeStartUnits);
            b.GhostFadeEnd = Mathf.Max(b.GhostFadeEnd, fadeEndUnits);
        }
    }

    /// <summary>
    /// Base for active relics. The player holds one at a time, charges it with hits and fires it
    /// with Space, a shoulder button or all four lanes at once.
    /// </summary>
    [Serializable]
    public abstract class ActiveRelicEffect : RelicEffectDef
    {
        [Tooltip("Notes the player has to hit to charge one use.")]
        [Min(1)] public int hitsToCharge = 40;
    }

    /// <summary>Steals the enemy's current turn: their notes move to the player highway.</summary>
    [Serializable]
    public sealed class MicSnatchEffect : ActiveRelicEffect
    {
        [Tooltip("The most of the enemy's turn one snatch can take, in beats.")]
        [Min(4f)] public float maxBeats = 16f;

        public override string DisplayName => "Mic Snatch";
        public override string ShortValue => $"{hitsToCharge} hits";
        public override string Describe() =>
            $"Charges after {hitsToCharge} hits. Fire during the enemy's turn to take their notes and play them yourself.";

        public override void Contribute(RelicModifiersBuilder b)
        {
            b.MicSnatchHits = hitsToCharge;
            b.MicSnatchMaxBeats = maxBeats;
        }
    }

    [Serializable]
    public sealed class MaxHPBoostEffect : RelicEffectDef
    {
        [Tooltip("Permanent max HP added when the relic is picked up.")]
        [Min(0)] public int bonusHP = 20;

        public override string DisplayName => "Max HP Boost";
        public override string ShortValue => bonusHP != 0 ? $"+{bonusHP} max HP" : "";
        public override string Describe() => $"Permanently raises max HP by {bonusHP} when picked up.";
        public override void OnAcquired(IRelicAcquireContext ctx) => ctx.AddMaxHP(bonusHP);
    }
}
