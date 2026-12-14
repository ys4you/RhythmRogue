using UnityEngine;

namespace RhythmRogue.Data.BossRules
{
    /// <summary>
    /// Speeds the song up (audio and notes together) on top of its current speed. How much can
    /// scale with the boss meter, so a finale hits harder when the boss is stronger. With Keep
    /// After End on, the speed stays, so the song only ever gets faster during the fight;
    /// otherwise it eases back to normal when the rule ends.
    /// </summary>
    [CreateAssetMenu(fileName = "TempoRule", menuName = "RhythmRogue/Boss Rules/Tempo", order = 40)]
    public sealed class TempoRule : BossRule
    {
        [Header("Tempo")]
        [Tooltip("Speed added when the meter is empty. 0.05 = 5% faster than the song is now. The pitch rises with it.")]
        [Range(0f, 0.5f)]
        [SerializeField] private float _speedUpAtEmptyMeter = 0.05f;

        [Tooltip("Speed added when the meter is full. Same as above for a fixed speed-up.")]
        [Range(0f, 0.5f)]
        [SerializeField] private float _speedUpAtFullMeter = 0.05f;

        [Tooltip("The song never goes faster than this, however many speed-ups stack. 1.3 = 30% faster.")]
        [Range(1f, 2f)]
        [SerializeField] private float _maxTempo = 1.3f;

        [Tooltip("Beats to ease into the new speed.")]
        [Range(0f, 8f)]
        [SerializeField] private float _rampBeats = 2f;

        [Tooltip("Keep the new speed after the rule ends, so speed-ups stack and the song never slows " +
                 "down again. Off eases back to normal speed when the rule ends.")]
        [SerializeField] private bool _keepAfterEnd = true;

        public override void OnBegin(IBattleContext context)
        {
            float meter = context.HasMeter ? context.Meter : 0f;
            float speedUp = Mathf.Lerp(_speedUpAtEmptyMeter, _speedUpAtFullMeter, meter);
            context.SetTempo(Mathf.Min(_maxTempo, context.Tempo + speedUp), _rampBeats);
        }

        public override void OnEnd(IBattleContext context)
        {
            if (!_keepAfterEnd) context.SetTempo(1f, _rampBeats);
        }
    }
}
