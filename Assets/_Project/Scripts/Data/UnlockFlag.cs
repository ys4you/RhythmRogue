using UnityEngine;

namespace RhythmRogue.Data
{
    /// <summary>
    /// A standalone unlockable that isn't a relic or an event, such as a difficulty tier. Code
    /// checks it through <see cref="IUnlockState"/>, the same way the pools check relics.
    /// Create via: Assets > Create > RhythmRogue > Data > Unlock Flag
    /// </summary>
    [CreateAssetMenu(fileName = "NewUnlockFlag", menuName = "RhythmRogue/Data/Unlock Flag")]
    public class UnlockFlag : ScriptableObject, IUnlockable
    {
        [Tooltip("Shown to the player, e.g. 'Hard difficulty'.")]
        [SerializeField] private string _displayName = "New Unlock";

        [Tooltip("Stable save id, e.g. unlock.difficulty_hard. Never change it once set.")]
        [SerializeField] private string _unlockId = "";

        [Tooltip("If on, the player must unlock this before it can be used.")]
        [SerializeField] private bool _startsLocked = true;

        /// <inheritdoc/>
        public string UnlockId => _unlockId;

        /// <inheritdoc/>
        public bool StartsLocked => _startsLocked;

        /// <inheritdoc/>
        public string UnlockName => _displayName;
    }
}
