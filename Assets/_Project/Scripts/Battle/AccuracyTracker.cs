using System;
using UnityEngine;
using RhythmRogue.Data;

namespace RhythmRogue.Battle
{
    /// <summary>
    /// Counts the fight's judgments and timing offsets, and grades them (see GradeCalculator).
    /// Fires <see cref="OnChanged"/> after every judged note so the HUD can update.
    /// </summary>
    [DisallowMultipleComponent]
    public class AccuracyTracker : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private JudgmentSystem _judgmentSystem;

        private readonly int[] _counts = new int[4];
        private float _totalAbsOffset;
        private float _totalSignedOffset;
        private int _hitNotes;

        public int TotalNotes { get; private set; }
        public int PerfectCount => _counts[(int)Judgment.Perfect];
        public int GoodCount => _counts[(int)Judgment.Good];
        public int BadCount => _counts[(int)Judgment.Bad];
        public int MissCount => _counts[(int)Judgment.Miss];

        /// <summary>Fired after every judged note.</summary>
        public event Action OnChanged;

        /// <summary>Weighted accuracy in 0..1, like FNF (Perfect 1, Good 0.67, Bad 0.33, Miss 0). 1 before the first note.</summary>
        public float Accuracy => Result.Accuracy;

        /// <summary>The fight's accuracy, grade and clear tag so far.</summary>
        public GradeResult Result => GradeCalculator.Evaluate(PerfectCount, GoodCount, BadCount, MissCount);

        public float AverageAbsOffsetMs => _hitNotes > 0 ? _totalAbsOffset / _hitNotes : 0f;
        public float AverageSignedOffsetMs => _hitNotes > 0 ? _totalSignedOffset / _hitNotes : 0f;

        public string BiasDirection
        {
            get
            {
                float bias = AverageSignedOffsetMs;
                if (Mathf.Abs(bias) < 5f) return "Centered";
                return bias < 0f ? "Early" : "Late";
            }
        }

        private void OnEnable() { if (_judgmentSystem != null) _judgmentSystem.OnJudgment += HandleJudgment; }
        private void OnDisable() { if (_judgmentSystem != null) _judgmentSystem.OnJudgment -= HandleJudgment; }

        private void HandleJudgment(JudgmentResult result)
        {
            TotalNotes++;
            _counts[(int)result.Judgment]++;

            // Only track timing offset for player-triggered hits, not auto-misses
            if (!result.IsAutoMiss)
            {
                _hitNotes++;
                _totalAbsOffset += Mathf.Abs(result.AdjustedOffsetMs);
                _totalSignedOffset += result.AdjustedOffsetMs;
            }
            OnChanged?.Invoke();
        }

        /// <summary>Dev tools only: replace the judgment counts (used by the "win &lt;grade&gt;" console command). Clears the timing offsets.</summary>
        public void DevSetCounts(int perfect, int good, int bad, int miss)
        {
            _counts[(int)Judgment.Perfect] = Mathf.Max(0, perfect);
            _counts[(int)Judgment.Good] = Mathf.Max(0, good);
            _counts[(int)Judgment.Bad] = Mathf.Max(0, bad);
            _counts[(int)Judgment.Miss] = Mathf.Max(0, miss);
            TotalNotes = PerfectCount + GoodCount + BadCount + MissCount;
            _hitNotes = 0;
            _totalAbsOffset = 0f;
            _totalSignedOffset = 0f;
            OnChanged?.Invoke();
        }

        public void Reset()
        {
            TotalNotes = 0;
            _hitNotes = 0;
            _totalAbsOffset = 0f;
            _totalSignedOffset = 0f;
            for (int i = 0; i < _counts.Length; i++) _counts[i] = 0;
            OnChanged?.Invoke();
        }
    }
}
