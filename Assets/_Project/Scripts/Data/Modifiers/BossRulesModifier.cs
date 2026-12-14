using System.Collections.Generic;
using UnityEngine;
using RhythmRogue.Util;

namespace RhythmRogue.Data.Modifiers
{
    /// <summary>
    /// The boss passes temporary rules during the fight (the Mayor's decrees). One at a time: the
    /// boss picks a rule that fits its meter, announces it in the quietest bar it can find, starts
    /// it a bar later (so the player can glance at it) and ends it after its bars run out. An
    /// optional finale rule takes over when the boss is low on HP (or at a point in the song, or a
    /// fight phase) and stays until the song ends.
    ///
    /// All the content is data: the rules are assets, this only schedules them.
    /// </summary>
    [CreateAssetMenu(fileName = "BossRules", menuName = "RhythmRogue/Modifiers/Boss Rules", order = 32)]
    public sealed class BossRulesModifier : EnemyModifier
    {
        [Header("Rules")]
        [Tooltip("Rules the boss can pass. When announced, one whose meter range fits is picked " +
                 "(at random if several fit).")]
        [SerializeField] private List<BossRule> _rules = new();

        [Tooltip("Optional last rule. Cancels the running rule and stays until the song ends.")]
        [SerializeField] private BossRule _finale;

        [Tooltip("Boss HP share (0 to 1) at or below which the finale starts. Works for every skill " +
                 "level, since it follows the fight rather than the song. 0 = off.")]
        [Range(0f, 1f)]
        [SerializeField] private float _finaleAtEnemyHP = 0.35f;

        [Tooltip("Point in the song (0 to 1) where the finale starts. 0 = off. Good players may kill " +
                 "the boss before this point and never see it.")]
        [Range(0f, 1f)]
        [SerializeField] private float _finaleAtSongFraction = 0f;

        [Tooltip("Fight phase that also triggers the finale (Last Stand raises it to 1 on a revive). 0 = off.")]
        [Min(0)]
        [SerializeField] private int _finalePhase = 0;

        [Header("Timing (in bars)")]
        [Tooltip("Beats per bar of this boss's song.")]
        [Range(2, 8)]
        [SerializeField] private int _beatsPerBar = 4;

        [Tooltip("Earliest bar the first rule can be announced in.")]
        [Min(0)]
        [SerializeField] private int _firstBar = 4;

        [Tooltip("Bars after a rule ends before the boss looks for the next announcement.")]
        [Min(0)]
        [SerializeField] private int _gapBars = 4;

        [Tooltip("How many bars ahead the boss looks for the quietest one (fewest player notes) to announce in.")]
        [Min(1)]
        [SerializeField] private int _searchBars = 4;

        [Tooltip("Bars between the announcement and the rule starting. 1 gives the player a bar of warning.")]
        [Min(1)]
        [SerializeField] private int _warningBars = 1;

        [Tooltip("Bars after the finale is triggered before it is announced. Raise it when another banner fires at the same moment (e.g. a phase trigger after Last Stand).")]
        [Min(0)]
        [SerializeField] private int _finaleDelayBars = 0;

        private enum State { Idle, Planned, Announced, Active, Done }

        // Per-fight state, on the clone the runner makes.
        private State _state;
        private BossRule _current;
        private bool _currentIsFinale;
        private bool _finaleTriggered;
        private float _nextSearchBeat;
        private float _announceBeat;
        private float _startBeat;
        private float _endBeat;
        private int _shownBars;
        private readonly List<BossRule> _fitting = new(4);

        private float BarBeats => _beatsPerBar;

        public override void OnBattleStart(IBattleContext context)
        {
            _state = _rules.Count > 0 ? State.Idle : State.Done;
            _current = null;
            _currentIsFinale = false;
            _finaleTriggered = false;
            _nextSearchBeat = _firstBar * BarBeats;
            _shownBars = -1;
        }

        public override void OnUpdate(IBattleContext context)
        {
            if (context == null) return;
            float beat = context.SongBeat;

            if (!_finaleTriggered && _finale != null && FinaleDue(context, beat))
                TriggerFinale(context, beat);

            switch (_state)
            {
                case State.Idle:
                    if (beat >= _nextSearchBeat) PlanAnnouncement(context, beat);
                    break;
                case State.Planned:
                    if (beat < _announceBeat) break;
                    if (_currentIsFinale) StartRule(context, _current, _startBeat, _endBeat, finale: true);
                    else Announce(context);
                    break;
                case State.Announced:
                    if (beat >= _startBeat) Begin(context);
                    break;
                case State.Active:
                    if (beat >= _endBeat) End(context);
                    break;
            }

            UpdateStatus(context, beat);
        }

        public override void OnPlayerJudged(IBattleContext context, ModifierJudgment judgment)
        {
            if (_state == State.Active && _current != null) _current.OnPlayerJudged(context, judgment);
        }

        public override void OnBattleEnd(IBattleContext context)
        {
            if (_state == State.Announced || _state == State.Active) _current.OnEnd(context);
            _state = State.Done;
            _current = null;
        }

        /// <summary>Pick the quietest of the next few bars to announce in. The rule itself is picked at the announcement.</summary>
        private void PlanAnnouncement(IBattleContext context, float beat)
        {
            int firstBar = Mathf.CeilToInt(beat / BarBeats);
            int bestBar = firstBar;
            int fewest = int.MaxValue;

            for (int i = 0; i < _searchBars; i++)
            {
                float barStart = (firstBar + i) * BarBeats;
                int notes = context.CountPlayerNotes(barStart, barStart + BarBeats);
                if (notes < fewest) { fewest = notes; bestBar = firstBar + i; }
            }

            _announceBeat = bestBar * BarBeats;
            _state = State.Planned;
        }

        private void Announce(IBattleContext context)
        {
            BossRule rule = PickRule(context);
            if (rule == null)
            {
                GameLog.Info($"[BossRules] No rule fits meter {context.Meter:F2}; skipping this window.");
                _state = State.Idle;
                _nextSearchBeat = _announceBeat + _gapBars * BarBeats;
                return;
            }

            float start = _announceBeat + _warningBars * BarBeats;
            float end = start + rule.bars * BarBeats;

            // A rule that would still run when the finale starts is skipped; the finale is next.
            if (_finale != null && end > FinaleBeat(context))
            {
                _state = State.Idle;
                _nextSearchBeat = float.MaxValue;
                return;
            }

            StartRule(context, rule, start, end, finale: false);
        }

        /// <summary>Beat where the finale starts by song position, or MaxValue when that trigger is off.</summary>
        private float FinaleBeat(IBattleContext context) =>
            _finaleAtSongFraction > 0f && context.SongLengthBeats > 0f
                ? context.SongLengthBeats * _finaleAtSongFraction
                : float.MaxValue;

        private bool FinaleDue(IBattleContext context, float beat) =>
            beat >= FinaleBeat(context)
            || (_finaleAtEnemyHP > 0f && context.EnemyMaxHP > 0 && context.EnemyCurrentHP <= context.EnemyMaxHP * _finaleAtEnemyHP)
            || (_finalePhase > 0 && context.Phase >= _finalePhase);

        /// <summary>The finale cancels whatever is running, then is announced after a short delay.</summary>
        private void TriggerFinale(IBattleContext context, float beat)
        {
            _finaleTriggered = true;
            if (_state == State.Announced || _state == State.Active) _current.OnEnd(context);

            float announce = (Mathf.CeilToInt(beat / BarBeats) + _finaleDelayBars) * BarBeats;
            _current = _finale;
            _currentIsFinale = true;
            _announceBeat = announce;
            _startBeat = announce + _warningBars * BarBeats;
            _endBeat = float.MaxValue;
            _state = State.Planned;
            _shownBars = -1;
            context.ShowStatus("");
        }

        private void StartRule(IBattleContext context, BossRule rule, float start, float end, bool finale)
        {
            _current = rule;
            _currentIsFinale = finale;
            _startBeat = start;
            _endBeat = end;
            _state = State.Announced;
            _shownBars = -1;

            context.Announce(rule.announceText);
            context.PlaySound(rule.sound, rule.soundVolume, rule.soundPitch);
            rule.OnAnnounced(context, start, end);
            GameLog.Info($"[BossRules] {rule.ruleName} announced at beat {_announceBeat:F1}, " +
                         $"runs {start:F1} to {(finale ? "the end" : end.ToString("F1"))}, meter {context.Meter:F2}.");
        }

        private void Begin(IBattleContext context)
        {
            _state = State.Active;
            _shownBars = -1;
            _current.OnBegin(context);
        }

        private void End(IBattleContext context)
        {
            _current.OnEnd(context);
            _current = null;
            _state = State.Idle;
            _nextSearchBeat = _endBeat + _gapBars * BarBeats;
            context.ShowStatus("");
        }

        private BossRule PickRule(IBattleContext context)
        {
            _fitting.Clear();
            for (int i = 0; i < _rules.Count; i++)
            {
                BossRule rule = _rules[i];
                if (rule != null && (!context.HasMeter || rule.FitsMeter(context.Meter))) _fitting.Add(rule);
            }
            if (_fitting.Count == 0) return null;
            return _fitting[context.Rng.Range(0, _fitting.Count)];
        }

        /// <summary>Keep the status line current: "CURFEW in 1 bar", then "CURFEW: the song speeds up (3)".</summary>
        private void UpdateStatus(IBattleContext context, float beat)
        {
            if (_current == null || _state == State.Planned) return;

            string name = _current.ruleName.ToUpperInvariant();
            if (_state == State.Announced)
            {
                int bars = Mathf.Max(1, Mathf.CeilToInt((_startBeat - beat) / BarBeats));
                if (bars == _shownBars) return;
                _shownBars = bars;
                context.ShowStatus(bars == 1 ? $"{name} in 1 bar" : $"{name} in {bars} bars");
                return;
            }

            if (_state != State.Active) return;
            if (_currentIsFinale)
            {
                if (_shownBars == 0) return;
                _shownBars = 0;
                context.ShowStatus($"{name}: {_current.statusText}");
                return;
            }

            int left = Mathf.Max(1, Mathf.CeilToInt((_endBeat - beat) / BarBeats));
            if (left == _shownBars) return;
            _shownBars = left;
            context.ShowStatus($"{name}: {_current.statusText} ({left})");
        }
    }
}
