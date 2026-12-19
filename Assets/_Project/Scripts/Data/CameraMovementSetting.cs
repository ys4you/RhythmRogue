using UnityEngine;

namespace RhythmRogue.Data
{
    /// <summary>Whether the battle camera follows whoever is singing. Saved in PlayerPrefs, on by default.</summary>
    public static class CameraMovementSetting
    {
        private const string PrefsKey = "RhythmRogue_CameraMovement";
        private static int _cached = -1;

        /// <summary>True when the battle camera moves.</summary>
        public static bool Enabled
        {
            get { if (_cached < 0) _cached = PlayerPrefs.GetInt(PrefsKey, 1); return _cached != 0; }
            set { _cached = value ? 1 : 0; PlayerPrefs.SetInt(PrefsKey, _cached); PlayerPrefs.Save(); }
        }

        /// <summary>Flip the setting.</summary>
        public static void Toggle() => Enabled = !Enabled;
    }
}
