using UnityEngine;

namespace RhythmRogue.Data
{
    /// <summary>
    /// One achievement: how to earn it and what it unlocks. Completion is saved by id in the
    /// profile, so never change the id once players have saves.
    /// Create via: Assets > Create > RhythmRogue > Data > Achievement
    /// </summary>
    [CreateAssetMenu(fileName = "NewAchievement", menuName = "RhythmRogue/Data/Achievement")]
    public class AchievementData : ScriptableObject
    {
        [Tooltip("Stable save id, e.g. ach.first_blood. Never change it once set.")]
        public string id = "";

        public string title = "New Achievement";

        [Tooltip("How to earn it, shown as the hint. Phrase it as an instruction without a full stop, " +
                 "e.g. 'Beat the High Priest'.")]
        public string description = "";

        public AchievementCondition condition = new();

        [Tooltip("What completing it unlocks: a relic, an event or an unlock flag. Leave empty for a pure challenge.")]
        public ScriptableObject reward;

        /// <summary>The reward as an unlockable, or null when there is none or it isn't unlockable.</summary>
        public IUnlockable Reward => reward as IUnlockable;
    }
}
