# (C) Glitch Final Boss

> Worked out in chat on December 17, 2026. No code changed. "Agreed" means Yesse picked it, "Proposal" means suggested but not confirmed. Built on [[06 Attachments/(C) Research - Unbeatable Video Analysis]]. Decisions are also in [[04 System/(C) Decision Log]]. This changes two December 14 calls in [[00 Ideas/(C) Brainstorm 2026-12-14 - Mayor, Story and Relics]]: keeping the glitch in-world, and rejecting a game-inside-a-machine setting.

## In short

The game runs on an old arcade machine. The machine never fully clears its memory between runs, and the leftovers of all your runs have piled up into the glitch: a core with one eye, orbited by chunks of tiles taken from the areas you played. As the final boss it fights like Unbeatable (Mario's Madness): first as itself, then wearing each area you visited this run, then all of them at once.

## Agreed

- **Style:** copies Unbeatable: an act per area and a recap finale.
- **Uses your run:** fights with the colours, music and enemies of every area visited in that run.
- **Identity first:** the player must recognise it as the real enemy ("I found the bug") before it wears the areas.
- **Framing:** the game is played on an old arcade machine (Yesse's original idea, brought back). Computer-related is fine. It may talk to the player.
- **Cause:** a memory leak made of your own runs. Every run ends in GAME OVER and a restart, but the machine never fully clears its memory. Bits of each run stay behind and pile up into a body.
- **Voice:** it has no words of its own. It talks in scraps of lines from your runs, cut and stitched together: half a decree from the Mayor, a line from Wren, a chant from the Sanctum.
- **Body:** digital, built from 8x8 tiles. The base tiles are blank memory in DMG4EVR; tiles from the areas you played lock in as the fight goes on.
- **Form:** core and orbit. A central core with one fixed eye (its identity, it never changes) and chunks of tiles orbiting it.
- **Palette:** DMG4EVR, the colours of the machine itself: `#333030 #423d4d #4d5966 #667f59 #88985b #b3b37e #d8ceae #f0f0e4`. It's not an area palette, so it reads as "behind the screen".

**Rejected:**

| Idea | Why |
|---|---|
| A moth living in the cabinet | Not a nice reveal |
| A copy of the traveller | It needs a form of its own |
| The cabinet's previous game, still on the board | Too close to Inscryption |
| Ghost in the machine (a sheet ghost with a scanline tail) | Too basic |
| Palettes ST-8 Greenery, Golden Blues, Bit Unit 8 | DMG4EVR fits the computer feel best |

## The fight (proposal)

1. **Reveal act, 45 to 60 seconds.** Your game drops out, the picture shows the machine's memory in DMG4EVR (its home stage, like Unbeatable's colour bars) and the core assembles. It gets its own mechanic, for example a stutter: the stutter sound plays, then the last bar repeats and you play it again. Fake notes stay reserved for the dream area.
2. **One act per visited area, in visit order.** That area's background, 8 colours and boss song, plus a broken version of that area boss's gimmick (garbled decrees for the village, a ritual meter for the Sanctum). The orbiting chunks form that boss's silhouette. The core's eye and the stutter keep breaking through.
   - **Same climax every act:** that area's enemies crowd the screen edges, the glitch's lanes vanish and yours move to the centre, the area's colours get pulled into the core ([[01 In Progress/(C) Area Transitions|Note hits]] in reverse), then a blackout and back to the home stage.
3. **Final act.** The visited backgrounds spliced into one screen: vertical slices, each keeping its own 8 colours, with DMG4EVR seams. The bosses' silhouettes return one by one, in the order you met them. Gimmicks switch each phrase and are never stacked.

**Personal even on a fixed route:** the crowd in each act is the enemies you actually beat in that area that run.

## Music and charts (proposal)

- Build the fight as a playlist: about 60 to 90 seconds of each visited area's boss song, cut at the end of a phrase and joined with CRT blackouts. Cut the existing charts at the same points.
- The reveal act and the final act need their own track: a glitched mashup made from the CC0 HydroGene MIDIs (the same reason "Ancient Library" won in [[00 Ideas/(C) Merchant Theme]]).
- Check whether the xDeviruchi license allows cut segments and effects such as a bit-crush before using those tracks.
- Acts change by time, not by HP. One HP bar for the whole fight, sized to run out in the final act. The planned draw rule still works at the end.

## Length and fairness (proposal)

- About 1 minute per area plus a 1.5-minute finale. Unbeatable is 10:36, but it's played once; this boss ends every winning run.
- One broken gimmick per act. No instant-kill rules: a death here costs the whole run.
- Leave room for relics to matter; this is where builds should pay off.
- The Binding of Isaac's Delirium also copies the bosses of your run, and some players say you can't read what it will do next. Keep every act readable.

## Foreshadowing (proposal)

The leak explains the foreshadowing agreed on December 14:
- **Wrong-colour pixels and enemies:** leftover colours from earlier runs.
- **Off notes and the stutter:** the leak's sound, later its voice.
- **Things that stay changed after a death, NPCs who almost remember you:** leftover memory.
- **Spots where DMG4EVR shows through.** It sits close to Candle8, so in the village use a dither of its darkest and lightest colours (#333030 and #f0f0e4) to make it pop.
- **The CRT bars** are the cabinet's screen.

## Tech notes

- The body is a small grid of tile sprites or a Tilemap, so changing a tile means swapping one sprite. The chunks orbit by moving sprites; each boss gets one set of target positions that forms its silhouette.
- The broken gimmicks can reuse the boss systems: `BossMeter` and the `BossRule` assets (Tempo, Tax, Forbidden Lane) with garbled presentation.
- Cheap glitch effects, all within 8 colours: rows sliding sideways on the beat, tiles flashing to garbage, palette cycling (reuse the palette-swap material planned for dimming), animation frames repeating on the stutter, and a roll setting on the CRT effect.
- Cut real 8x8 tiles from the area backgrounds and enemy sprites for the stolen tiles.
- Relic icons in DMG4EVR (picked December 18, for when the glitch gets an Area asset): `#333030 #423d4d #4d5966 #667f59 #88985b #b3b37e #d8ceae #f0f0e4` in the Sanctum order (darkest first), the shared automatic table.

## Keep it its own

Similar games: Inscryption (characters fighting over the game), Pony Island (an arcade game corrupted by Lucifer, from the same studio as Inscryption), Undertale (Flowey remembers resets, and his final form messes with save files) and The Binding of Isaac (Delirium).

Rules to stay clear of them:
- The glitch is a fault, not a schemer.
- It never touches real save files, the game window or a desktop.
- The arcade is framing only (the CRT, attract-mode style), not something the player hacks into.

## Open

- **Answered December 17:** the arcade is shown openly from the start. The intro walks into it, so the twist is the glitch, not the arcade. See [[01 In Progress/(C) Arcade Intro]].
- **Run length (Yesse, December 20):** a run takes 30 to 60 minutes, and one area can take a long time. How many areas fit follows from that once one area has been timed.
- **Branching (Yesse, December 20):** runs will branch between areas once there are enough of them. The goal is many areas, more than one run can show, so players want to go again. Until then the order stays fixed (village, then Sanctum). This makes the glitch fight different per run, and every area needs its own glitch act.
- Area acts: each area's boss song, or the songs of the fights you won there?
- The reveal act's own mechanic.
- **After the win (Yesse, December 20):** a prestige system. The relaxed, normal and hard modes get removed; instead you unlock prestiges, and each prestige makes the game harder. Still open: how the ending tells it (does the memory get cleared, or does something stay?).
- One chunk layout per boss for the silhouettes.

Not for the demo: this is the last area, after the later areas exist. Candyland and the dream area are only ideas, not confirmed (Yesse, December 20).

## Related

- [[06 Attachments/(C) Research - Unbeatable Video Analysis]]: the timeline of the song this copies.
- [[06 Attachments/(C) Research - FNF Levels to Study]]: more cutscene-style FNF songs, including Missingno and Corruption for glitch ideas.
- [[00 Ideas/(C) Brainstorm 2026-12-14 - Mayor, Story and Relics]]: where the glitch area and the foreshadowing were agreed.
