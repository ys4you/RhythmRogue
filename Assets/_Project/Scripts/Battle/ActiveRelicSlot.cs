using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using RhythmRogue.Core;
using RhythmRogue.Data;
using RhythmRogue.Util;

namespace RhythmRogue.Battle
{
    /// <summary>
    /// The single active relic slot: charges on hits, fires on Space, a shoulder button or all four
    /// lanes at once, and shows its charge. It holds one use, starts charged when first picked up and
    /// keeps its charge between fights.
    /// Mic Snatch is the only active so far.
    /// </summary>
    [DisallowMultipleComponent]
    public class ActiveRelicSlot : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private InputHandler _inputHandler;
        [SerializeField] private JudgmentSystem _judgmentSystem;
        [SerializeField] private NoteHighway _highway;
        [SerializeField] private EnemyHighway _enemyHighway;

        [Header("Display")]
        [Tooltip("Root of the charge display. Hidden without an active relic.")]
        [SerializeField] private GameObject _display;
        [SerializeField] private SpriteRenderer _icon;
        [Tooltip("Scaled from 0 to 1 on X as the relic charges. Its sprite should pivot on the left.")]
        [SerializeField] private Transform _chargeFill;

        [Header("Input")]
        [Tooltip("The four lanes count as one press when they all go down within this time (ms).")]
        [SerializeField] private float _chordWindowMs = 50f;

        [Header("Mic Snatch")]
        [Tooltip("Enemy notes closer than this (seconds) stay theirs, so no note arrives unreadably late.")]
        [SerializeField] private float _minReactionSeconds = 0.75f;
        [Tooltip("The enemy's turn must start within this many beats, or the relic doesn't fire.")]
        [SerializeField] private float _latestStartBeats = 8f;
        [Tooltip("A longer silence than this (beats) ends the enemy's turn.")]
        [SerializeField] private float _maxGapBeats = 4f;
        [Tooltip("A shorter turn than this isn't worth the charge, so the relic doesn't fire.")]
        [SerializeField] private int _minNotes = 4;

        private readonly float[] _pressTimes = new float[InputHandler.LaneCount];
        private readonly List<StampedNote> _taken = new();
        private Conductor _conductor;
        private BattleAnnouncer _announcer;
        private SpriteRenderer _fillRenderer;
        private Color _fillColor;
        private int _hitsNeeded;
        private int _hits;
        private float _maxBeats;
        private float _snatchStart;
        private float _snatchEnd;
        private RunState _runState;
        private RelicData _relic;

        private bool IsHeld => _hitsNeeded > 0;
        private bool IsCharged => IsHeld && _hits >= _hitsNeeded;

        private static readonly Color ReadyTint = new(1f, 0.85f, 0.3f);
        private static readonly Color ChargingTint = new(0.4f, 0.4f, 0.4f);

        private void Awake()
        {
            if (_chargeFill == null) return;
            _fillRenderer = _chargeFill.GetComponentInChildren<SpriteRenderer>(true);
            if (_fillRenderer != null) _fillColor = _fillRenderer.color;
        }

        /// <summary>Set up the slot for this fight from the held relic, or hide it when there is none.</summary>
        public void Initialize(RelicModifiers modifiers, RunState runState)
        {
            Cleanup();
            _conductor = Conductor.Instance;
            _hitsNeeded = modifiers.MicSnatchHits;
            _maxBeats = modifiers.MicSnatchMaxBeats;
            _runState = runState;
            _relic = runState != null ? runState.SlottedActive : null;
            _hits = runState != null ? runState.ActiveCharge(_relic, _hitsNeeded) : _hitsNeeded;
            _snatchStart = _snatchEnd = -1f;
            if (_display != null) _display.SetActive(IsHeld);
            if (!IsHeld) return;

            if (_icon != null && _relic != null) _icon.sprite = RelicIcons.For(_relic, runState.CurrentArea);
            _inputHandler.OnLanePressed += HandleLanePressed;
            _judgmentSystem.OnJudgment += HandleJudgment;
            Refresh();
        }

        /// <summary>Dev aid: fill the charge.</summary>
        public void DevCharge()
        {
            _hits = _hitsNeeded;
            Refresh();
        }

        private void Cleanup()
        {
            if (_inputHandler != null) _inputHandler.OnLanePressed -= HandleLanePressed;
            if (_judgmentSystem != null) _judgmentSystem.OnJudgment -= HandleJudgment;
        }

        private void OnDestroy() => Cleanup();

        private void Update()
        {
            if (!IsCharged) return;

            // Blink while ready.
            bool lit = Mathf.Repeat(Time.time * 3f, 1f) < 0.5f;
            if (_icon != null) _icon.color = lit ? Color.white : ReadyTint;
            if (_fillRenderer != null) _fillRenderer.color = lit ? Color.white : _fillColor;

            var keyboard = Keyboard.current;
            var pad = Gamepad.current;
            bool pressed = (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
                           || (pad != null && (pad.leftShoulder.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame));
            if (pressed) TryFire();
        }

        private void HandleLanePressed(int lane)
        {
            float now = Time.unscaledTime;
            _pressTimes[lane] = now;
            for (int i = 0; i < InputHandler.LaneCount; i++)
                if (!_inputHandler.IsLaneHeld(i) || now - _pressTimes[i] > _chordWindowMs / 1000f) return;
            TryFire();
        }

        private void HandleJudgment(JudgmentResult result)
        {
            if (result.Judgment == Judgment.Miss || IsCharged) return;

            // Stolen notes don't charge the relic that stole them.
            float beat = result.Note != null ? result.Note.Data.BeatPosition : -1f;
            if (beat >= _snatchStart && beat <= _snatchEnd) return;

            _hits++;
            Refresh();
        }

        /// <summary>Mic Snatch. Keeps the charge when the enemy has no turn to take.</summary>
        private void TryFire()
        {
            if (!IsCharged || _conductor == null || !_conductor.IsPlaying || _conductor.IsPaused) return;

            float now = _conductor.SongPositionInBeats;
            float from = now + _minReactionSeconds / _conductor.SecPerBeat;
            // Stop a beat before the player's own next note, so the two never overlap.
            float limit = Mathf.Min(_highway.NextNoteBeat(now) - 1f, from + _maxBeats);
            if (!_enemyHighway.TakeTurn(from, now + _latestStartBeats, limit, _maxGapBeats, _minNotes, _taken)) return;

            _highway.InjectNotes(_taken);
            _snatchStart = _taken[0].Beat;
            _snatchEnd = _taken[_taken.Count - 1].Beat;
            _hits = 0;
            Refresh();

            if (_announcer == null) _announcer = BattleAnnouncer.Create();
            _announcer.Announce("Mic snatch!");
            GameLog.Info($"[ActiveRelicSlot] Mic Snatch took {_taken.Count} notes, beats {_snatchStart:0.0} to {_snatchEnd:0.0}.");
        }

        /// <summary>Show the charge and save it to the run.</summary>
        private void Refresh()
        {
            if (_runState != null) _runState.SetActiveCharge(_relic, _hits);
            if (_chargeFill != null)
                _chargeFill.localScale = new Vector3(_hitsNeeded > 0 ? (float)_hits / _hitsNeeded : 0f, 1f, 1f);
            if (_icon != null) _icon.color = IsCharged ? Color.white : ChargingTint;
            if (_fillRenderer != null) _fillRenderer.color = _fillColor;
        }
    }
}
