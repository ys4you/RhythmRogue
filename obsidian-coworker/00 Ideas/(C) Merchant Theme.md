# (C) Merchant Theme

> The travelling merchant's song: one melody in every area, with the instruments changed per area like his disguise. Worked out with Yesse on December 15, 2026. In the game since December 15 for the village and Sanctum shops (not played yet). Candyland and dream versions are made and parked: those areas are only ideas, not confirmed (Yesse, December 20).

## The idea

- One song for the merchant across the whole game, not a new one per area. Players learn it and know it's him, even in disguise.
- The melody stays and the instruments change per area. That's his musical disguise, the same way his mask and pack stay fixed under an area outfit ([[00 Ideas/(C) Brainstorm 2026-12-14 - Mayor, Story and Relics#Merchant design (2026-12-15)]]).
- It sets up the glitch: an off note or a skip in a tune players have heard many times stands out. The CC0 MIDI makes a broken version easy to make later.

## The song

"Ancient Library" by HydroGene, track 22 of *High Quality 16-bit RPG Music* (CC0, credit optional).

- 87 BPM, a 3/4 waltz in G minor with a raised F#, 34 bars (70.34 s).
- Accordion lead, a staccato bassoon, a bass line that walks down G, F#, F, E, Eb, D, vibraphone arpeggios from bar 8, clarinet from bar 24, almost no drums.
- Sly and a bit foreign, not scary, and not tied to one place, so it works in every area.

The other candidate was xDeviruchi's "Shop" (track 8 of *16-bit Fantasy & Adventure*). Ancient Library won because it's CC0 and comes with a MIDI, which makes the per-area versions and a glitch version possible, with no license conditions. Claude never listened to or analyzed "Shop" (xDeviruchi's license forbids feeding his music to AI).

Also considered from HydroGene's pack: The Old Magician (sly, but more wizard than merchant, and a short 47 s loop), East Town (koto and pentatonic flute, sounds like one specific place), Malicious Scheme (choir and timpani, too villainous for a shop).

## The versions

| Area | Status | Lead | Under it | Room |
|---|---|---|---|---|
| Village | In the game | Accordion | HydroGene's original audio | HydroGene's mix |
| Sanctum | In the game | Church organ | Choir, tubular bells, pizzicato strings, contrabass, no drums | Big stone echo (3.2 s) |
| Candyland | Parked, area not confirmed | Music box | Ocarina, glockenspiel and marimba (both an octave up), acoustic bass, light drums | Small and bright (0.7 s) |
| Dream | Parked, area not confirmed | Electric piano | Harp, soft voices, celesta an octave up, fretless bass, no drums | Long and floaty (4.5 s) |

### Village: the original, made loopable

File: `~/Downloads/28 High Quality 16-bit RPG Music/ogg/22. Ancient Library (loop).ogg` (the original next to it is untouched).

The original OGG is 150 samples (3 ms) longer than its 102 beats, so it looped a hair late. The loop file is cut to exactly 3,102,206 samples at 44.1 kHz (102 beats at 87 BPM), and the few samples that rang past the loop point are added back onto the start. -16.1 LUFS, close to the village map music (-16.8).

### Sanctum, candyland and dream: made from the MIDI

![[(C) merchant-theme-sanctum.ogg]]
![[(C) merchant-theme-candyland.ogg]]
![[(C) merchant-theme-dream.ogg]]

- Made from the CC0 MIDI (`~/Downloads/Midi files/22. Ancient Library MIDI.mid`): same notes, only instruments, volume and octave changed.
- Rendered with FluidSynth and the FluidR3 General MIDI soundfont, so they sound less "16-bit" than HydroGene's own audio. A SNES-style soundfont would get closer; the scripts below re-render with any `.sf2`.
- Exact loops: 70.38 s each (3,378,240 samples at 48 kHz) at 86.96 BPM instead of 87, so the loop is a whole number of FluidSynth audio blocks. The reverb tail of the end is already on the start. `MusicManager` already loops its sources.
- All at -18 LUFS, the same as the Sanctum map music. The lead is the loudest part in each version.
- Claude checked the numbers (loop length, seam, loudness, clipping), not the sound. Yesse listens.

## In the game

- Each `ShopTheme` has a **Music** track and a **BPM**. `ShopScreen` plays the shop's track, or keeps the map music when it's None. `MusicManager` crossfades between them and loops.
- Village: `shop_village.ogg` (the loop file), 87 BPM. Sanctum: `shop_sanctum.ogg`, 86.9565 BPM. Both in `Resources/Audio/Music/`, imported with the same settings as the map music.
- The selected relic bobs and the animated layers flash to the shop's BPM, counted from when the shop opens, which is when its music starts, so the bob lands on the beat. Shops without music still use the map's BPM.
- Leaving the shop crossfades back to the map music, which starts again from the top.
- To give a new area's shop the theme: add its file to `Resources/Audio/Music/`, a `MusicTrack` entry and path, then set Music and BPM on its ShopTheme.

Before it went in, the shop played the area's map music and bobbed to the map's BPM.

## Remaking the versions

Run on a Linux machine with `fluidsynth`, `ffmpeg` and the FluidR3 soundfont (`apt install fluidsynth fluid-soundfont-gm`), plus Python with `mido`, `numpy` and `scipy`. Put the MIDI next to the scripts as `ancient_library.mid`, run `build.py`, then `render.py`. Change instruments in `AREAS`, rooms in `ROOMS`, the soundfont in `SF`.

How the seamless loop works:
- The MIDI is written three times in a row. The second pass carries the first pass's tails, so cutting it out gives a loop with the end's tail already on its start. The third pass is only used to check the cut.
- Tempo 690000 us per beat makes 102 beats exactly 70.38 s, a whole number of FluidSynth's 64-sample blocks at 48 kHz, so every pass starts at the same block offset.
- FluidSynth's own reverb and chorus are modulated and never repeat exactly, so they're off; the reverb is a fixed impulse response added afterwards.

`build.py`:

```python
"""Builds per-area versions of the merchant theme (HydroGene, Ancient Library, CC0).

Same notes in every version; only instruments, volume and octave change.
Each MIDI is written three times in a row so the render can be cut into a
seamless loop: the second pass carries the first pass's tails, and the third
pass is used to check that the cut loop repeats exactly.
"""
import mido

SRC = "ancient_library.mid"
PASSES = 3
LOOP_BEATS = 102  # 34 bars of 3/4
# 86.96 BPM instead of 87.0: makes the loop exactly 70.38 s, so at 48 kHz every
# pass starts on the same audio block offset as the first (sample-exact loop).
TEMPO = 690000

# Channels in the source: 0 Bass, 1 Bassoon, 2 Accordion (lead), 3 Vibraphone, 4 Clarinet, 9 Drums.
# Per channel: (GM program, volume CC7, transpose). None = muted.
AREAS = {
    "village": {
        0: (32, 100, 0),   # Acoustic Bass
        1: (70, 95, 0),    # Bassoon
        2: (21, 127, 0),   # Accordion
        3: (11, 85, 0),    # Vibraphone
        4: (71, 72, 0),    # Clarinet
        9: (0, 63, 0),     # Drums
    },
    "sanctum": {
        0: (43, 95, 0),    # Contrabass
        1: (45, 75, 0),    # Pizzicato Strings
        2: (19, 82, 0),    # Church Organ
        3: (14, 45, 0),    # Tubular Bells
        4: (52, 85, 0),    # Choir Aahs
        9: None,
    },
    "candyland": {
        0: (32, 95, 0),    # Acoustic Bass
        1: (12, 85, 12),   # Marimba, octave up
        2: (10, 127, 0),   # Music Box
        3: (9, 70, 12),    # Glockenspiel, octave up
        4: (79, 80, 0),    # Ocarina
        9: (0, 55, 0),     # Drums
    },
    "dream": {
        0: (35, 90, 0),    # Fretless Bass
        1: (8, 70, 12),    # Celesta, octave up
        2: (4, 90, 0),     # Electric Piano 1
        3: (46, 80, 0),    # Harp
        4: (53, 80, 0),    # Voice Oohs
        9: None,
    },
}


def build(area, cfg):
    src = mido.MidiFile(SRC)
    loop = LOOP_BEATS * src.ticks_per_beat
    out = mido.MidiFile(type=1, ticks_per_beat=src.ticks_per_beat)
    for track in src.tracks:
        events = []  # (abs_tick, msg)
        t = 0
        chan = None
        for msg in track:
            t += msg.time
            if msg.type == "end_of_track":
                continue
            if not msg.is_meta:
                chan = msg.channel
            if msg.type == "set_tempo":
                msg = msg.copy(tempo=TEMPO)
            events.append((t, msg))
        if chan is not None and cfg.get(chan) is None:
            continue  # muted channel
        if chan is not None:
            prog, vol, tr = cfg[chan]
            fixed = []
            for at, msg in events:
                if msg.type == "program_change":
                    msg = msg.copy(program=prog)
                elif msg.type == "control_change" and msg.control == 7:
                    msg = msg.copy(value=vol)
                elif msg.type in ("note_on", "note_off") and chan != 9:
                    msg = msg.copy(note=max(0, min(127, msg.note + tr)))
                fixed.append((at, msg))
            head = [] if chan == 9 else [(0, mido.Message("program_change", channel=chan, program=prog))]
            events = head + fixed
        # Repeat the notes; meta events (tempo, time signature, names) only once.
        notes = [(at, m) for at, m in events if not m.is_meta and m.type in ("note_on", "note_off")]
        for p in range(1, PASSES):
            events += [(at + loop * p, m) for at, m in notes]
        events.sort(key=lambda e: e[0])
        new = mido.MidiTrack()
        last = 0
        for at, msg in events:
            new.append(msg.copy(time=at - last))
            last = at
        new.append(mido.MetaMessage("end_of_track", time=loop * PASSES + 8 * src.ticks_per_beat - last))
        out.tracks.append(new)
    out.save(f"{area}_x{PASSES}.mid")


if __name__ == "__main__":
    for name, cfg in AREAS.items():
        build(name, cfg)
        print("built", name)
```

`render.py` (writes `merchant_theme_<area>.wav`; convert to OGG with `ffmpeg -i in.wav -c:a libvorbis -q:a 6 out.ogg`):

```python
"""Renders each area's MIDI dry, adds a convolution reverb, and cuts one seamless loop.

FluidSynth's own reverb and chorus are modulated, so they never repeat exactly;
a fixed impulse response does, which keeps the loop seam clean.
"""
import subprocess, wave
import numpy as np
from scipy.signal import fftconvolve, butter, sosfilt

SF = "/usr/share/sounds/sf2/FluidR3_GM.sf2"
SR = 48000
L = 70380 * 48  # loop length in samples (102 beats at 690000 us)
TARGET_LUFS = -18.0

# Per area: (reverb time RT60 in s, predelay in ms, tail lowpass in Hz, wet amount)
ROOMS = {
    "village":   (0.9, 10, 6000, 0.18),
    "candyland": (0.7, 8, 7000, 0.15),
    "sanctum":   (3.2, 25, 4500, 0.45),
    "dream":     (4.5, 40, 5000, 0.55),
}


def impulse(rt60, predelay_ms, lp_hz, seed):
    rng = np.random.default_rng(seed)
    n = int(rt60 * 1.2 * SR)
    t = np.arange(n) / SR
    ir = rng.standard_normal(n) * np.exp(-6.91 * t / rt60)
    ir = sosfilt(butter(2, lp_hz, fs=SR, output="sos"), ir)
    ir = np.concatenate([np.zeros(int(predelay_ms * SR / 1000)), ir])
    return ir / np.sqrt(np.sum(ir ** 2))


def read(path):
    with wave.open(path) as w:
        assert w.getframerate() == SR
        return np.frombuffer(w.readframes(w.getnframes()), dtype=np.int16).reshape(-1, 2).astype(np.float64) / 32768


def write(path, x):
    with wave.open(path, "wb") as w:
        w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((np.clip(x, -1, 1) * 32767).round().astype(np.int16).tobytes())


def lufs(path):
    err = subprocess.run(["ffmpeg", "-i", path, "-af", "ebur128=peak=true", "-f", "null", "-"],
                         capture_output=True, text=True).stderr
    lines = [l for l in err.splitlines() if "I:" in l or "Peak:" in l]
    return float(lines[-2].split()[1]), float(lines[-1].split()[1])


for area, (rt, pre, lp, wet) in ROOMS.items():
    subprocess.run(["fluidsynth", "-ni", "-q", "-g", "0.5", "-r", str(SR),
                    "-o", "synth.chorus.active=0", "-o", "synth.reverb.active=0",
                    "-F", f"{area}_dry.wav", SF, f"{area}_x3.mid"], check=True)
    dry = read(f"{area}_dry.wav")
    out = np.zeros_like(dry)
    for c, seed in ((0, 1), (1, 2)):  # different noise per side for a wide tail
        w = fftconvolve(dry[:, c], impulse(rt, pre, lp, seed))[: len(dry)]
        out[:, c] = dry[:, c] + wet * w
    loop, check = out[L:2 * L], out[2 * L:3 * L]
    # FluidSynth starts each pass's first notes one audio block (64 samples) early, so every
    # pass is shifted the same way and [L, 2L) is still exactly one period. Check both parts:
    # the body against pass 3, and the last block against the same block before pass 2.
    seam_err = max(float(np.abs(loop[:-64] - check[:-64]).max()),
                   float(np.abs(out[2 * L - 64:2 * L] - out[L - 64:L]).max()))
    write(f"{area}_tmp.wav", loop)
    i, _ = lufs(f"{area}_tmp.wav")
    loop *= 10 ** ((TARGET_LUFS - i) / 20)
    write(f"merchant_theme_{area}.wav", loop)
    i2, peak = lufs(f"merchant_theme_{area}.wav")
    print(area, "seam error", round(seam_err, 6), "LUFS", i2, "peak dBFS", peak)
```

## Related

- [[00 Ideas/(C) Brainstorm 2026-12-14 - Mayor, Story and Relics]] (merchant design, glitch foreshadowing)
- [[04 System/(C) Music]]
- [[04 System/(C) Decision Log]]
