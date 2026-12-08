# (C) Research - Area Transitions

> Research report from December 7, 2026: how NES games, retro-style games, roguelites and rhythm games move the player into the next part of the game, and what fits RhythmRogue. Used for [[01 In Progress/(C) Area Transitions]]. The numbers in brackets point to the sources at the bottom.

## Summary

Option B (the lone traveller) was the right base, shortened to a short beat-locked sequence of 4 to 8 bars: zoom out, stepped palette fade with the player kept lit, title card, step up into the new map. Make it skippable at bar boundaries and use the dark part as a summary screen showing what changed. That is the pattern the best games in all four groups use. NES games blanked the screen and showed a card. Roguelites put a reward or choice inside the gap. Rhythm games never let the beat drop.

- **Build B, cut it to 4 to 8 bars, and lock every step to the beat.** NES fades were 4-step brightness drops because the hardware had no brightness register. That suits the 8-colour rule exactly: one step per beat, done with a palette lookup shader and no alpha.
- **Make the transition do work.** Show the heal, the new pool and the reward, and offer a choice if possible. Slay the Spire's boss relic, FTL's sector choice, Balatro's blind screen and Isaac's Dream Catcher all turn the gap into a decision or a preview, so it never reads as dead time.
- **Keep the music running and make it skippable at a bar line.** NecroDancer moves you between floors in well under a second and buffers your inputs. Sayonara Wild Hearts' Album Arcade chains songs back to back. Hi-Fi Rush animates cutscenes to a click track. Schedule the next song with Unity's `AudioSource.PlayScheduled` on the DSP clock so nothing starts cold.

## 1. NES games

**How they moved between parts**

- **Super Mario Bros.:** a black card shows the world-level number and lives, then the level cuts in. A level ends with the flagpole and Mario walking into a small castle. Castles end with the "princess is in another castle" message. The card is short, clear and repeated every level.
- **Super Mario Bros. 3:** the game is framed as a stage show. The title opens with a curtain, and levels end past a jagged black line; one level-design analysis compares crossing it to stepping behind a curtain [1][2]. Between levels you walk on a world map where each hub has its own visual theme and layout, so the map doubles as the transition [3].
- **Mega Man:** a stage select screen, a boss intro card with the boss posing and its name, then a "weapon get" screen after the boss. Pressing shoot or jump skips the weapon get cutscene in the series. In the first game ammo is not restored between stages, so what carries over between stages matters [4].
- **Castlevania, Zelda, Metroid, Ninja Gaiden, Kirby's Adventure, DuckTales, Contra:** map screens showing progress between blocks (Castlevania), flip-screen scrolling and dungeon entrances (Zelda), door and elevator scrolls with a music change (Metroid), cutscenes between acts (Ninja Gaiden), hub doors (Kirby's Adventure) and stage select (DuckTales). General knowledge, not checked against primary sources; check exact timings in a longplay before copying them.

**The technical side**

- **NES palettes are hue plus brightness.** Each colour is a 6-bit value: 4 bits of hue and 2 bits of brightness, laid out as `VV HHHH` [5].
- **The standard fade subtracts `$10` per step.** That drops each colour one brightness row, and anything that would go below black becomes `$0F`. NESdev forum posters describe it as masking the palette values step by step with `3F`, `2F`, `1F` and `0F` [6][7]. So a fade has about 4 steps, which is why NES fades look stepped [8].
- **There is no global brightness control.** Unlike the SNES, the NES has no screen brightness register, so the only way to fade is to rewrite palette entries. Developers kept the original palette in RAM and computed faded copies each step [9].
- **Emphasis bits.** The colour emphasis bits in PPUMASK (`$2001`) tint and darken the screen; with all three set the palette dims to about 75% [5][10]. Some developers alternated these with brightness steps for in-between shades [8]. They behave differently on RGB PPUs, so it was a fragile trick [11].
- **Blanking.** The CPU can't safely write video memory while the PPU draws, so large transfers such as loading a level happen with rendering turned off, and the screen shows only the backdrop colour [12]. That is the technical reason for black cards between levels: the game was drawing the next level's tiles behind a blank screen.
- **Why it matters here.** The NES look of transitions (black card, 4-step fade, hard cuts) came from hardware limits, not style. The authentic version is also the cheap one and fits a strict palette rule.

## 2. NES-inspired and retro-style games

- **Shovel Knight:** Yacht Club kept the spirit of NES limits and dropped the parts that hurt play. They replaced alpha transparency with flashing sprites, kept the black background behind big bosses for an epic feel, ended up with only a few colours beyond the NES's 54, gave sprites 4 to 5 colours plus transparency, and did palette effects by passing an indexed sprite texture and a palette texture to a pixel shader [13]. Its world map is an SMB3-style overworld between stages.
- **Hollow Knight (and Silksong):** entering an area shows a large title card with the area name; smaller sub-areas get a small name in the bottom right when first entered [14], and most bosses get a name card [15]. The lesson: a big card for major areas, a small one for minor areas, and only on first entry.
- **Dead Cells:** between biomes you go through a Passage, a safe room to turn in blueprints, spend cells, enter Timed and Perfect Doors, reroll and upgrade gear, change mutations and refill health and potions. The transition is a playable room, and timed doors reward speed through the previous biome [16].
- **Enter the Gungeon:** floors are linked by an elevator ride. After the elevator leaves on floor 2 you can drop down the shaft to find Sherpa, who later builds floor shortcuts for a price, so the transition hides content and a way to skip early floors [17].
- **Celeste, Undertale, Blasphemous, Downwell, Hotline Miami, Katana Zero, The Messenger, Cuphead:** no sourced detail found. The Messenger's 8-bit to 16-bit shift is widely known but how it is done wasn't verified.
- **Common pattern:** keep the hard-edged retro tools (cuts, black screens, flashing instead of alpha, stepped palettes) and add modern pacing: short timings, playable transition rooms, title cards only on first entry.

## 3. Roguelikes and roguelites

| Game | What the transition shows | Choice? | Length and skip |
|---|---|---|---|
| Slay the Spire | Boss reward: 95 to 105 gold, 3 rare cards, sometimes a potion; the next floor has a boss chest with 3 boss relics; full heal after a boss (75% of missing HP from Ascension 5) | Yes, pick 1 of 3 relics | Player-paced menus [18][19] |
| Slay the Spire 2 | After the boss you start the next act at an Ancient who heals 100% of missing HP (80% on Ascension 2) | Ancient interaction | Player-paced [20] |
| Hades | Doors preview the next chamber's reward; the room before Styx is the last chance to swap keepsakes and sell boons | Yes, door choice | Short |
| Hades II | A fountain chamber after each region boss heals you and can hold a Well of Charon | Minor | Short |
| The Binding of Isaac | A nightmare cutscene between floors, skippable | Alt floors via alt paths | Skippable; Dream Catcher previews the next treasure item and boss and stops the cutscene from being skipped [21] |
| Spelunky | Tunnel screen between areas, where Tunnel Man asks for money or items to build shortcuts | Pay for shortcuts | Brief |
| FTL | Sector map at the exit beacon; sectors coloured by type | Yes, branching sectors | Instant |
| Balatro | Blind select screen with each blind's score target, reward and skip tag | Yes, play or skip the Small and Big Blind | Instant |
| Dead Cells | Passage room with heal, shop, Collector and timed doors | Yes, biome exits | Player-paced |

**Patterns**

- **The gap holds a decision.** A relic pick, a route pick or a skip-for-tag choice sits exactly where the downtime would be, so players don't feel it as dead time.
- **Show the next thing.** Hades' door icons, Balatro's blind preview, FTL's coloured sectors and Isaac's Dream Catcher all preview what is coming.
- **Heal at the act break.** Slay the Spire and Hades II both heal after the boss and tune it down at higher difficulty [19][20].
- **Skip, but don't hide information behind the skip.** Isaac players are so used to skipping the nightmare that they skip the Dream Catcher preview too [22]. Put key information on a screen that waits for the player, or in the HUD.
- **Shortcuts for repeat runs.** Spelunky and Gungeon let veterans skip whole areas [23][24].
- Inscryption, Risk of Rain, Monster Train, Darkest Dungeon, Shogun Showdown, Into the Breach and Loop Hero weren't researched in depth.

## 4. Rhythm games and rhythm roguelikes

- **Crypt of the NecroDancer:**
  - Each level and boss has its own track and BPM, and the BPM rises as you descend. A normal floor's time limit is its song; when the song ends you drop to the next floor and lose your groove chain [25].
  - Floor transitions are near-instant: about 27 frames (about 0.45 s) on one wiki, 400 ms stair descent plus 200 ms level transition delay on the other [26][27]. The end-of-song trapdoor always appears exactly on the beat [27].
  - Input buffering carries a button pressed during a level transition over to the next level. A "song change grace period" (100 ms by default) offsets the beat sync after mid-level music changes, and an unpause count-in plays a countdown in the song's rhythm [26].
  - Boss floors show a portrait splash and announcer, and an option muffles the music while entering a boss arena, a filter rather than a stop [26].
  - What to copy: near-zero gaps, filtering instead of stopping, buffered input.
- **Hi-Fi Rush:** cutscene actions are synced to the beat [28]. Director John Johanas told IGN they put everything to a click track at the script's BPM, and estimated it took about three times as long as a normal cutscene [29][30]. For a solo dev: sync a few key frames, not full animation.
- **Sayonara Wild Hearts:** after you finish the game, Album Arcade mode runs the 23 tracks back to back with only brisk cutscene breaks, almost seamless. Edge's Making Of notes the mode was added very late, and composer Daniel Olsén said they discussed almost every section and transition in every level [31].
- **Metal: Hellsinger:** the music is split into layers that build with your multiplier, and the vocals come in at maximum fury [32]. Levels start sparse and build up [33]. Layering is a cheap way to make an area intro feel like a build-up instead of a cold start.
- **Cadence of Hyrule:** each track has a combat version and a calmer version once a screen is cleared (per reviews) [34][35]. Calm and intense versions of one song fit a breather between areas.
- **Rhythm Heaven:** remix stages combine the previous minigames into one new song, so the transition between games happens inside the music [36][37].
- **BPM: Bullets Per Minute:** each level and boss has its own track, and the beat starts with the music [38][39]. A patch note shortened the floor entry blur, so even short transitions get trimmed after feedback [40].
- **Friday Night Funkin':** each song starts with the "3, 2, 1, GO" countdown on the beat, the standard way to hand a player into a chart without a cold start [41]. Story mode plays a week's songs in order, with cutscenes in some weeks [42].
- **Thumper, Rift of the NecroDancer, Patapon, Beat Saber, Pistol Whip, Spin Rhythm XD, Taiko, osu!:** no sourced detail on their between-song music handling.

**Patterns**

- The beat never stops: use a filter, a layer drop or a stinger, never silence.
- Switch on bar lines, not at arbitrary times.
- Count in before control returns (FNF's countdown, NecroDancer's buffered input).
- Build the next track in layers (Hellsinger).
- Sync only the key visual hits to the beat; full beat-synced animation is expensive (Hi-Fi Rush).

## Recommendations for RhythmRogue

**Fits best**

1. **Option B on a fixed bar grid,** for example: bar 1 zooms out over the cleared spiral with the seed on screen; bar 2 steps the palette down one shade per beat while the player keeps his palette; bar 3 holds the summary or title card on near-black; bar 4 steps the new area's palette up into its map, with a count-in on the last beats. 4 bars, or 8 at slow tempos.
2. **Put the summary in the dark bar:** HP healed, the new item pool, the boss reward and the next area's name, on a screen that waits for input while the music loops, so a skip never hides it.
3. **Add one choice if scope allows,** like a boss reward pick.
4. **Music:** keep the old area loop running with a filter or layer drop when the boss dies, play a stinger on the next downbeat, start the new track scheduled on a bar line, and start the new map with a sparse layer that builds.
5. **Skips:** the full sequence the first time; after that a press jumps to the next bar line, plus an option to auto-skip seen transitions.
6. **Title card tiers:** a full card the first time a save enters an area, a small corner name after that.

**Avoid**

- A walking strip as the main transition: the most to build, repeated every run, dead time unless it holds content like Dead Cells' Passage.
- Smooth crossfades or alpha dissolves: they break the 8-colour rule.
- Silence or a music stop between areas.
- Full beat-synced cutscenes.
- Key information only inside a skippable animation.

**Implementation notes**

- **Palette remap shader:** author sprites in index colours, sample a small palette texture (8 columns by N rows, point filter, no compression, sRGB off, clamp) in a URP 2D sprite shader [43]. Each row is one fade step, ending at black, all hand-picked from allowed colours. Fading steps the row index on each beat, so no off-palette colour can appear. Give the player his own palette that ignores the fade.
- **Beat timing:** drive everything from `AudioSettings.dspTime`, which Unity describes as much more precise than `Time.time` [44]. Start the next track with `AudioSource.PlayScheduled`, which Unity calls the preferred way to stitch clips in music players because it doesn't depend on the frame rate [45]. Schedule it about 100 to 200 ms ahead on the next bar: `nextBar += 60.0 / bpm * beatsPerBar` [46][47].

## Caveats

- Many game-specific details come from community wikis and guides. The developer-sourced items are the Yacht Club post, the Johanas interview, Simogo's composer note and the Unity docs.
- The NecroDancer transition timings differ between the two wikis, probably because of version changes [26][27].
- Several listed games (Inscryption, Celeste, The Messenger, Thumper's between-level music and others) weren't verified.

## Sources

1. [Super Mario Bros. 3 level design lessons (GameDev.net)](https://gamedev.net/tutorials/game-design/game-design-and-theory/super-mario-bros-3-level-design-lessons-part-1-r4682)
2. [Super Mario Bros. 3: The Show Theory (Fan Theory Wiki)](https://fantheory.fandom.com/wiki/Super_Mario_Bros._3-_The_Show_Theory)
3. [Super Mario Bros. 3 Design (Scribd)](https://www.scribd.com/document/271542566/Super-Mario-Bros-3-Design)
4. [Mega Man (1987 video game) (Wikipedia)](https://en.wikipedia.org/wiki/Mega_Man_(1987_video_game))
5. [PPU palettes (NESdev Wiki)](https://www.nesdev.org/wiki/PPU_palettes)
6. [NESdev forums, palette fading](https://forums.nesdev.org/viewtopic.php?t=8927)
7. [NESdev forum archive, palette fading](https://archive.nes.science/nesdev-forums/f2/t12321.xhtml)
8. [NESdev forums, fade steps and emphasis](https://forums.nesdev.org/viewtopic.php?t=5165)
9. [NESdev forums, no brightness register](https://forums.nesdev.org/viewtopic.php?t=7039)
10. [NES Tech FAQ (NESdev)](https://www.nesdev.org/NESTechFAQ.htm)
11. [Colour emphasis (NESdev Wiki)](https://www.nesdev.org/wiki/Colour_emphasis)
12. [PPU registers (NESdev Wiki)](https://www.nesdev.org/wiki/PPU_registers)
13. [Breaking the NES (Yacht Club Games)](https://www.yachtclubgames.com/blog/breaking-the-nes/)
14. [Weavenest Atla (Hollow Knight Wiki)](https://hollowknight.wiki/w/Weavenest_Atla)
15. [Hollow Knight bosses (TV Tropes)](https://tvtropes.org/pmwiki/pmwiki.php/Characters/HollowKnightBosses)
16. [Biomes (Dead Cells Wiki)](https://deadcells.fandom.com/wiki/Biomes)
17. [Enter the Gungeon elevator shaft (Steam Community)](https://steamcommunity.com/app/311690/discussions/0/135507548128362245/)
18. [Map locations (Slay the Spire Wiki)](https://slaythespire.wiki.gg/wiki/Map_Locations)
19. [Bosses (Slay the Spire Wiki)](https://slaythespire.wiki.gg/wiki/Bosses)
20. [Slay the Spire 2 bosses (Slay the Spire Wiki)](https://slaythespire.wiki.gg/wiki/Slay_the_Spire_2:Bosses)
21. [Dream Catcher (Isaac Guru)](https://isaacguru.com/wiki/isaac/c566)
22. [Steam Community comment on the Dream Catcher](https://steamcommunity.com/sharedfiles/filedetails/comments/2518709898)
23. [Tunnel Man, Classic (Spelunky Wiki)](https://spelunky.fandom.com/wiki/Tunnel_Man_(Classic))
24. [Going Down achievement (TrueAchievements)](https://www.trueachievements.com/a232337/going-down-achievement)
25. [Guide: Gameplay Basics (NecroDancer Wiki)](https://necrodancer.miraheze.org/wiki/Guide:Gameplay_Basics)
26. [Menu (NecroDancer Wiki)](https://necrodancer.miraheze.org/wiki/Menu)
27. [Sub-beat mechanics (Crypt of the NecroDancer Wiki)](https://crypt-of-the-necrodancer.fandom.com/wiki/Sub-beat_Mechanics)
28. [Hi-Fi Rush technical achievement (Gameranx)](https://gameranx.com/updates/id/436553/article/hi-fi-rush-is-a-huge-technical-achievement-heres-how-tango-gameworks-pulled-it-off/)
29. [Hi-Fi Rush interview (Fextralife)](https://fextralife.com/hi-fi-rush-interview-sheds-light-on-the-surprise-action-adventure-hit/)
30. [Hi-Fi Rush (The Joy Formidable)](https://www.thejoyformidable.com/a/hwb/hi-fi-rush)
31. [Daniel about Sayonara Wild Hearts (Simogo)](https://simogo.com/work/sayonara-wild-hearts/daniel-about-sayonara-wild-hearts/)
32. [Fuel the music in Metal: Hellsinger (Xbox Wire)](https://news.xbox.com/en-us/2022/09/07/fuel-the-music-in-metal-hellsinger/)
33. [Metal: Hellsinger review (VGC)](https://www.videogameschronicle.com/review/metal-hellsinger/)
34. [Cadence of Hyrule review (TheSixthAxis)](https://www.thesixthaxis.com/2019/06/17/cadence-of-hyrule-review/)
35. [Cadence of Hyrule review (God is a Geek)](https://godisageek.com/reviews/cadence-hyrule-review/)
36. [Rhythm Heaven's remix stages are genius (Kotaku)](https://kotaku.com/rhythm-heaven-s-remix-stages-are-genius-1712462339)
37. [Rhythm Heaven modding (Kelin Levine)](https://www.kelinlevine.net/rh-modding)
38. [BPM: Bullets Per Minute review (NME)](https://www.nme.com/reviews/bpm-bullets-per-minute-review-an-inventive-rhythm-fps-hybrid-thats-also-a-hellish-roguelike-2750616)
39. [BPM guide (Steam Community)](https://steamcommunity.com/sharedfiles/filedetails/?id=2869096892)
40. [BPM Overdrive patch notes (Steam)](https://store.steampowered.com/news/app/1286350/view/3042714141643336391)
41. [Friday Night Funkin' 3, 2, 1, GO (Online Soundboard)](https://onlinesoundboard.com/en/instant/friday-night-funkin-3-2-1-go)
42. [Friday Night Funkin' (Wikipedia)](https://en.wikipedia.org/wiki/Friday_Night_Funkin%27)
43. [Swapping Colours (Cyanilux)](https://www.cyanilux.com/tutorials/color-swap/)
44. [AudioSettings.dspTime (Unity docs)](https://docs.unity3d.com/ScriptReference/AudioSettings-dspTime.html)
45. [AudioSource.PlayScheduled (Unity docs)](https://docs.unity3d.com/ScriptReference/AudioSource.PlayScheduled.html)
46. [AudioSource.PlayScheduled, Unity 6.6 (Unity docs)](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/audiosource/playscheduled)
47. [AudioSource.PlayScheduled, Unity 2017.2 (Unity docs)](https://docs.unity3d.com/2017.2/Documentation/ScriptReference/AudioSource.PlayScheduled.html)
