# (C) Music

> Every piece of music in the game, where it plays, who made it and what its license asks. Written December 10, 2026. The same tracks are in `CREDITS.md` at the repo root; keep both in step when music changes.

## In the game

### Menu and maps

| Where it plays | Track | Artist | Source | License | Credit required? |
|---|---|---|---|---|---|
| Main menu, run summary | "Drone Darkness is Returning" (`menu_drone.mp3`) | Fronbondi Skegs | Pixabay, track 528515 | Pixabay Content License | No |
| Village map, plus the village's rest, event and reward screens | "Peaceful Village" (`map_village.ogg`) | HydroGene | itch.io, *High Quality 16-bit RPG Music* | CC0 | No |
| Sanctum map, plus the Sanctum's rest, event and reward screens | "Holy Sanctuary" (`map_sanctum.ogg`) | HydroGene | itch.io, *High Quality 16-bit RPG Music* | CC0 | No |
| Village shop (the merchant's theme) | "Ancient Library" (`shop_village.ogg`, from `22. Ancient Library (loop).ogg`) | HydroGene | itch.io, *High Quality 16-bit RPG Music* | CC0 | No |
| Sanctum shop (the merchant's theme) | "Ancient Library", Sanctum version (`shop_sanctum.ogg`): organ, choir and bells, made by Claude from HydroGene's CC0 MIDI | HydroGene | itch.io, *High Quality 16-bit RPG Music* (the MIDI files) | CC0 | No |
| Fallback only, for an area without map music | "Dark Shamanic Horror" (`map_shamanic.mp3`) | Universfield | Pixabay, track 516353 | Pixabay Content License | No |

Menu, map and shop tracks live in `Resources/Audio/Music/` and are picked through `MusicTrack`; each area's map music is set on its `MapTheme`, and its shop music on its `ShopTheme` (empty = the map music keeps playing). The merchant's theme is one melody with different instruments per area: [[00 Ideas/(C) Merchant Theme]].

### Battle songs: the village

| Enemy | Track | Artist | Source | BPM | License | Credit required? |
|---|---|---|---|---|---|---|
| Wren the Busker | "Tales of Firelight Town" | Marllon Silva (xDeviruchi) | itch.io, *16-bit Fantasy & Adventure* | 134.665 | xDeviruchi license | Yes |
| Bea the Baker | "Port Town" | Marllon Silva (xDeviruchi) | itch.io, *16-bit Fantasy & Adventure* | 112.5 | xDeviruchi license | Yes |
| The Blacksmith | "Battle 1" | Marllon Silva (xDeviruchi) | itch.io, *16-bit Fantasy & Adventure* | 92 | xDeviruchi license | Yes |
| The Mayor (boss) | "Decisive Battle 1 - Don't Be Afraid" | Marllon Silva (xDeviruchi) | itch.io, *16-bit Fantasy & Adventure* | 72 (first beat at 0.706 s) | xDeviruchi license | Yes |

Village elites are still Sanctum stand-ins, so they play Sanctum songs.

### Battle songs: the Sanctum (synthwave stand-ins)

| Enemy | Track | Artist | Source | BPM | License | Credit required? |
|---|---|---|---|---|---|---|
| Acolyte | "Stellar Saga" | Unconfirmed | Unconfirmed | 99 | Unconfirmed | Unknown |
| Cultist | "Neuro-Synth" | Unconfirmed | Unconfirmed | 117 | Unconfirmed | Unknown |
| Zealot | "Crash Runner" | Unconfirmed | Unconfirmed | 144 | Unconfirmed | Unknown |
| High Priest (boss) | "Obsidian Overdrive" | Unconfirmed | Unconfirmed | 161 | Unconfirmed | Unknown |

The June notes (`Resources/Audio/Songs/BATTLE_MUSIC_NOTES.md`) guess they came from a royalty-free library, artist "psychronic", probably Pixabay, but nothing records it and the files carry no tags. A composer called Psychronic does give music away on itch.io under CC0-like terms, which would fit, but that's not confirmed for these tracks.

Battle songs live in `Resources/Audio/Songs/`. Each fight plays its song once, with no looping. The xDeviruchi songs are the pack's "Loopable + one shots" WAVs played once, with a 2-second fade at the end.

## The licenses in short

- **CC0 (HydroGene):** do anything, credit optional.
- **Pixabay Content License:** free for games, credit optional.
- **xDeviruchi license** (`DOCUMENTATION & LICENSE.pdf` in the pack, a copy in `~/Downloads` on the Linux laptop):
  - Allowed: commercial games on Steam, itch.io and consoles, trailers, streams and videos, looping, trimming, fades and syncing.
  - Credit is required wherever there are credits: "Music by Marllon Silva (xDeviruchi)", plus a link to his YouTube channel when possible. The itch.io summary calls credit optional; the full license is the one that applies.
  - Not allowed: redistributing or uploading the files outside the game (so not in a public repo), any soundtrack release, including a Steam OST, claiming authorship, and using or "feeding" the music to any AI, machine learning or algorithmic model. Claude doesn't analyze these files; Yesse runs the BPM finder and beat map generator on them himself.

## Credits text for the game

When the game gets a credits screen, it needs at least:

> Music by Marllon Silva (xDeviruchi) - [YouTube link]
> Music by HydroGene
> Music from Pixabay: Fronbondi Skegs, Universfield

HydroGene and the Pixabay artists are optional but appreciated. The Sanctum songs need a line once their source is known.

## Before release

- **Find the source of the four Sanctum songs** (Stellar Saga, Neuro-Synth, Crash Runner, Obsidian Overdrive) and record artist and license, or replace them.
- **Add xDeviruchi's YouTube link** to the credits; his itch.io profile only lists Patreon and Bluesky.
- **Keep the xDeviruchi files out of any public repo.** The repo is private today.
- **Remove the test files** `test2.mp3` and `test_song.ogg` from `Resources/Audio/Songs/`; nothing plays them and their source is unknown.
- `Resources/Audio/Songs/MusicBG/` is an empty folder.

## Kept in mind for later

From the same packs, not in the game yet:
- **Merchant theme, candyland and dream versions** (music box; electric piano and harp), made from the Ancient Library MIDI and parked until those areas exist: [[00 Ideas/(C) Merchant Theme]].
- **Spirit Forest** (HydroGene): calm and dreamy, for the dream area's map.
- **Decisive Battle 2 - The Calamity** and **Final Battle - For Love** (xDeviruchi): darker boss themes, for the Sanctum and the High Priest.
- **Military Base** (HydroGene): a herald fanfare, for the Town Crier.
- **Wood Forest Town** (HydroGene): wistful, for a shop theme. Replaced by the merchant theme on December 15.

The full listening notes are in the Music section of [[01 In Progress/(C) New Area - Village]].
