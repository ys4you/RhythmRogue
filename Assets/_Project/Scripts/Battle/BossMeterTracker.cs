using UnityEngine;
using RhythmRogue.Core.Audio;
using RhythmRogue.Data;

namespace RhythmRogue.Battle
{
    /// <summary>
    /// The live value of a boss meter for one fight. Moved by player judgments, drawn by the
    /// <see cref="BossHud"/>, read by boss rules through the battle context. The BossMeter asset is
    /// config only and is never changed.
    /// </summary>
    public sealed class BossMeterTracker
    {
        // How far below a mark the meter must drop before that mark can cue again. Stops a meter
        // hovering on a mark from cheering and booing every few notes.
        private const float CueHysteresis = 0.03f;

        private readonly BossMeter _config;
        private readonly BossHud _hud;
        private readonly bool[] _aboveMark;

        public float Value { get; private set; }

        public BossMeterTracker(BossMeter config, BossHud hud)
        {
            _config = config;
            _hud = hud;
            Value = Mathf.Clamp01(config.startValue);

            int marks = config.marks != null ? config.marks.Length : 0;
            _aboveMark = new bool[marks];
            for (int i = 0; i < marks; i++) _aboveMark[i] = Value >= config.marks[i];

            if (_hud != null) _hud.ShowMeter(config.displayName, config.fillColor, config.marks, Value);
        }

        /// <summary>Move the meter for one judgment. Grade: 0 Perfect, 1 Good, 2 Bad, 3 Miss.</summary>
        public void Apply(int grade) => Set(Value + _config.DeltaFor(grade));

        /// <summary>Set the meter directly (also used by the dev console).</summary>
        public void Set(float value)
        {
            Value = Mathf.Clamp01(value);
            if (_hud != null) _hud.SetMeter(Value);
            CheckMarks();
        }

        /// <summary>Play the rise or fall cue when the meter crosses a mark.</summary>
        private void CheckMarks()
        {
            for (int i = 0; i < _aboveMark.Length; i++)
            {
                float mark = _config.marks[i];
                if (!_aboveMark[i] && Value >= mark)
                {
                    _aboveMark[i] = true;
                    Play(_config.riseSound);
                }
                else if (_aboveMark[i] && Value < mark - CueHysteresis)
                {
                    _aboveMark[i] = false;
                    Play(_config.fallSound);
                }
            }
        }

        private void Play(AudioClip clip)
        {
            AudioManager mgr = AudioManager.Instance;
            if (mgr != null) mgr.PlayClip(clip, _config.cueVolume);
        }
    }
}
