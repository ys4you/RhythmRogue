using System;
using RhythmRogue.Util;
using UnityEngine;

namespace RhythmRogue.Core
{
    /// <summary>
    /// Central beat clock. Tracks song position in beats via AudioSettings.dspTime
    /// for audio-thread precision. All timing-dependent systems read from this singleton.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(AudioSource))]
    public class Conductor : Util.Singleton<Conductor>, IConductor
    {
        private AudioSource _audioSource;

        // DSP timing
        private double _dspSongStartTime;
        private double _dspPauseTime;
        private double _totalPausedDuration;
        private float _songOffset;
        private float _calibrationSeconds;

        // BPM tracking
        private float _bpm;
        private float _secPerBeat;
        private float _bpmChangeBeatOrigin;
        private double _bpmChangeDspOrigin;

        // Tempo: song speed relative to the BPM passed to Play (1 = normal)
        private float _baseBpm;
        private float _tempo = 1f;
        private float _tempoFrom = 1f;
        private float _tempoTo = 1f;
        private float _rampStartBeat;
        private float _rampBeats;
        private bool _ramping;

        // Beat events
        private int _lastReportedBeat = -1;
        private int _lastReportedHalfBeat = -1;

        private bool _isPlaying;
        private bool _isPaused;

        public float SongPositionInBeats { get; private set; }
        public float SongPositionInSeconds { get; private set; }
        public int CurrentBeat { get; private set; }
        public float SecPerBeat => _secPerBeat;
        public float BPM => _bpm;
        public float Tempo => _tempo;

        /// <summary>The tempo being ramped to, or the current tempo when no ramp is running.</summary>
        public float TargetTempo => _ramping ? _tempoTo : _tempo;
        public bool IsPlaying => _isPlaying;
        public bool IsPaused => _isPaused;

        public event Action<int> OnBeat;
        public event Action<int> OnHalfBeat;
        public event Action<float, float> OnBpmChanged;
        public event Action OnSongFinished;

        /// <summary>Assign the clip the conductor will play. Call before <see cref="Play"/>.</summary>
        public void SetClip(AudioClip clip)
        {
            if (_audioSource == null) _audioSource = GetComponent<AudioSource>();
            _audioSource.clip = clip;
        }

        // The conductor is the battle's beat clock; it has no reason to outlive the battle scene.
        // Scene-scoped (not DontDestroyOnLoad) so each battle gets a fresh instance instead of a
        // persistent one that the next scene's placed conductor would collide with.
        protected override bool Persistent => false;

        protected override void Awake()
        {
            base.Awake();
            _audioSource = GetComponent<AudioSource>();
            _audioSource.playOnAwake = false;
        }

        private void Update()
        {
            if (!_isPlaying || _isPaused) return;

            if (!_audioSource.isPlaying && SongPositionInSeconds > 0.5f)
            {
                _isPlaying = false;
                OnSongFinished?.Invoke();
                return;
            }

            UpdateTiming();
            UpdateTempoRamp();
            CheckBeatEvents();
        }

        public void Play(float bpm, float songOffset = 0f)
        {
            if (_audioSource.clip == null) { GameLog.Error("[Conductor] No AudioClip assigned."); return; }

            _songOffset = songOffset;
            _calibrationSeconds = RhythmRogue.Core.Audio.AudioSettings.CalibrationOffsetSeconds;
            _bpm = bpm;
            _baseBpm = bpm;
            _secPerBeat = 60f / _bpm;
            _tempo = 1f;
            _ramping = false;
            _audioSource.pitch = 1f;
            _bpmChangeBeatOrigin = 0f;
            _totalPausedDuration = 0.0;
            _lastReportedBeat = -1;
            _lastReportedHalfBeat = -1;

            // PlayScheduled aligns to the audio buffer boundary for precise start. The song begins
            // immediately; the opening runway is provided by the chart itself (a short note-free
            // intro, see PatternAssembler lead-in), not by delaying the audio.
            double startDsp = AudioSettings.dspTime + 0.1;
            _dspSongStartTime = startDsp;
            _bpmChangeDspOrigin = _dspSongStartTime;
            _audioSource.PlayScheduled(startDsp);

            _isPlaying = true;
            _isPaused = false;
            GameLog.Info($"[Conductor] Playing at {_bpm} BPM, offset {_songOffset}s");
        }

        public void Pause()
        {
            if (!_isPlaying || _isPaused) return;
            _isPaused = true;
            _dspPauseTime = AudioSettings.dspTime;
            _audioSource.Pause();
        }

        public void Resume()
        {
            if (!_isPlaying || !_isPaused) return;
            _totalPausedDuration += AudioSettings.dspTime - _dspPauseTime;
            _isPaused = false;
            _audioSource.UnPause();
        }

        public void Stop()
        {
            _isPlaying = false;
            _isPaused = false;
            _audioSource.Stop();
            _audioSource.pitch = 1f;
            _tempo = 1f;
            _ramping = false;
            SongPositionInBeats = 0f;
            SongPositionInSeconds = 0f;
            CurrentBeat = 0;
            _lastReportedBeat = -1;
            _lastReportedHalfBeat = -1;
        }

        public void SetBPM(float newBpm)
        {
            if (newBpm <= 0f) { GameLog.Error($"[Conductor] Invalid BPM: {newBpm}"); return; }
            if (newBpm == _bpm) return;

            float oldBpm = _bpm;

            // Snapshot current position before changing BPM to prevent drift
            _bpmChangeBeatOrigin = SongPositionInBeats;
            _bpmChangeDspOrigin = AdjustedDspTime();

            _bpm = newBpm;
            _secPerBeat = 60f / _bpm;
            GameLog.Info($"[Conductor] BPM changed: {oldBpm} -> {newBpm} at beat {_bpmChangeBeatOrigin:F2}");
            OnBpmChanged?.Invoke(oldBpm, newBpm);
        }

        /// <summary>
        /// Play the song faster or slower: 1 is normal, 1.1 is 10% faster (the pitch rises with it).
        /// Audio speed and beat clock change together, so the chart stays on the music.
        /// Ramps over <paramref name="rampBeats"/> beats of song time; 0 is instant.
        /// </summary>
        public void SetTempo(float multiplier, float rampBeats = 0f)
        {
            multiplier = Mathf.Clamp(multiplier, 0.5f, 2f);
            if (!_isPlaying || rampBeats <= 0f)
            {
                _ramping = false;
                ApplyTempo(multiplier);
                return;
            }

            _tempoFrom = _tempo;
            _tempoTo = multiplier;
            _rampStartBeat = SongPositionInBeats;
            _rampBeats = rampBeats;
            _ramping = true;
        }

        private void UpdateTempoRamp()
        {
            if (!_ramping) return;
            float t = Mathf.Clamp01((SongPositionInBeats - _rampStartBeat) / _rampBeats);
            ApplyTempo(Mathf.Lerp(_tempoFrom, _tempoTo, t));
            if (t < 1f) return;

            _ramping = false;
            GameLog.Info($"[Conductor] Tempo x{_tempo:F2} ({_bpm:F1} BPM) at beat {SongPositionInBeats:F1}");
            OnBpmChanged?.Invoke(_baseBpm * _tempoFrom, _bpm);
        }

        /// <summary>Set audio pitch and beat clock to the tempo, re-anchored at the current beat so nothing jumps.</summary>
        private void ApplyTempo(float multiplier)
        {
            if (Mathf.Approximately(multiplier, _tempo)) return;

            if (_isPlaying && _baseBpm > 0f)
            {
                double dspNow = AdjustedDspTime();
                if (dspNow >= _dspSongStartTime)
                {
                    _bpmChangeBeatOrigin += (float)((dspNow - _bpmChangeDspOrigin) / _secPerBeat);
                    _bpmChangeDspOrigin = dspNow;
                }
            }

            _tempo = multiplier;
            if (_baseBpm > 0f)
            {
                _bpm = _baseBpm * multiplier;
                _secPerBeat = 60f / _bpm;
            }
            if (_audioSource != null) _audioSource.pitch = multiplier;
        }

        // Combined timing offset (the song's authored offset plus the player's latency
        // calibration), subtracted from the DSP clock so it shifts note visuals AND hit
        // detection together, since both read SongPositionInBeats. Snapshotted at Play.
        private double AdjustedDspTime() => AudioSettings.dspTime - _totalPausedDuration - (_songOffset + _calibrationSeconds);

        // Beat position = origin at last BPM change + beats elapsed since
        private void UpdateTiming()
        {
            double dspNow = AdjustedDspTime();
            if (dspNow < _dspSongStartTime) return;

            SongPositionInSeconds = (float)(dspNow - _dspSongStartTime);
            float beatsSinceBpmChange = (float)((dspNow - _bpmChangeDspOrigin) / _secPerBeat);
            SongPositionInBeats = _bpmChangeBeatOrigin + beatsSinceBpmChange;
            CurrentBeat = Mathf.FloorToInt(SongPositionInBeats);
        }

        private void CheckBeatEvents()
        {
            if (CurrentBeat > _lastReportedBeat && SongPositionInBeats >= 0f)
            {
                _lastReportedBeat = CurrentBeat;
                OnBeat?.Invoke(CurrentBeat);
            }

            int halfBeat = Mathf.FloorToInt(SongPositionInBeats * 2f);
            if (halfBeat > _lastReportedHalfBeat && SongPositionInBeats >= 0f)
            {
                _lastReportedHalfBeat = halfBeat;
                OnHalfBeat?.Invoke(halfBeat);
            }
        }

        protected override void OnDestroy()
        {
            OnBeat = null; OnHalfBeat = null; OnBpmChanged = null; OnSongFinished = null;
            base.OnDestroy();
        }
    }
}
