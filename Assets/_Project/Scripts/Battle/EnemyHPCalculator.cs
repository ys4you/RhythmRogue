using System.Collections.Generic;
using UnityEngine;
using RhythmRogue.Data;

namespace RhythmRogue.Battle
{
    /// <summary>
    /// Sizes enemy HP from the fight's chart: plays the player's notes through with a reference
    /// player (see <see cref="EnemyHPConfig"/>) using the real damage and combo rules, and returns
    /// the damage dealt up to the kill point. One pass over the notes, once per fight.
    /// </summary>
    public static class EnemyHPCalculator
    {
        /// <summary>
        /// HP so the reference player kills the enemy at <paramref name="killAtSongFraction"/> of the song (0 to 1).
        /// <paramref name="bonusHPFraction"/> is extra HP the enemy gets later as a share of max
        /// (a Last Stand revive), so the final kill still lands on the kill point.
        /// <paramref name="hpFlavor"/> scales the result per enemy (1 = exactly on target).
        /// </summary>
        public static int FromChart(BattleChart chart, EnemyHPConfig config, float killAtSongFraction, DamageConfig damage,
            ComboConfig combo, float holdTickBeats, float bonusHPFraction, float hpFlavor)
        {
            float killBeat = chart.TotalBeats * Mathf.Clamp01(killAtSongFraction);
            float dealt = ReferenceDamage(chart.AllPlayerNotes, killBeat, config, damage, combo, holdTickBeats);
            float hp = dealt * Mathf.Max(0.1f, hpFlavor) / (1f + Mathf.Max(0f, bonusHPFraction));
            return Mathf.Max(1, Mathf.RoundToInt(hp));
        }

        /// <summary>
        /// Damage the reference player deals before <paramref name="untilBeat"/>. Misses and the
        /// Perfect/Good split are spread evenly (no randomness), so the same chart always gives the
        /// same HP.
        /// </summary>
        public static float ReferenceDamage(IReadOnlyList<StampedNote> notes, float untilBeat, EnemyHPConfig config,
            DamageConfig damage, ComboConfig combo, float holdTickBeats)
        {
            if (notes == null || damage == null) return 0f;

            float missEvery = 1f - config.hitRate;
            float missDebt = 0f;
            float perfectDebt = 0f;
            int streak = 0;
            float total = 0f;

            for (int i = 0; i < notes.Count; i++)
            {
                StampedNote note = notes[i];
                if (note.Beat >= untilBeat) break;

                missDebt += missEvery;
                if (missDebt >= 1f)
                {
                    missDebt -= 1f;
                    streak = 0;
                    continue;
                }

                streak++;
                float mult = Multiplier(combo, streak);

                perfectDebt += config.perfectShare;
                bool perfect = perfectDebt >= 1f;
                if (perfect) perfectDebt -= 1f;

                int baseDamage = damage.GetEnemyDamage(perfect ? 0 : 1);
                total += Mathf.Max(1, Mathf.RoundToInt(baseDamage * mult));

                // Hold ticks, same count and damage as HoldTracker/DamagePipeline, cut at the kill point.
                if (!note.IsTap && holdTickBeats > 0f)
                {
                    float holdEnd = Mathf.Min(note.Beat + note.HoldBeats, untilBeat);
                    int ticks = Mathf.Max(1, Mathf.FloorToInt(note.HoldBeats / holdTickBeats));
                    int ticksBefore = Mathf.Min(ticks, Mathf.FloorToInt((holdEnd - note.Beat) / holdTickBeats));
                    total += ticksBefore * Mathf.Max(1, Mathf.RoundToInt(damage.holdTickDamage * mult));
                }
            }
            return total;
        }

        private static float Multiplier(ComboConfig combo, int streak) =>
            combo != null ? combo.GetMultiplier(streak) : Mathf.Min(1f + streak * 0.1f, 3f);
    }
}
