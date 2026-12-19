using UnityEngine;

namespace RhythmRogue.Data
{
    /// <summary>Whether the battle stats overlay (judgment counts and combo) is shown. Saved in PlayerPrefs, on by default.</summary>
    public static class StatsOverlaySetting
    {
        private const string PrefsKey = "RhythmRogue_StatsOverlay";
        private static int _cached = -1;

        /// <summary>True when the overlay is shown.</summary>
        public static bool Enabled
        {
            get { if (_cached < 0) _cached = PlayerPrefs.GetInt(PrefsKey, 1); return _cached != 0; }
            set { _cached = value ? 1 : 0; PlayerPrefs.SetInt(PrefsKey, _cached); PlayerPrefs.Save(); }
        }

        /// <summary>Flip the setting.</summary>
        public static void Toggle() => Enabled = !Enabled;
    }
}
