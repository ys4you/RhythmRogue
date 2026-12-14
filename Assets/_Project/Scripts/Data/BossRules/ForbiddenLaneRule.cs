using UnityEngine;

namespace RhythmRogue.Data.BossRules
{
    /// <summary>
    /// One lane is off-limits while the rule runs (the Mayor's "No left!"). Its notes are tinted:
    /// pressing one counts as a miss, letting it pass costs nothing. Set up at the announcement, so
    /// the tinted notes are already on screen when the rule starts.
    /// </summary>
    [CreateAssetMenu(fileName = "ForbiddenLaneRule", menuName = "RhythmRogue/Boss Rules/Forbidden Lane", order = 42)]
    public sealed class ForbiddenLaneRule : BossRule
    {
        [Header("Lane")]
        [Tooltip("0 Left, 1 Down, 2 Up, 3 Right.")]
        [Range(0, 3)]
        [SerializeField] private int _lane = 0;

        [Tooltip("Colour of forbidden notes and the lane's receptor. Must stand out from the lane colours " +
                 "and stay visible on the dark lane backdrop.")]
        [SerializeField] private Color _tint = new(0.55f, 0.47f, 0.5f, 0.8f);

        public override void OnAnnounced(IBattleContext context, float startBeat, float endBeat) =>
            context.ForbidLane(_lane, startBeat, endBeat, _tint);

        public override void OnEnd(IBattleContext context) => context.EndForbiddenLanes();
    }
}
