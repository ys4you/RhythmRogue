using System;
using System.Collections.Generic;
using UnityEngine;
using RhythmRogue.Core;
using RhythmRogue.Core.Audio;
using RhythmRogue.Data;
using RhythmRogue.Util;

namespace RhythmRogue.Battle
{
    /// <summary>
    /// The Scratch relic. While a hold note is held, a tap on an empty lane is a scratch. On the beat
    /// grid it deals damage that grows with each scratch in a row during that hold. Off the grid it misses
    /// the held note: the hold ends, the note vanishes and it counts as a Miss. An off-beat tap close to a
    /// chart note on its own lane is a mistimed note tap instead, and nothing happens. On-beat scratches
    /// are not judgments, so they never touch accuracy.
    /// Initialized by BattleManager after relic aggregation; idle when no Scratch relic is held.
    /// </summary>
    [DisallowMultipleComponent]
    public class ScratchHandler : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private NoteMatcher _noteMatcher;
        [SerializeField] private HoldTracker _holdTracker;
        [SerializeField] private NoteHighway _highway;
        [SerializeField] private DamagePipeline _damagePipeline;
        [Tooltip("Judges the held note as a Miss on an off-beat scratch.")]
        [SerializeField] private JudgmentSystem _judgmentSystem;
        [Tooltip("Optional: flashes the scratched lane's receptor.")]
        [SerializeField] private ReceptorAnimator _receptorAnimator;
        [Tooltip("Optional: pops the SCRATCH text and damage above the lane.")]
        [SerializeField] private HitFeedback _hitFeedback;
        [Tooltip("Optional: hit particles on each on-beat scratch.")]
        [SerializeField] private HitParticles _hitParticles;

        [Header("Fairness")]
        [Tooltip("An off-beat tap this close (ms) to a note on its own lane counts as a mistimed note tap: it doesn't miss the held note.")]
        [SerializeField] private float _noteGuardMs = 250f;

        /// <summary>Fired on every scratch. Args: lane, on the beat, streak after it, damage dealt.</summary>
        public event Action<int, bool, int, int> OnScratch;

        private static readonly Color ScratchColor = new(1f, 0.85f, 0f);
        private static readonly Color OffBeatColor = new(1f, 0.6f, 0.2f);

        private RelicModifiers _mods;
        private Conductor _conductor;
        private bool _active;
        private HoldState _streakHold;
        private int _streak;

        /// <summary>Starts listening if the relics give scratch damage; otherwise stays idle.</summary>
        public void Initialize(RelicModifiers modifiers)
        {
            Cleanup();
            _mods = modifiers;
            _conductor = Conductor.Instance;
            _streakHold = null;
            _streak = 0;
            if (_mods.ScratchDamage <= 0 || _noteMatcher == null || _holdTracker == null) return;

            _noteMatcher.OnEmptyPress += HandleEmptyPress;
            _active = true;
            GameLog.Info($"[ScratchHandler] Active: {_mods.ScratchDamage} dmg +{_mods.ScratchStreakBonus}/streak (max {_mods.ScratchMaxStreak}), " +
                         $"grid {_mods.ScratchGridBeats} beats, ±{_mods.ScratchWindowMs} ms");
        }

        /// <summary>Stops listening.</summary>
        public void Cleanup()
        {
            if (_active && _noteMatcher != null) _noteMatcher.OnEmptyPress -= HandleEmptyPress;
            _active = false;
        }

        private void OnDisable() => Cleanup();

        private void OnDestroy() { Cleanup(); OnScratch = null; }

        private void HandleEmptyPress(int lane)
        {
            if (_conductor == null || !_conductor.IsPlaying || _conductor.IsPaused) return;
            HoldState hold = FirstActiveHold(lane);
            if (hold == null) return; // not holding anything: a normal stray tap

            bool onGrid = IsOnGrid(hold, out float offMs);
            // An off-beat tap close to a note on its lane is a mistimed note tap: no off-beat penalty.
            // An on-beat one still counts as a scratch, even if it was meant for the note.
            if (!onGrid && NearNote(lane, out NoteView near))
            {
                GameLog.Info($"[ScratchHandler] lane {lane}: off beat ({offMs:0} ms) but near its own note {near.Data} (now {_conductor.SongPositionInBeats:0.00}), ignored");
                return;
            }
            GameLog.Info($"[ScratchHandler] lane {lane} while holding lane {hold.Lane}: {(onGrid ? "on" : "off")} beat ({offMs:0} ms from the grid)");

            // The streak lives as long as one hold; a new hold starts a fresh one.
            if (hold != _streakHold) { _streakHold = hold; _streak = 0; }

            if (onGrid)
            {
                _streak = Mathf.Min(_streak + 1, Mathf.Max(1, _mods.ScratchMaxStreak));
                int baseDamage = _mods.ScratchDamage + _mods.ScratchStreakBonus * (_streak - 1);
                int dealt = _damagePipeline != null ? _damagePipeline.DealScratchDamage(baseDamage, lane) : 0;

                if (_receptorAnimator != null) _receptorAnimator.TriggerGlow(lane, Judgment.Perfect);
                if (_hitParticles != null) _hitParticles.Burst(lane, Judgment.Perfect);
                if (_hitFeedback != null) _hitFeedback.ShowLaneText(lane, _streak > 1 ? $"SCRATCH x{_streak}" : "SCRATCH", $"-{dealt}", ScratchColor);
                PlaySfx(SfxId.Scratch);
                OnScratch?.Invoke(lane, true, _streak, dealt);
            }
            else
            {
                // Off beat: every held note is missed and vanishes. The Miss runs through the judgment
                // system, so combo, guard, player damage, accuracy and the MISS text all react as usual.
                _streak = 0;
                _streakHold = null;
                for (int i = 0; i < InputHandler.LaneCount; i++)
                {
                    NoteView failed = _holdTracker.FailHold(i);
                    if (failed != null && _judgmentSystem != null) _judgmentSystem.ForceMiss(failed, i);
                }
                if (_hitFeedback != null) _hitFeedback.ShowLaneText(lane, "OFF BEAT", null, OffBeatColor);
                PlaySfx(SfxId.ScratchFail);
                OnScratch?.Invoke(lane, false, 0, 0);
            }
        }

        /// <summary>The first active hold on a lane other than <paramref name="pressedLane"/>, or null.</summary>
        private HoldState FirstActiveHold(int pressedLane)
        {
            for (int i = 0; i < InputHandler.LaneCount; i++)
                if (i != pressedLane && _holdTracker.HasActiveHold(i)) return _holdTracker.GetActiveHold(i);
            return null;
        }

        /// <summary>Whether a chart note on this lane (only this lane) is within the guard window, before or after now.</summary>
        private bool NearNote(int lane, out NoteView near)
        {
            near = null;
            if (_highway == null || _conductor.SecPerBeat <= 0f) return false;
            float guardBeats = _noteGuardMs / 1000f / _conductor.SecPerBeat;
            float now = _conductor.SongPositionInBeats;
            IReadOnlyList<NoteView> notes = _highway.ActiveNotes;
            for (int i = 0; i < notes.Count; i++)
            {
                NoteView n = notes[i];
                if (n == null || n.Data.Lane != lane) continue;
                if (Mathf.Abs(n.Data.BeatPosition - now) <= guardBeats) { near = n; return true; }
            }
            return false;
        }

        /// <summary>
        /// Whether now is within the window of the scratch grid. The grid starts at the held note's
        /// own beat, so it stays on the chart's rhythm even after a tempo change.
        /// </summary>
        private bool IsOnGrid(HoldState hold, out float offMs)
        {
            float grid = _mods.ScratchGridBeats > 0f ? _mods.ScratchGridBeats : 0.5f;
            float since = _conductor.SongPositionInBeats - hold.Note.Data.BeatPosition;
            float offBeats = Mathf.Abs(since - Mathf.Round(since / grid) * grid);
            offMs = offBeats * _conductor.SecPerBeat * 1000f;
            return offMs <= _mods.ScratchWindowMs;
        }

        private static void PlaySfx(SfxId id)
        {
            AudioManager audio = AudioManager.Instance;
            if (audio != null) audio.PlayIfRegistered(id);
        }
    }
}
