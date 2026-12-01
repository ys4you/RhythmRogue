using UnityEngine;

namespace RhythmRogue.Map
{
    /// <summary>
    /// The map's beat clock. It reads the audio clock, so map animations never drift from the
    /// music. The map track has no beat grid, so the tempo is a setting (SpiralMapView copies it
    /// from the MapTheme). Values are static so any map sprite can read them; without an
    /// instance in the scene they fall back to 100 BPM.
    /// </summary>
    public class MapBeat : MonoBehaviour
    {
        [Tooltip("Tempo the map pulses to.")]
        [SerializeField, Min(1f)] private float _bpm = 100f;

        [Tooltip("How long the on-beat pulse lasts, in beats.")]
        [SerializeField, Range(0.05f, 1f)] private float _pulseLength = 0.2f;

        private static float s_bpm = 100f;
        private static float s_pulseLength = 0.2f;

        /// <summary>Beats since the audio clock started, including the fraction into the current beat.</summary>
        public static double Beats => UnityEngine.AudioSettings.dspTime * s_bpm / 60.0;

        /// <summary>How far into the current beat we are, from 0 to 1.</summary>
        public static float Phase
        {
            get
            {
                double beats = Beats;
                return (float)(beats - System.Math.Floor(beats));
            }
        }

        /// <summary>True for a short moment right after each beat.</summary>
        public static bool OnBeat => Phase < s_pulseLength;

        /// <summary>Change the tempo at runtime.</summary>
        public void SetBpm(float bpm)
        {
            _bpm = Mathf.Max(1f, bpm);
            s_bpm = _bpm;
        }

        private void OnEnable()
        {
            s_bpm = Mathf.Max(1f, _bpm);
            s_pulseLength = _pulseLength;
        }

        private void OnValidate() => OnEnable();
    }
}
