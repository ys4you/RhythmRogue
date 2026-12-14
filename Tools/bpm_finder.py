"""
RhythmRogue BPM Finder
======================
Finds a song's exact tempo and where its first beat falls, for
`beatmap_generator.py --bpm`.

Usage:
    python Tools/bpm_finder.py song.ogg
    python Tools/bpm_finder.py song.ogg --loop-start 10.76 --loop-length 62.608
    nix run .#bpm-finder -- song.ogg

How it works:
    1. Onset strength: how much new sound starts in each ~12 ms slice of the song.
    2. Tempo candidates: tempos where that onset pattern repeats (the tempogram),
       plus their half, double, 2/3 and 3/2 relatives.
    3. Each candidate is fine-tuned by fitting a beat grid (tempo and phase) to the
       onsets over the whole song. A tempo that is slightly off drifts away from the
       music and scores lower, which is what makes the result precise.
    4. Loop points (LOOPSTART/LOOPLENGTH tags in the file, or --loop-start and
       --loop-length in seconds) snap the tempo so the loop is a whole number of bars.
       Composers write loops in whole bars, so this gives the exact BPM.
    5. Candidates are ranked by how well the grid fits, leaning toward the tempo
       people usually tap to. Half and double tempo always fit too, so check the
       top pick by nodding along, or pass a rough tapped tempo with --near.
    6. The first beat: with loop points it comes from the loop start, which sits on
       a beat. Without them, the grid fit can't tell a beat from the off-beat half a
       beat later, so the one closest to the first note of the song wins.

Usage with a rough tapped tempo:
    python Tools/bpm_finder.py song.ogg --near 90

Requirements:
    pip install librosa soundfile numpy scipy   (and ffmpeg for .ogg/.mp3 and tags)
"""

import argparse
import json
import math
import os
import subprocess
import sys

import numpy as np

try:
    import librosa
    from scipy.ndimage import maximum_filter1d
    from scipy.signal import find_peaks
except ImportError:
    print("ERROR: missing packages. Run: pip install librosa soundfile numpy scipy")
    sys.exit(1)

SAMPLE_RATE = 22050
HOP = 256                  # ~11.6 ms per onset frame
PHASES = 64                # grid phases tried per tempo
PRIOR_CENTER_BPM = 120.0   # where people usually tap; used only to rank half/double
SNAP_TOLERANCE = 0.005     # a loop snap may move the tempo at most 0.5%
ONSET_LAG = 0.010          # onset strength peaks about 10 ms after the real attack
ROUND_TOLERANCE = 0.0005   # without a loop, prefer a whole or half BPM within 0.05%
RELATIVES = {1.0: "", 0.5: "half time", 2.0: "double time",
             2 / 3: "2/3 time", 1.5: "3/2 time", 0.75: "3/4 time", 4 / 3: "4/3 time"}
SIMPLE_RATIOS = (0.25, 1 / 3, 0.5, 2 / 3, 0.75, 4 / 3, 1.5, 2.0, 3.0, 4.0)


def read_loop_tags(path):
    """
    Read LOOPSTART and LOOPLENGTH (in samples) from the file's tags with ffprobe.
    Returns (loop_start_s, loop_length_s), or None when the file has no loop tags.
    """
    cmd = ["ffprobe", "-v", "error", "-show_entries",
           "format_tags:stream_tags:stream=sample_rate", "-of", "json", path]
    try:
        out = subprocess.run(cmd, capture_output=True, text=True, check=True).stdout
    except (OSError, subprocess.CalledProcessError):
        return None

    data = json.loads(out or "{}")
    tags = {k.upper(): v for k, v in data.get("format", {}).get("tags", {}).items()}
    rate = None
    for stream in data.get("streams", []):
        tags.update({k.upper(): v for k, v in stream.get("tags", {}).items()})
        rate = rate or int(stream.get("sample_rate") or 0) or None

    try:
        start, length = int(tags["LOOPSTART"]), int(tags["LOOPLENGTH"])
    except (KeyError, ValueError):
        return None
    if not rate or length <= 0:
        return None
    return start / rate, length / rate


def onset_envelope(path):
    """
    Load the song. Returns (onset strength per frame, frame times in s, duration in s,
    time of the first clear note in s).
    """
    y, sr = librosa.load(path, sr=SAMPLE_RATE, mono=True)
    env = librosa.onset.onset_strength(y=y, sr=sr, hop_length=HOP, aggregate=np.median)
    times = librosa.times_like(env, sr=sr, hop_length=HOP) - ONSET_LAG
    # Onset detection misses a note that starts right at 0 (nothing before it to compare
    # with), so the first moment the song gets loud counts as a note too.
    onsets = librosa.onset.onset_detect(onset_envelope=env, sr=sr, hop_length=HOP, units="time")
    first_onset = float(onsets[0]) - ONSET_LAG if len(onsets) else len(y) / sr
    loud = np.flatnonzero(np.abs(y) > 0.05 * np.abs(y).max())
    first_sound = loud[0] / sr if len(loud) else 0.0
    first_note = min(first_onset, first_sound)
    return env, times, len(y) / sr, max(0.0, first_note)


def tempogram_candidates(env, min_bpm, max_bpm, count=5):
    """The tempos where the onset pattern repeats most strongly, strongest first."""
    gram = librosa.feature.tempogram(onset_envelope=env, sr=SAMPLE_RATE, hop_length=HOP,
                                     win_length=512)
    bpms = librosa.tempo_frequencies(gram.shape[0], hop_length=HOP, sr=SAMPLE_RATE)
    strength = gram.mean(axis=1)
    keep = (bpms >= min_bpm) & (bpms <= max_bpm)
    bpms, strength = bpms[keep], strength[keep]
    peaks, _ = find_peaks(strength)
    order = peaks[np.argsort(strength[peaks])[::-1]]
    return [float(bpms[i]) for i in order[:count]]


class GridFitter:
    """Scores how well a beat grid (tempo plus phase) lines up with the song's onsets."""

    def __init__(self, env, times, duration):
        # A 3-frame max filter forgives onsets that land one frame early or late.
        self.env = maximum_filter1d(env, size=3)
        self.times = times
        self.duration = duration
        self.mean = float(self.env.mean()) or 1.0

    def fit(self, bpm, phases=PHASES):
        """Best phase for this tempo. Returns (score, first_beat_s); score 1.0 means no better than chance."""
        period = 60.0 / bpm
        beats = np.arange(int(self.duration / period))
        offsets = np.linspace(0.0, period, phases, endpoint=False)
        grid = offsets[:, None] + beats[None, :] * period
        values = np.interp(grid, self.times, self.env, right=0.0)
        scores = values.mean(axis=1) / self.mean
        best = int(np.argmax(scores))
        return float(scores[best]), float(offsets[best])

    def refine(self, bpm, span=0.03, step=0.02):
        """Search tempos around bpm, coarse then fine. Returns (bpm, score, first_beat_s)."""
        best_bpm, best_score = bpm, -1.0
        for width, inc in ((bpm * span, step), (step * 2, 0.001)):
            centre = best_bpm
            for b in np.arange(centre - width, centre + width + inc / 2, inc):
                score, _ = self.fit(b, phases=32)
                if score > best_score:
                    best_bpm, best_score = float(b), score
        score, first = self.fit(best_bpm, phases=256)
        return best_bpm, score, first


def round_if_close(fitter, bpm, score, first):
    """
    Composers pick round tempos. Without loop points, use a whole or half BPM when it is
    within 0.05% and fits almost as well. Returns (bpm, score, first_beat_s).
    """
    for rounded in (round(bpm), round(bpm * 2) / 2):
        if abs(rounded - bpm) / bpm <= ROUND_TOLERANCE:
            r_score, r_first = fitter.fit(rounded, phases=256)
            if r_score >= 0.98 * score:
                return float(rounded), r_score, r_first
    return bpm, score, first


def snap_to_loop(bpm, loop_length, beats_per_bar):
    """
    Snap a tempo so the loop is a whole number of bars (or, failing that, whole beats).
    Returns (snapped_bpm, description), or (None, reason) when no snap is close enough.
    """
    beats = loop_length * bpm / 60.0
    bars = max(1, round(beats / beats_per_bar))
    snapped = 60.0 * bars * beats_per_bar / loop_length
    if abs(snapped - bpm) / bpm <= SNAP_TOLERANCE:
        return snapped, f"loop = {bars} bars exactly"
    whole = max(1, round(beats))
    snapped = 60.0 * whole / loop_length
    if abs(snapped - bpm) / bpm <= SNAP_TOLERANCE:
        return snapped, f"loop = {whole} beats (not whole bars)"
    return None, f"loop = {beats:.2f} beats, no clean snap"


def describe_intro(loop_start, bpm, beats_per_bar):
    """How the intro (the part before the loop) sits on the grid: whole bars, whole beats or off-beat."""
    beats = loop_start * bpm / 60.0
    frac = beats - round(beats)
    if abs(frac) > 0.05:
        return f"intro {beats:.2f} beats (off the beat)"
    whole = round(beats)
    if whole % beats_per_bar == 0:
        return f"intro {whole // beats_per_bar} bars"
    return f"intro {whole} beats"


def first_beat(bpm, fit_phase, loop, first_note):
    """
    Time of the first beat (0 <= t < one beat). Uses the loop start when it lands on a beat.
    Otherwise picks between the fitted phase and the off-beat half a beat away, whichever is
    closer to the first note. Returns (seconds, source).
    """
    period = 60.0 / bpm
    loop_beats = loop[0] / period if loop else 0.5
    if loop and abs(loop_beats - round(loop_beats)) <= 0.05:
        phase, source = loop[0] % period, "loop start"
    else:
        options = (fit_phase, (fit_phase + period / 2) % period)
        target = first_note % period
        dist = [min(abs(o - target), period - abs(o - target)) for o in options]
        phase, source = options[int(np.argmin(dist))], "first note"
    if phase > period - 0.010:
        phase -= period
    return max(0.0, phase), source


def prior(bpm):
    """Log-normal weight around the usual tapping tempo, one octave wide (as librosa uses)."""
    return math.exp(-0.5 * math.log2(bpm / PRIOR_CENTER_BPM) ** 2)


def analyze(path, loop, min_bpm, max_bpm, beats_per_bar, near=None):
    """
    Find, refine, snap and rank tempo candidates. With near (a rough tapped tempo), the
    candidate closest to it ranks first. Returns (results best first, duration in s).
    """
    env, times, duration, first_note = onset_envelope(path)
    fitter = GridFitter(env, times, duration)

    seeds = tempogram_candidates(env, min_bpm, max_bpm)
    if not seeds:
        return [], duration

    # Refine the strongest seed, then derive its relatives from it exactly, so the half and
    # double lines are precise too. Other seeds are refined on their own.
    main_bpm, main_score, main_first = fitter.refine(seeds[0])
    if not loop:
        main_bpm, main_score, main_first = round_if_close(fitter, main_bpm, main_score, main_first)
    tempos = [(main_bpm * r, None) for r in RELATIVES if min_bpm <= main_bpm * r <= max_bpm]
    tempos += [(seed, "refine") for seed in seeds[1:]]
    if near:
        tempos.insert(0, (near, "refine"))  # always test the tempo the user tapped

    results = []
    for seed, mode in tempos:
        if mode == "refine":
            bpm, score, first = fitter.refine(seed)
            # A seed that is a simple ratio of the main tempo gets that exact ratio.
            ratio = next((r for r in SIMPLE_RATIOS if abs(bpm / main_bpm - r) / r < 0.005), None)
            if ratio:
                bpm = main_bpm * ratio
                score, first = fitter.fit(bpm, phases=256)
        else:
            bpm = seed
            score, first = fitter.fit(bpm, phases=256)
        note = ""
        if not loop:
            bpm, score, first = round_if_close(fitter, bpm, score, first)
        if loop:
            snapped, note = snap_to_loop(bpm, loop[1], beats_per_bar)
            if snapped:
                bpm = snapped
                score, first = fitter.fit(bpm, phases=256)
            note += ", " + describe_intro(loop[0], bpm, beats_per_bar)
        if any(abs(bpm - r["bpm"]) / bpm < 0.004 for r in results):
            continue
        beat, source = first_beat(bpm, first, loop, first_note)
        rank = score * prior(bpm)
        results.append({"bpm": bpm, "score": score, "first_beat": beat, "beat_source": source,
                        "loop_note": note, "rank": rank})

    if near:
        # Closest to the tapped tempo, among the candidates that fit well enough to be real.
        good = 0.75 * max(r["score"] for r in results)
        for r in results:
            r["rank"] = -abs(math.log2(r["bpm"] / near)) + (0.0 if r["score"] >= good else -10.0)
    results.sort(key=lambda r: r["rank"], reverse=True)
    top = results[0]["bpm"]
    for r in results:
        ratio = r["bpm"] / top
        r["relation"] = next((name for k, name in RELATIVES.items() if abs(ratio - k) < 0.02), "")
    return results, duration


def format_bpm(bpm):
    """Three decimals, without trailing zeros (112.5, 134.665, 92)."""
    return f"{bpm:.3f}".rstrip("0").rstrip(".")


def main():
    parser = argparse.ArgumentParser(description="Find a song's exact BPM and first beat.")
    parser.add_argument("audio", help="Path to the audio file (WAV, OGG, MP3, FLAC)")
    parser.add_argument("--loop-start", type=float, help="Loop start in seconds")
    parser.add_argument("--loop-length", type=float, help="Loop length in seconds")
    parser.add_argument("--min-bpm", type=float, default=50.0)
    parser.add_argument("--max-bpm", type=float, default=220.0)
    parser.add_argument("--beats-per-bar", type=int, default=4)
    parser.add_argument("--near", type=float, help="Rough tempo you tapped; picks the closest candidate")
    parser.add_argument("--json", action="store_true", help="Print the results as JSON")
    args = parser.parse_args()

    if not os.path.isfile(args.audio):
        print(f"ERROR: file not found: {args.audio}")
        sys.exit(1)

    loop, loop_source = None, ""
    if args.loop_length:
        loop, loop_source = (args.loop_start or 0.0, args.loop_length), "from arguments"
    else:
        loop = read_loop_tags(args.audio)
        loop_source = "from file tags" if loop else ""

    results, duration = analyze(args.audio, loop, args.min_bpm, args.max_bpm, args.beats_per_bar,
                                args.near)
    if args.json:
        print(json.dumps(results, indent=2))
        return
    if not results:
        print("No tempo found in that range. Try --min-bpm / --max-bpm.")
        sys.exit(1)

    print(f"\n{os.path.basename(args.audio)}  ({duration:.1f} s)")
    if loop:
        print(f"Loop: starts {loop[0]:.3f} s, {loop[1]:.3f} s long ({loop_source})")
    else:
        print("No loop points: BPM comes from the beat grid fit only (less exact).")
    print()
    print(f"  {'#':>2}  {'BPM':>9}  {'fit':>5}  {'first beat':>10}  notes")
    for i, r in enumerate(results, 1):
        notes = ", ".join(n for n in (r["relation"], r["loop_note"].strip(", ")) if n)
        print(f"  {i:>2}  {format_bpm(r['bpm']):>9}  {r['score']:5.2f}  {r['first_beat']:>8.3f} s  {notes}")

    best = results[0]
    label = f"closest to {format_bpm(args.near)}" if args.near else "best guess"
    print(f"\nPick ({label}): --bpm {format_bpm(best['bpm'])}  "
          f"(first beat at {best['first_beat']:.3f} s, from the {best['beat_source']})")
    if best["score"] < 1.3:
        print("The beat is weak or uneven in this song, so check the pick by ear.")
    if best["first_beat"] > 0.040:
        print("Note: the first beat isn't at 0. Pass it to the generator, or the notes would sit "
              f"{best['first_beat']:.3f} s early: --offset {best['first_beat']:.3f}")
    if args.near:
        tapped = min(results, key=lambda r: abs(math.log2(r["bpm"] / args.near)))
        if tapped is not best:
            print(f"Your tempo ({format_bpm(args.near)}) fits poorly here ({tapped['score']:.2f}, "
                  f"against {best['score']:.2f}), so this is the closest tempo that fits well.")
    else:
        print("Nod along to the song: if your nod is twice as fast or slow, use that line, "
              "or rerun with --near <your rough tempo>.")
    print()


if __name__ == "__main__":
    main()
