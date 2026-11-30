using UnityEngine;
using RhythmRogue.Data;

namespace RhythmRogue.Core
{
    /// <summary>
    /// The one shared copy of the player's profile. UnlockService and AchievementService both
    /// change it and then call <see cref="Save"/>, so they never overwrite each other.
    /// </summary>
    public static class ProfileService
    {
        private static ProfileData _current;

        /// <summary>The loaded profile. Loads from disk on first use.</summary>
        public static ProfileData Current => _current ??= ProfileStore.Load();

        /// <summary>Writes the current profile to disk.</summary>
        public static void Save() => ProfileStore.Save(Current);

        // Domain reload can be off in the Editor, so drop the cached profile every play session.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _current = null;
    }
}
