# (C) Area Transitions

> Idea, worked out with Yesse on December 7, 2026 through a player panel, a research report and a playable demo. Not in Unity yet. It builds on area chaining, which is in Update 2. Replaces the November 30 plan of "a title card and a palette fade is enough for v1".

## Why

Today a boss win ends the run (`BattleResultHandler` routes bosses to SummaryScene). Once the village sits before the Sanctum, the game needs a moment between areas that tells the player the world changed, without dead time on repeat runs.

## Decided (December 7)

- **The village always leads straight to the Sanctum.** No area choice after the village boss for now, and the transition plays on its own, without input.
- **Every area starts on its map.** After the transition the player sees the whole map first, then the camera steps in to them, the same as a new run does today. A transition never drops the player straight into a battle.
  - A breather after the boss, the hardest song of the area. Slay the Spire, Hades II and Dead Cells all put a rest or a choice at the act break.
  - The whole-map view shows what's new: where the area ends, the new node icons, the route.
  - The first route choice (shop or event first) happens there.
  - No extra code: it reuses the existing map start.
  - If the first thing in an area should be a fight, give that map's first layer a single enemy node.
- **Direction: Note hits** (below). Yesse: "this feels correct". The exit half is the part he wanted; the title card is not what he wants, and the enter half is a placeholder.

## The flow

Boss win, then heal and boss reward, then the transition, then the next area's map on the whole-map view, then the camera steps in to the player.

## Note hits (chosen direction)

Yesse's idea, built on the lane wipe: notes fall, get hit on the beat, and each hit pulls two colours off the picture into the lane.

| Bar (100 BPM) | Phase | What happens |
|---|---|---|
| 1 | Village | The receptors appear. The first note starts falling on beat 4. |
| 2 | Exit | One note per beat, left to right. On each hit two village colours peel off the picture: every pixel of those colours swirls into the receptor, leaving holes. The lane fills from the bottom with a scrolling two-colour dither. After 4 hits all 8 colours are gone and the screen is four scrolling lanes. The traveller stays lit on top in his own palette. |
| 3 | Swap (title card for now) | On each beat one lane switches from its village pair to the next area's pair. The name sits on a dark plate in the middle. |
| 4 | Enter (placeholder) | Four more notes. Each hit throws its lane's pair out of the lane onto the map, where the pixels land in their places. Floor first, fires last. |
| 5 | Map | The camera steps in to the traveller. |

**Colour pairs** (dark to light; plum is the village background, so it leaves last):

| Lane | Village, out | Sanctum, in |
|---|---|---|
| 1 (left) | slate `#5c668a`, brick `#9a5552` | BgDeep `#150c21`, BgSurface `#332232` |
| 2 (down) | teal `#58979d`, terra `#cd8769` | Shadow `#5a2d2a`, BgLight `#703c67` |
| 3 (up) | green `#79d86d`, gold `#eac378` | RustOrange `#b15b35`, AmberOrange `#eaa44a` |
| 4 (right) | cream `#e0f0af`, plum `#42333c` | WarmGold `#f0ce6e`, OffWhite `#fcf8f4` |

- **Holes:** pixels that left show plum, and the next area's darkest colour once plum is gone.
- **Dither:** a gradient down each lane, colour A blending into colour B and back (a triangle wave with a 108 px period), ordered with an 8x8 Bayer matrix, scrolling down at 180 px per second like a hold note. Each lane starts at a different phase. Yesse picked the gradient over an even 50/50 mix.
- **Swirl:** every pixel waits 0 to 0.25 s, then flies 0.45 s along a spiral into the receptor (out of it on the enter). The spiral turns the other way in every other lane.
- **Sound:** a short blip per hit, pitched per lane.

![[(C) transition-note-hits.png]]

### Open

- **Title card.** Yesse doesn't want the dark plate with the name over the lanes. Options on the table:
  1. No card: the lanes go straight from village colours to the new colours, and the name appears at the top of the map once the lanes clear.
  2. The lanes spell it: the name is cut out of the four lanes in the new area's darkest colour and scrolls with the dither.
  3. The name as notes: the letters fall down the lanes and land on the receptors on the beat.
- **Enter half.** The mirror version is a placeholder; Yesse has no idea for it yet.
- **Cost.** The most expensive option to build. The plum pair alone is about 24,000 flying pixels, the Sanctum floor about 140,000. In Unity: GPU particles from a sampled set (for example every 4th pixel) should look almost the same. The demo moves every pixel and still draws a frame in under 9 ms.

## Other options in the demo

| Option | What it does | Needs in Unity |
|---|---|---|
| Colour by colour | Yesse's first idea, liked. The village gives up its colours one per beat, darkest first, until only the lit windows and the sun are left. Then the plum swaps to the Sanctum's dark, the name comes up, and the map gets its colours back one per beat, floor first, fires last. A swatch row at the bottom shows which colours are in. One colour per beat takes 4 bars (about 10 s), too long for repeat runs; two per beat takes 2 bars. | A palette lookup with an on or off switch per colour slot |
| Classic fade | Everything, the player too, steps down one shade per beat, a dark title card, then the map steps up. The plain NES version. | A darken lookup on the whole screen |
| Lone traveller | The world fades but the traveller stays lit in his own palette, stands next to the title card, and the map appears around him. Claude's pick before Note hits existed. | The darken lookup on the world layers only |
| Lane wipe | The four lanes drop like notes, one per beat, the receptors count in on the card, then the lanes lift off the map. | Four sprites and a tween, no shader. The cheapest option |
| Iris | A circle closes on the traveller on the beat, then opens again from the altar in the centre of the map. | A hard-edged circle mask |

![[(C) transition-colour-by-colour.png]]

## Palette test: CL8UDS (December 7)

- **Palette:** [CL8UDS by _Nicola](https://lospec.com/palette-list/cl8uds), made for clouds at sunset: `#fcb08c` `#ef9d7f` `#d6938a` `#b48d92` `#a597a1` `#8fa0bf` `#9aabc9` `#a5b7d4`. A candidate for the dream area.
- **How it was tested:** the Sanctum's map art recoloured slot by slot, dark to light: `#b48d92` `#a597a1` `#8fa0bf` `#d6938a` `#9aabc9` `#ef9d7f` `#a5b7d4` `#fcb08c`. The name "THE DREAM" was a placeholder.
- **Lanes:** every pair mixes a warm and a cool tone, so each lane becomes a sunset gradient. Works well.
- **Map:** goes flat. All 8 colours sit between about 62 and 78 lightness (L*), with no darks, while the Sanctum art is mostly its darkest colours. A dream area in this palette needs its own art: light shapes, no dark outlines.
- **Player:** he becomes the darkest thing on screen, so he reads well. His own palette pays off here.

![[(C) transition-note-hits-cl8uds.png]]

## Building it in Unity

- **Area chaining:** give the Area ScriptableObject a `nextAreas` list. After a boss win, `BattleResultHandler` goes to the first area in it; an empty list goes to SummaryScene as today. One entry is the automatic transition, and the area choice can come back later without a rewrite.
- **Before the transition:** heal the player and give the boss reward.
- **Palette effects without breaking the 8-colour rule:** author sprites in palette indices and sample a small palette texture in a URP 2D shader (8 columns, one row per fade step; point filter, no compression, sRGB off, clamp). A fade steps the row index on the beat, so an off-palette colour can't appear. The same darken lookup also serves the planned battle background dim and the lane backdrop. The player gets his own material that ignores it. See Cyanilux's "Swapping Colours" tutorial.
- **Per-colour switch** (Colour by colour, Note hits): the same lookup with an on or off mask per slot.
- **Beat sync:** drive every step from `AudioSettings.dspTime`, like `MapBeat` does. Start the next area's music with `AudioSource.PlayScheduled` on a bar line. Never go silent between areas: filter the old track down and play a stinger on the downbeat.
- **Skips:** the first time plays in full; after that a press jumps to the next bar line. Never put information only inside a skippable animation.
- **Map end:** `SpiralMapCamera` already starts a new run on the whole map and steps in (`_introSeconds`), so the transition hands over to that.

## Found while building the demo

- **The first node overlaps the player's hat at the map entrance.** The entrance is at radius 212 and the first layer at 186 (`SpiralLayout`), so they are 26 px apart while the player is 32 px tall. It happens in the game too if the map uses the battle sprite.
- **The Sanctum map art uses only 4 of its 8 colours** (BgDeep, BgSurface, Shadow, AmberOrange); the altar and node icons use the rest. For per-colour transitions, the floor needs more colours to make every step visible.

## Player panel (December 7)

Run before Note hits existed, on three options: a title card only (A), "the world fades, he doesn't" with a zoom-out recap over the cleared map (B), and a walk across a strip between areas (C).

| Persona | Reaction | Notices it? | Playing on |
|---|---|---|---|
| Mika, the FNF fan | Like | Yes | More likely |
| Sam, the Spire veteran | Meh | Yes | No change |
| Jordan, the rhythm purist | Like | Only if off beat | Less likely if off beat |
| Lee, the casual Steam buyer | Like B, dislike C | Yes | No change |
| Rae, the streamer | Love | Yes | More likely |

- **Mika:** wants a character moment, like Wren waving you off.
- **Sam:** cares what changed (heal, item pool, boss relic); put it on the card or he skips it.
- **Jordan:** every step on the beat, or he hates it.
- **Lee:** fine once, wants a skip from the second run.
- **Rae:** the zoom-out with the seed is the clip, the lone figure on a dark screen the thumbnail.
- **Biggest risk:** dead time on repeat runs.
- **Verdict:** Tweak first: B over A, cut C, build with area chaining.

## Research (December 7)

Full report: [[06 Attachments/(C) Research - Area Transitions]]. The patterns that matter here:

- **NES fades were stepped because of the hardware.** A colour drops one brightness row per step (subtract `$10`), so a fade has about 4 steps; the black card between levels hid the next level loading. The authentic version is also the cheap one and fits the 8-colour rule.
- **Retro-style games keep the hard tools and add modern pacing.** Shovel Knight replaced alpha with flashing and did palette effects with an index texture plus a palette texture. Hollow Knight shows a big area title only on first entry.
- **Roguelites put a decision or a preview in the gap.** Slay the Spire's boss relic and heal, FTL's sector map, Balatro's blind screen, Hades' door rewards.
- **Don't hide information inside a skippable animation.** Isaac players skip the floor cutscene and miss the Dream Catcher preview.
- **Rhythm games never let the beat drop.** NecroDancer moves between floors in under a second and muffles the music instead of stopping it; FNF counts in before a song; Hi-Fi Rush synced cutscenes to a click track but says that took about three times as long to make.

## Demo

- [Playable demo](https://claude.ai/artifact/Xf3hY2nB3D5L6ewfjPvr7m), private to Yesse's claude.ai account. Six options with sound, a speed toggle for Colour by colour and a toggle for the next area's palette (Sanctum or CL8UDS).
- Offline copy: `06 Attachments/(C) area-transitions-demo.html`, opens in any browser.
- Built on the real art: Village Square v7, the Sanctum battle background, the Mayor and player concepts, the Sanctum spiral map, altar sheet and node icons, with `SpiralLayout`'s geometry and `SpiralMapCamera`'s zoom steps. The node layout is an example, and the music is a stand-in loop.

## Ask real testers

1. Did you notice the colours leaving and arriving? What did you think was happening?
2. On your second run, did you watch the transition or want to skip it?
3. Did it feel like it was on the beat?
4. When the new map appeared, did you know where you were and where the area ends?

## Scope check

This is polish on area chaining, so it moves toward v1.0 only once chaining exists (Update 2). The self playtest and the external playtest still come first.
