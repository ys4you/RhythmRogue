namespace RhythmRogue.Data
{
    /// <summary>
    /// Content that can start locked and be unlocked permanently across runs (relics, events).
    /// </summary>
    public interface IUnlockable
    {
        /// <summary>Stable id stored in the save file. Never change it once players have saves.</summary>
        string UnlockId { get; }

        /// <summary>True if the player must unlock this before it can appear in a run.</summary>
        bool StartsLocked { get; }

        /// <summary>Name shown to the player, e.g. in an unlock pop-up.</summary>
        string UnlockName { get; }
    }
}
