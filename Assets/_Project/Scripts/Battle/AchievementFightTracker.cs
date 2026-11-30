using System.Collections.Generic;
using RhythmRogue.Core;
using RhythmRogue.Data;

namespace RhythmRogue.Battle
{
    /// <summary>
    /// Watches one fight for the moments achievements care about (perfect choruses, clean
    /// counter-attacks, guard blocks) and reports a <see cref="FightFacts"/> when it ends.
    /// Owned by BattleManager: Tick every frame while the song plays, Finish once.
    /// </summary>
    public sealed class AchievementFightTracker
    {
        // A chorus only counts as perfect with at least this many judged notes, so a sparse one isn't free.
        private const int MinChorusNotes = 8;
        // Counter notes further apart than this belong to different bursts.
        private const float BurstGapBeats = 8f;
        // Beats around a burst that still count toward it, so late hits and early misses are caught.
        private const float BurstGraceBeats = 1f;

        private sealed class Burst
        {
            public float Start, End;
            public bool Damaged, Done;
        }

        private readonly JudgmentSystem _judgment;
        private readonly DamagePipeline _damage;
        private readonly Conductor _conductor;
        private readonly BattleContext _context;

        private readonly List<SongSection> _choruses = new();
        private readonly int[] _chorusNotes;
        private readonly bool[] _chorusDirty;
        private readonly bool[] _chorusDone;
        private readonly float _finalChorusStart = float.MinValue;

        private readonly List<Burst> _bursts = new();
        private int _counterNotesSeen;

        private int _blocked;
        private bool _perfectChorus;
        private bool _cleanCounterAttack;
        private bool _finished;

        /// <summary>
        /// Starts tracking. Sections come from the song's beat map (null for an authored chart);
        /// context is the modifier context, or null when the enemy has no modifiers.
        /// </summary>
        public AchievementFightTracker(JudgmentSystem judgment, DamagePipeline damage, Conductor conductor,
            IReadOnlyList<SongSection> sections, BattleContext context)
        {
            _judgment = judgment;
            _damage = damage;
            _conductor = conductor;
            _context = context;

            if (sections != null)
            {
                for (int i = 0; i < sections.Count; i++)
                {
                    if (sections[i].type != SongSectionType.Chorus) continue;
                    _choruses.Add(sections[i]);
                    if (sections[i].startBeat > _finalChorusStart) _finalChorusStart = sections[i].startBeat;
                }
            }
            _chorusNotes = new int[_choruses.Count];
            _chorusDirty = new bool[_choruses.Count];
            _chorusDone = new bool[_choruses.Count];

            if (_judgment != null) _judgment.OnJudgment += OnJudgment;
            if (_damage != null)
            {
                _damage.OnEnemyNoteBlocked += OnBlocked;
                _damage.OnDamageDealt += OnDamage;
            }
        }

        private float Beat => _conductor != null ? _conductor.SongPositionInBeats : 0f;

        /// <summary>Closes choruses and bursts the song has moved past. Call every frame while playing.</summary>
        public void Tick()
        {
            if (_finished) return;
            float beat = Beat;

            for (int i = 0; i < _choruses.Count; i++)
            {
                if (_chorusDone[i] || beat < _choruses[i].endBeat) continue;
                _chorusDone[i] = true;
                if (!_chorusDirty[i] && _chorusNotes[i] >= MinChorusNotes) _perfectChorus = true;
            }

            SyncBursts();
            foreach (Burst b in _bursts)
            {
                if (b.Done || beat < b.End + BurstGraceBeats) continue;
                b.Done = true;
                if (!b.Damaged) _cleanCounterAttack = true;
            }
        }

        /// <summary>Stops tracking and reports the fight to AchievementService. Later calls do nothing.</summary>
        public void Finish(bool victory, bool isBoss, bool isElite, int misses, int maxCombo, RunState runState)
        {
            if (_finished) return;
            Tick();
            _finished = true;
            Unsubscribe();

            var facts = new FightFacts
            {
                Victory = victory,
                IsBoss = isBoss,
                IsElite = isElite,
                Misses = misses,
                MaxCombo = maxCombo,
                RelicCount = runState != null && runState.ActiveRelics != null ? runState.ActiveRelics.Count : 0,
                ShopPurchasesThisRun = runState != null ? runState.ShopPurchasesThisRun : 0,
                Tier = runState != null ? runState.Tier : DifficultyTier.Normal,
                EnemyNotesBlocked = _blocked,
                EnemyRevived = _context != null && _context.EnemyRevived,
                KilledBeforeFinalChorus = victory && _choruses.Count > 0 && Beat < _finalChorusStart,
                PerfectChorus = _perfectChorus,
                CleanCounterAttack = _cleanCounterAttack
            };
            AchievementService.Instance.ReportFight(facts);
        }

        /// <summary>Stops tracking without reporting, e.g. when the player quits mid-fight.</summary>
        public void Dispose()
        {
            _finished = true;
            Unsubscribe();
        }

        private void Unsubscribe()
        {
            if (_judgment != null) _judgment.OnJudgment -= OnJudgment;
            if (_damage != null)
            {
                _damage.OnEnemyNoteBlocked -= OnBlocked;
                _damage.OnDamageDealt -= OnDamage;
            }
        }

        private void OnJudgment(JudgmentResult result)
        {
            float beat = Beat;
            for (int i = 0; i < _choruses.Count; i++)
            {
                if (!_choruses[i].ContainsBeat(beat)) continue;
                _chorusNotes[i]++;
                if (result.Judgment != Judgment.Perfect) _chorusDirty[i] = true;
                return;
            }
        }

        private void OnBlocked() => _blocked++;

        private void OnDamage(DamageResult result)
        {
            if (!result.IsPlayerDamage || result.Amount <= 0) return;
            float beat = Beat;
            foreach (Burst b in _bursts)
                if (!b.Done && beat >= b.Start - BurstGraceBeats && beat <= b.End + BurstGraceBeats)
                    b.Damaged = true;
        }

        // Groups counter-attack notes the modifier added into bursts. Only looks at notes added
        // since the last call, so a later phase's bursts append without touching earlier ones.
        private void SyncBursts()
        {
            if (_context == null) return;
            IReadOnlyList<float> beats = _context.CounterNoteBeats;
            if (beats.Count == _counterNotesSeen) return;

            var fresh = new List<float>(beats.Count - _counterNotesSeen);
            for (int i = _counterNotesSeen; i < beats.Count; i++) fresh.Add(beats[i]);
            _counterNotesSeen = beats.Count;
            fresh.Sort();

            Burst current = null;
            foreach (float beat in fresh)
            {
                if (current == null || beat - current.End > BurstGapBeats)
                {
                    current = new Burst { Start = beat, End = beat };
                    _bursts.Add(current);
                }
                else current.End = beat;
            }
        }
    }
}
