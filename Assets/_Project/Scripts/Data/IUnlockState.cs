namespace RhythmRogue.Data
{
    /// <summary>
    /// Read-only view of what the player has unlocked. Lives in Data so pools can filter on it
    /// without referencing Core. Implemented by <c>UnlockService</c>.
    /// </summary>
    public interface IUnlockState
    {
        /// <summary>True if the item may appear in a run: it never started locked, or it was unlocked.</summary>
        bool IsUnlocked(IUnlockable item);
    }
}
