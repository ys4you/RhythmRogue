using UnityEngine;

namespace RhythmRogue.Data
{
    /// <summary>
    /// A temporary rule a boss puts on the fight for a set number of bars (the Mayor's decrees,
    /// later rituals and the like). Scheduled by <see cref="Modifiers.BossRulesModifier"/>, which
    /// announces it, starts it a bar later and ends it on time.
    ///
    /// Rules are shared assets and are NOT cloned per fight, so keep no per-fight state on them:
    /// act only through the context in the hooks.
    /// </summary>
    public abstract class BossRule : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Short name shown on the status line, e.g. 'Curfew'.")]
        public string ruleName = "Rule";

        [Tooltip("Headline flashed when the rule is announced.")]
        public string announceText = "Decree!";

        [Tooltip("What the rule does, in a few words, shown on the status line while it runs.")]
        public string statusText = "";

        [Header("When")]
        [Tooltip("How many bars the rule lasts once it starts.")]
        [Min(1)] public int bars = 4;

        [Tooltip("The boss can only pass this rule while its meter is in [min, max]. Ignored when the boss has no meter.")]
        [Range(0f, 1f)] public float minMeter = 0f;
        [Range(0f, 1f)] public float maxMeter = 1f;

        [Header("Sound")]
        [Tooltip("Played with the announcement.")]
        public AudioClip sound;
        [Range(0f, 1f)] public float soundVolume = 0.9f;
        [Range(0.25f, 2f)] public float soundPitch = 1f;

        /// <summary>True when the meter value is in this rule's range (max is exclusive unless it is 1).</summary>
        public bool FitsMeter(float value) => value >= minMeter && (value < maxMeter || maxMeter >= 1f);

        /// <summary>At the announcement, before the rule starts. Set up what the player must see coming.</summary>
        public virtual void OnAnnounced(IBattleContext context, float startBeat, float endBeat) { }

        /// <summary>When the rule starts.</summary>
        public virtual void OnBegin(IBattleContext context) { }

        /// <summary>After every player judgment while the rule runs.</summary>
        public virtual void OnPlayerJudged(IBattleContext context, ModifierJudgment judgment) { }

        /// <summary>When the rule ends, is cancelled (even before it began) or the fight ends. Undo changes here.</summary>
        public virtual void OnEnd(IBattleContext context) { }
    }
}
