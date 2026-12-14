using System.Collections.Generic;
using UnityEngine;

namespace RhythmRogue.Data
{
    /// <summary>
    /// Which instrument stem a beat marker was detected in, and the selector an
    /// enemy uses to choose which stream of markers drives its chart.
    ///
    /// On a <see cref="BeatMarker"/>, this is the stem the marker came from. The
    /// generator separates the track into stems (drums / bass / melody) and tags
    /// every marker accordingly, so a kick and a bass note on the same beat become
    /// two separate tagged markers. Markers are never tagged <see cref="All"/>.
    ///
    /// On a selector (<c>EnemyData.chartInstrument</c>), <see cref="All"/> means
    /// "use every marker regardless of stem" (the busiest chart, all instruments
    /// layered), while a specific value keeps only markers from that one stem so the
    /// chart follows that instrument. Because every stem's markers are baked into the
    /// SongBeatMap, this selection is a pure Inspector choice at edit time: no
    /// regeneration is needed to switch which instrument the chart follows.
    /// </summary>
    public enum ChartInstrument
    {
        /// <summary>Selector only: use markers from every stem (all instruments layered).</summary>
        All,

        /// <summary>Percussive stem: kicks, snares, hats. The steady rhythmic backbone.</summary>
        Drums,

        /// <summary>Low end of the harmonic stem: bassline. Sparse, on-the-beat groove.</summary>
        Bass,

        /// <summary>Mid/high of the harmonic stem: lead, vocal, melodic content. Expressive, busier.</summary>
        Melody
    }

    /// <summary>
    /// A stretch of the song, in beats, where the chart follows a different instrument than the
    /// enemy's Chart Instrument (for example the intro on Melody while the rest follows Drums).
    /// Start is included, end is not.
    /// </summary>
    [System.Serializable]
    public struct InstrumentRange
    {
        [Tooltip("First beat of the stretch.")]
        public float startBeat;

        [Tooltip("Beat where the stretch ends (not included).")]
        public float endBeat;

        [Tooltip("Instrument the chart follows in this stretch.")]
        public ChartInstrument instrument;

        /// <summary>The instrument to follow at a beat: the first range covering it, else the fallback.</summary>
        public static ChartInstrument At(float beat, ChartInstrument fallback, IReadOnlyList<InstrumentRange> ranges)
        {
            if (ranges == null) return fallback;
            for (int i = 0; i < ranges.Count; i++)
                if (beat >= ranges[i].startBeat && beat < ranges[i].endBeat) return ranges[i].instrument;
            return fallback;
        }
    }
}
