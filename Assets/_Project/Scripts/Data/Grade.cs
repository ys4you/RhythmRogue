namespace RhythmRogue.Data
{
    /// <summary>A fight's letter grade, worst to best, so grades compare with &lt; and &gt;.</summary>
    public enum Grade
    {
        D,
        C,
        B,
        A,
        S,
        SPlus
    }

    /// <summary>
    /// A fight's clear tag, our take on FNF's FC ratings: Perfect Pitch (every note Perfect),
    /// Clean Take (no misses), Rough Mix (a few misses), or none.
    /// </summary>
    public enum ClearTag
    {
        None,
        RoughMix,
        CleanTake,
        PerfectPitch
    }
}
