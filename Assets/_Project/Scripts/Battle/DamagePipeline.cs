using System;
using UnityEngine;
using RhythmRogue.Data;
using RhythmRogue.Util;

namespace RhythmRogue.Battle
{
    /// <summary>
    /// Connects judgment, combo, and health into damage calculations.
    /// Relic bonuses applied at battle start via ApplyRelicModifiers.
    /// </summary>
    [DisallowMultipleComponent]
    public class DamagePipeline : MonoBehaviour
    {
#if UNITY_EDITOR
        [Header("Debug (editor only)")]
        [SerializeField] private bool _godMode = false;
#endif

        [Header("Config")]
        [SerializeField] private DamageConfig _config;

        [Header("References")]
        [SerializeField] private JudgmentSystem _judgmentSystem;
        [SerializeField] private ComboSystem _comboSystem;
        [SerializeField] private EnemyHealth _enemyHealth;
        [SerializeField] private HoldTracker _holdTracker;
        [Tooltip("The enemy's auto-playing highway. Its notes damage the player whenever the " +
                 "guard is down. Wire the scene's EnemyHighway here.")]
        [SerializeField] private EnemyHighway _enemyHighway;

        public event Action<DamageResult> OnDamageDealt;

        /// <summary>
        /// Raised whenever the player's guard flips. True = guarded (enemy notes glance off),
        /// false = exposed (enemy notes bite). Starts true every battle. The combo counter is the
        /// visible proxy for this today; a dedicated HUD guard indicator can subscribe here.
        /// </summary>
        public event Action<bool> OnGuardChanged;

        /// <summary>Fired when an enemy note lands while the guard is up and glances off.</summary>
        public event Action OnEnemyNoteBlocked;

        /// <summary>
        /// True while the player is guarded. The guard starts up, drops on a Miss, and is restored
        /// by the next successful hit. While up, enemy notes deal no damage.
        /// </summary>
        public bool GuardUp => _guardUp;

        /// <summary>
        /// Raised when the Sound Barrier shield charges change (consumed on a Miss, or reset at
        /// battle start). Args: (remaining charges, max charges). A HUD can show pips from this.
        /// </summary>
        public event Action<int, int> OnShieldChanged;

        /// <summary>Remaining Sound Barrier shield charges this battle (0 if none / spent).</summary>
        public int ShieldCharges => _shieldCharges;

        /// <summary>Max Sound Barrier shield charges this battle (0 if the relic isn't held).</summary>
        public int ShieldChargesMax => _shieldChargesMax;

        private PlayerHealth _playerHealth;
        private float _relicBonusPerfectDmg;
        private float _relicDamageMultiplier = 1f;
        private int _relicMissDmgReduction;
        private int _shieldChargesMax;
        private int _shieldCharges;
        private bool _guardUp = true;
        // Successful hits still owed before the guard comes back up after a Miss (0 = guarded).
        // Set from DamageConfig.guardRecoveryHits on each Miss, widening the exposure window so
        // enemy notes can land across the gap instead of for a single note.
        private int _hitsToRecover;

        private void Awake()
        {
            _playerHealth = PlayerHealth.Instance;
            if (_config == null) _config = Resources.Load<DamageConfig>("Configs/DefaultDamage");
            if (_config == null) GameLog.Error("[DamagePipeline] No DamageConfig found!");
        }

        private void OnEnable()
        {
            // Every battle begins with the player guarded, so the opening enemy notes always
            // glance off. The guard only opens once the player actually misses (HandleJudgment).
            _guardUp = true;
            _hitsToRecover = 0;

            if (_judgmentSystem != null) _judgmentSystem.OnJudgment += HandleJudgment;
            if (_holdTracker != null) _holdTracker.OnHoldTick += HandleHoldTick;
            if (_enemyHighway != null) _enemyHighway.OnAutoHit += HandleEnemyAutoHit;
            else GameLog.Warn("[DamagePipeline] No EnemyHighway wired. Enemy notes will deal no " +
                              "damage; assign it on the DamagePipeline in the BattleScene.");
        }

        private void OnDisable()
        {
            if (_judgmentSystem != null) _judgmentSystem.OnJudgment -= HandleJudgment;
            if (_holdTracker != null) _holdTracker.OnHoldTick -= HandleHoldTick;
            if (_enemyHighway != null) _enemyHighway.OnAutoHit -= HandleEnemyAutoHit;
        }

        public void ApplyRelicModifiers(float bonusPerfectDmg, int missDmgReduction, int missShieldCharges)
        {
            _relicBonusPerfectDmg = bonusPerfectDmg;
            _relicMissDmgReduction = missDmgReduction;
            // Sound Barrier charges refresh at the start of every battle (they do not carry over).
            _shieldChargesMax = Mathf.Max(0, missShieldCharges);
            _shieldCharges = _shieldChargesMax;
            OnShieldChanged?.Invoke(_shieldCharges, _shieldChargesMax);
        }

        /// <summary>Scale all damage dealt to the enemy this battle (1 = unchanged).</summary>
        public void SetRelicDamageMultiplier(float multiplier) => _relicDamageMultiplier = Mathf.Max(0f, multiplier);

        public void ClearRelicModifiers()
        {
            _relicDamageMultiplier = 1f;
            _relicBonusPerfectDmg = 0f;
            _relicMissDmgReduction = 0;
            _shieldChargesMax = 0;
            _shieldCharges = 0;
            OnShieldChanged?.Invoke(0, 0);
        }

        private void HandleJudgment(JudgmentResult result)
        {
            if (result.Judgment == Judgment.Miss)
            {
                // A real miss drops the guard and opens a recovery debt: the guard stays down
                // until this many clean hits land, so enemy notes keep biting across the gap
                // rather than for just a single note. Each new miss refreshes the debt.
                // Max, not set, so a longer debt from a boss rule (see AddGuardDebt) is not cut short.
                int recovery = _config != null ? Mathf.Max(1, _config.guardRecoveryHits) : 1;
                _hitsToRecover = Mathf.Max(_hitsToRecover, recovery);
                SetGuard(false);
                ApplyPlayerDamage(result);
            }
            else
            {
                // A successful hit (Bad, Good or Perfect) pays down the recovery debt; the guard
                // only returns once it is cleared. The Sound Barrier shield still repairs on any
                // clean hit, staying the more forgiving, premium layer on top of the guard.
                if (!_guardUp)
                {
                    _hitsToRecover--;
                    if (_hitsToRecover <= 0) SetGuard(true);
                }
                RestoreShield();
                ApplyEnemyDamage(result);
            }
        }

        /// <summary>Drop the guard and add hits the player owes before it comes back. Used by boss rules (e.g. a tax you can't pay).</summary>
        public void AddGuardDebt(int hits)
        {
            if (hits <= 0) return;
            _hitsToRecover = Mathf.Max(0, _hitsToRecover) + hits;
            SetGuard(false);
        }

        private void SetGuard(bool up)
        {
            if (_guardUp == up) return;
            _guardUp = up;
            OnGuardChanged?.Invoke(_guardUp);
        }

        /// <summary>
        /// Fully repair the Sound Barrier shield, mirroring the guard: one clean hit brings it back
        /// to max charges. No-op when the relic isn't held or the shield is already full.
        /// </summary>
        private void RestoreShield()
        {
            if (_shieldChargesMax <= 0 || _shieldCharges >= _shieldChargesMax) return;
            _shieldCharges = _shieldChargesMax;
            OnShieldChanged?.Invoke(_shieldCharges, _shieldChargesMax);
        }

        /// <summary>
        /// Fired by EnemyHighway when one of its auto-played notes reaches the receptor. While the
        /// guard is up the note glances off harmlessly; while it is down the note bites the player.
        /// This is the enemy's only source of damage, and it is always telegraphed (the note
        /// scrolled in) and always escapable (hit your next note to raise the guard again).
        /// </summary>
        private void HandleEnemyAutoHit(int lane, float holdSeconds)
        {
            if (_guardUp)
            {
                OnEnemyNoteBlocked?.Invoke();
                return;
            }
            if (_playerHealth == null || !_playerHealth.IsAlive || _config == null) return;

            int dmg = Mathf.Max(0, _config.enemyNoteDamage);
            if (dmg <= 0) return;

#if UNITY_EDITOR
            if (!_godMode)
#endif
                _playerHealth.TakeDamage(dmg);

            OnDamageDealt?.Invoke(new DamageResult(dmg, Judgment.Miss, true, 1f, lane));
        }

        private void ApplyPlayerDamage(JudgmentResult result)
        {
            if (_playerHealth == null || !_playerHealth.IsAlive || _config == null) return;
            int missDamage = Mathf.Max(1, _config.missDamage - _relicMissDmgReduction);

            // Sound Barrier: spend a shield charge to soften this miss. Each non-final charge halves
            // the hit; the final charge fully blocks it; then the shield is spent for the rest of
            // the battle. Guard still drops as normal (the shield only cushions the HP hit).
            if (_shieldCharges > 0)
            {
                _shieldCharges--;
                bool fullBlock = _shieldCharges == 0;
                missDamage = fullBlock ? 0 : Mathf.Max(1, missDamage / 2);
                OnShieldChanged?.Invoke(_shieldCharges, _shieldChargesMax);
            }

            if (missDamage > 0)
            {
#if UNITY_EDITOR
                if (!_godMode)
#endif
                    _playerHealth.TakeDamage(missDamage);
            }

            OnDamageDealt?.Invoke(new DamageResult(missDamage, Judgment.Miss, true, 1f, result.Lane));
        }

        private void ApplyEnemyDamage(JudgmentResult result)
        {
            if (_enemyHealth == null || !_enemyHealth.IsAlive || _config == null) return;

            int baseDamage = _config.GetEnemyDamage((int)result.Judgment);
            if (result.Judgment == Judgment.Perfect && _relicBonusPerfectDmg > 0f)
                baseDamage += Mathf.RoundToInt(_relicBonusPerfectDmg);

            float multiplier = _comboSystem != null ? _comboSystem.Multiplier : 1f;
            int finalDamage = Mathf.Max(1, Mathf.RoundToInt(baseDamage * multiplier * _relicDamageMultiplier));
            _enemyHealth.TakeDamage(finalDamage);

            OnDamageDealt?.Invoke(new DamageResult(finalDamage, result.Judgment, false, multiplier, result.Lane));
        }

        private void HandleHoldTick(HoldState state)
        {
            if (_enemyHealth == null || !_enemyHealth.IsAlive || _config == null) return;
            float multiplier = _comboSystem != null ? _comboSystem.Multiplier : 1f;
            int finalDamage = Mathf.Max(1, Mathf.RoundToInt(_config.holdTickDamage * multiplier * _relicDamageMultiplier));
            _enemyHealth.TakeDamage(finalDamage);
            OnDamageDealt?.Invoke(new DamageResult(finalDamage, Judgment.Perfect, false, multiplier, state.Lane));
        }

        /// <summary>
        /// Deals one Scratch hit to the enemy: <paramref name="baseDamage"/> scaled by the combo
        /// multiplier, like a hold tick. Returns the damage dealt (0 if the enemy is gone).
        /// </summary>
        public int DealScratchDamage(int baseDamage, int lane)
        {
            if (_enemyHealth == null || !_enemyHealth.IsAlive || baseDamage <= 0) return 0;
            float multiplier = _comboSystem != null ? _comboSystem.Multiplier : 1f;
            int finalDamage = Mathf.Max(1, Mathf.RoundToInt(baseDamage * multiplier * _relicDamageMultiplier));
            _enemyHealth.TakeDamage(finalDamage);
            OnDamageDealt?.Invoke(new DamageResult(finalDamage, Judgment.Perfect, false, multiplier, lane));
            return finalDamage;
        }

        public void SetConfig(DamageConfig config) => _config = config;
        public DamageConfig Config => _config;
        public void SetEnemyHealth(EnemyHealth enemy) => _enemyHealth = enemy;

        private void OnDestroy()
        {
            OnDamageDealt = null;
            OnGuardChanged = null;
            OnShieldChanged = null;
            OnEnemyNoteBlocked = null;
        }
    }
}
