using UnityEngine;

namespace RhythmRogue.Data.BossRules
{
    /// <summary>
    /// Every miss while the rule runs costs run currency. A player who can't pay loses their guard
    /// for a few extra hits instead.
    /// </summary>
    [CreateAssetMenu(fileName = "TaxRule", menuName = "RhythmRogue/Boss Rules/Tax", order = 41)]
    public sealed class TaxRule : BossRule
    {
        [Header("Tax")]
        [Tooltip("Currency taken per miss.")]
        [Min(0)]
        [SerializeField] private int _currencyPerMiss = 5;

        [Tooltip("When the player can't pay: extra hits they owe before their guard comes back. 0 = no penalty.")]
        [Min(0)]
        [SerializeField] private int _guardHitsWhenBroke = 3;

        [Tooltip("Popped on each payment. {0} is the amount.")]
        [SerializeField] private string _paidText = "-{0} Beats";

        [Tooltip("Popped when the player can't pay.")]
        [SerializeField] private string _brokeText = "Can't pay! Guard down";

        public override void OnPlayerJudged(IBattleContext context, ModifierJudgment judgment)
        {
            if (!judgment.IsMiss) return;

            if (_currencyPerMiss > 0 && context.TrySpendPlayerCurrency(_currencyPerMiss))
            {
                context.PopStatus(_paidText.Replace("{0}", _currencyPerMiss.ToString()));
                return;
            }

            if (_guardHitsWhenBroke <= 0) return;
            context.AddGuardDebt(_guardHitsWhenBroke);
            context.PopStatus(_brokeText);
        }
    }
}
