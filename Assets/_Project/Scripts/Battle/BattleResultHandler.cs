using System.Collections;
using UnityEngine;
using RhythmRogue.Core;
using RhythmRogue.Core.Audio;
using RhythmRogue.Data;
using RhythmRogue.Map;
using RhythmRogue.Util;

namespace RhythmRogue.Battle
{
    /// <summary>
    /// Handles battle -> next scene transition. Records results, routes to
    /// reward (normal/elite win), summary (boss win or loss).
    /// </summary>
    public class BattleResultHandler : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private BattleManager _battleManager;
        [SerializeField] private RunState _runState;
        [SerializeField] private AccuracyTracker _accuracyTracker;
        [SerializeField] private ComboSystem _comboSystem;
        [SerializeField] private DamagePipeline _damagePipeline;

        [Header("Area Transition")]
        [Tooltip("How long the battle screen takes to clear before the area transition: the HUD fades and the receptors glide into place.")]
        [SerializeField, Min(0f)] private float _handoffSeconds = 0.6f;

        private int _battleScore;
        private bool _handled;

        /// <summary>Dev tools: treat the next win as a boss win, so the run moves on to the next area.</summary>
        public bool DevTreatAsBoss { get; set; }

        private void OnEnable()
        {
            if (_battleManager != null) _battleManager.OnBattleCompleted += HandleBattleComplete;
            if (_damagePipeline != null) _damagePipeline.OnDamageDealt += TrackScore;
        }

        private void OnDisable()
        {
            if (_battleManager != null) _battleManager.OnBattleCompleted -= HandleBattleComplete;
            if (_damagePipeline != null) _damagePipeline.OnDamageDealt -= TrackScore;
        }

        private void TrackScore(DamageResult result) { if (!result.IsPlayerDamage) _battleScore += result.Amount; }

        public void HandleBattleComplete(bool victory)
        {
            if (_handled) return;
            _handled = true;

            float accuracy = _accuracyTracker != null ? _accuracyTracker.Accuracy : 0f;
            int maxCombo = _comboSystem != null ? _comboSystem.MaxCombo : 0;

            if (_runState == null) return;

            _runState.RecordBattleResult(victory, _battleScore, accuracy, maxCombo);

            var mgr = AudioManager.Instance;
            if (mgr != null) mgr.Play(victory ? SfxId.Victory : SfxId.Defeat);

            if (victory)
            {
                // Boss-ness is decided by the NODE TYPE, which the map generator sets
                // authoritatively (NodeType.Boss). Do NOT infer it from EnemyData.IsBoss
                // (maxHP >= 250): that fails whenever the boss asset's HP is under 250 or
                // its EnemyData is null, which silently routes the boss win to the reward
                // screen and never grants victory. The EnemyData.IsBoss check stays only as
                // a secondary fallback for safety.
                bool wasBoss = DevTreatAsBoss
                               || _runState.SelectedNode?.Type == NodeType.Boss
                               || (_runState.SelectedNode?.EnemyData?.IsBoss ?? false);
                bool wasElite = _runState.SelectedNode?.Type == NodeType.Elite;
                _runState.LastBattleWasElite = wasElite;

                AwardCurrency(wasBoss, wasElite, accuracy);

                _runState.CompleteSelectedNode();

                // A boss with a next area moves the run on; the last area's boss ends it.
                Area next = wasBoss && _runState.CurrentArea != null ? _runState.CurrentArea.NextArea : null;
                if (next != null) MoveOnToNextArea(next);
                else if (wasBoss)
                {
                    _runState.EndRun(true);
                    GoTo("SummaryScene");
                }
                else GoTo("RewardScene");
            }
            else
            {
                _runState.EndRun(false);
                GoTo("SummaryScene");
            }
        }

        /// <summary>
        /// Award run currency for a battle win. Reads the encounter kind, the player's
        /// accuracy, and any CurrencyMultiplier relics, then asks EconomyService to
        /// compute the amount from the EconomyConfig (model C: flat base + capped
        /// accuracy bonus). Called before CompleteSelectedNode so SelectedNode is still
        /// valid for reading the encounter type.
        /// </summary>
        private void AwardCurrency(bool wasBoss, bool wasElite, float accuracy)
        {
            var config = _runState.Economy;
            if (config == null) return;

            var kind = wasBoss ? EconomyService.EncounterKind.Boss
                     : wasElite ? EconomyService.EncounterKind.Elite
                     : EconomyService.EncounterKind.Normal;

            // CurrencyMultiplier relics (e.g. Coin Magnet) stack multiplicatively via the aggregator.
            float currencyMult = RelicEffectAggregator.Aggregate(_runState.ActiveRelics).CurrencyMultiplier;

            int award = EconomyService.ComputeAward(config, kind, accuracy, currencyMult);
            _runState.AddCurrency(award);
        }

        /// <summary>
        /// Moves the run on to the next area after its boss: heals the player to full (a breather after
        /// the hardest fight of the area) and points the run at the new area. Then the battle screen
        /// clears (the HUD fades, the receptors glide into place) and the area transition plays, ending
        /// on the new area's map.
        /// </summary>
        private void MoveOnToNextArea(Area next)
        {
            Area from = _runState.CurrentArea;
            var ph = PlayerHealth.Instance;
            if (ph != null) ph.Heal(ph.MaxHP);
            _runState.EnterNextArea(next);
            StartCoroutine(HandOffToTransition(from, next));
        }

        /// <summary>Clears the battle screen, then starts the area transition.</summary>
        private IEnumerator HandOffToTransition(Area from, Area next)
        {
            yield return BattleTransitionHandoff.Run(_handoffSeconds);
            AreaTransition.Play(from, next, BattleTransitionHandoff.CaptureSource());
        }

        private void GoTo(string scene)
        {
            var tm = SceneTransitionManager.Instance;
            if (tm != null) tm.GoTo(scene);
            else UnityEngine.SceneManagement.SceneManager.LoadScene(scene);
        }
    }
}
