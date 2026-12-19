# (C) Map Redesign - Spiral Map

> Worked out December 1, 2026. The spiral map was built in Unity the same day (`ee3ed2b`, `7fc03d9`), and drawn node icons were added December 2. The village map followed December 7 (`a933cd1`), and the icons became one shared set of grey keys December 8 (`26e8cc1`). Not played in full runs yet.

## Why

The map worked, but it looked flat: thin lines on a grey background, small icons with nothing under them, empty sides, and nothing moved. The goal is a map that feels unique, like Inscryption's, where the map is an object in the world instead of a menu.

## The idea

- **The map is a place, not a menu.** Every area uses the same frame: the layout, node states, player figurine and beat pulse. Each area swaps in its own floor, props, node sprites and palette.
- **One MapTheme ScriptableObject per area** holds the area's look. SpiralMapView only reads the theme, so a new area is a new asset, not new code.
- **Sanctum:** a ritual sigil painted on the stone floor. The boss is a burning altar in the center. Cleared nodes get a lit candle, and hooded cultists watch from the dark with glowing eyes.
- **Village:** the spiral becomes a dirt road winding between houses and trees to the cobbled square. The boss is a bell tower in the center. Cleared nodes get a small waving flag. (Changed December 7: the boss landmark is the windmill on a hill. In the game, cleared village nodes get the same code-drawn candle as the Sanctum; the flag isn't built.)
- **Layout: a spiral.** Steps sit along one track that winds inward to the boss, with 1 to 3 lanes per step.
- **Camera:** follows the player and frames the next choices. A whole-map view (Z) shows everything. (Changed December 19: the player can pan and zoom freely to plan a route, see Camera controls below.)
- **Node and path states:**
  - Visited: solid path, plus the area's marker (candle or flag)
  - Reachable: bright dashed path that marches, icon bobs on the beat
  - Locked: faint dots, dim icon
  - Selected: corner brackets and a popup with the node type and an Enter button
- **Everything pulses on the beat:** reachable nodes, path dashes, candle flames, the village bell.

## Options considered

| Option | Result |
|---|---|
| Concentric rings with a zoom camera | Works and scales to any length, but you can't always see where the run ends |
| One spiral track | **Picked.** Easier for the player to read, and the end is always clear |
| Several smaller circles per area (chambers) | Parked. Could come back for very long areas, with a checkpoint between chambers |

## Implementation notes

- **The generator mostly stays the same.** The layout step changes: layer becomes the position along the spiral, and lane becomes a small offset across the track.
- **8-color rule:** fake light and glow with palette swaps and dithering, not URP 2D lights, since lights blend into colors outside the palette.
- **Props are placed automatically** in free space and never cover a node or a path. Hand-placing props per area would be a rabbit hole.
- **Village density:** the gaps between turns are narrow, so the village looks packed. If it's too crowded, widen the turn spacing in the village theme only.
- **Beat pulse:** driven by the audio clock (`AudioSettings.dspTime`), not frame time, so it never drifts from the music.

## What's built (December 1)

- **Scripts** in `Scripts/Map/Spiral`: `SpiralLayout`, `SpiralMapView`, `SpiralNodeView`, `SpiralPathView`, `SpiralMapCamera`, `MapBeat`, `MapTheme` and `MapPixelArt`.
- **RhythmRogue > Build Spiral Map** sets up MapScene: imports the Sanctum map art (772 x 456 px) and the altar sheet, creates `Data/MapThemes/SanctumMapTheme.asset` and wires the view and the camera.
- **Camera:** follows the player in the Pixel Perfect Camera's whole-number zoom steps. Z (gamepad Y) shows the whole map, and a new run starts on the whole map before stepping in. (Replaced December 19, see Camera controls below.)
- **Beat:** `MapBeat` reads the audio clock; the tempo is the theme's `bpm` (100 for now, set by ear).
- **Existing code:** `MapScreen` has a `Spiral View` slot (empty brings back the old map), `MapUI` has a world-space mode that only draws the HUD and the info panel, and `MapGenerator` layers now have at most 3 nodes, so a seed gives a different map than before.
- **Player:** uses the same `PlayerVisual` as battle (`7fc03d9`), so it shows the placeholder until the player has art.
- **Placeholders:** pads, candles, candle light, brackets and the arrow are drawn in code from the theme's 8 colors.

## Camera controls (December 19)

Yesse: the camera was too locked. The player couldn't zoom or look around, it stuck to the player, and the zoom stepped roughly. Players need to move around the map to plan their route (Sam from the player panel said the same on December 1).

- **Pan:** drag with the left mouse button, WASD, or the right stick. A press only becomes a drag after 8 screen pixels, so clicking a node still works; nodes are now picked on release.
- **Zoom:** scroll wheel (toward the cursor), Q / E, - / =, or LB / RB. Whole map (2x at 1080p) up to 6x.
- **Back to the player:** selecting a node (mouse, arrows or d-pad) or hopping always brings the camera back to following the player and their choices (Yesse's call, same day). Z (gamepad Y) does it too; Z again toggles the whole map.
- **Arrows and the d-pad pick nodes; WASD no longer does** (it pans now).
- **Follow stays the default:** the camera follows until the player pans or zooms, and every map visit starts following again. A new run still shows the whole map for a second first.
- **Smooth, but crisp at rest:** zoom always lands on a whole number of screen pixels per map pixel and glides between steps (0.2 s, ease-out). The camera now sets its own size and turns off the Pixel Perfect Camera in MapScene, so panning moves smoothly instead of in whole map pixels. Checked at 4x: every art pixel is an even 4x4 block.
- **Area transition unchanged:** the whole-map view is still 960 x 540 at 1080p, so the Note hits picture lines up.
- **Code:** `SpiralMapCamera` (rewritten), `SpiralMapView` (click on release, `OnNodeSelected` event and `IsHopping`, arrows only).
- **Open:** play it with a real mouse and gamepad; keyboard pan speed (1 screen per second) and the 6x limit were picked without playing.

## Node icons (December 2)

The code-drawn placeholder icons are replaced with Yesse's own 16x16 icons for Enemy, Elite, Event, Shop and Rest. The boss has no icon, since the altar is its picture.

- **Files:** `Art/Map/node_<type>_16.png`, next to the old 32x32 icons, which are unchanged. Replaced on December 8 by the grey keys (see Node icons, December 8). Drawn part at most 13x13, sitting on the bottom row, Sanctum colors only.
- **Import settings:** Sprite (2D and UI), Single, 32 PPU, Pivot Bottom Center, Point, no compression, Read/Write on. Read/Write is needed for the recoloring; without it the icon shows unchanged in every state and a warning is logged.
- **One sprite per node type.** `MapTheme.NodeIcons` now holds one `sprite` per type instead of reachable, locked and visited sprites. All five are assigned on the Sanctum theme.
- **Locked and visited are made in code** by `MapPixelArt`, by swapping palette colors. The reachable state shows the drawn sprite as is. The copies are cached and destroyed in `Release()`.
- **Mapped by palette slot, not by hex value,** so the same table works for the village and later areas, as long as their icons use that area's 8 colors. Pixels that match no palette color stay as they are.
- **Empty slots** still fall back to the generated placeholder icons.

| Drawn slot | Locked | Visited |
|---|---|---|
| OffWhite, WarmGold, AmberOrange | BgLight | RustOrange |
| RustOrange, BgLight | Shadow | Shadow |
| Shadow, BgSurface | BgSurface | BgSurface |
| BgDeep | BgDeep | BgDeep |

To tune it, edit `IconSwaps` in `MapPixelArt.cs`: one row per drawn slot, with its locked and visited slot.

Preview of the table on the real icons (reachable, locked, visited):

![[(C) map-icons-16-states.png]]

- **Watch:** the shop bag is mostly RustOrange, which turns Shadow in both states, so its locked and visited versions only differ in a few highlight pixels. The visited node still has its lit candle and pad rim, so check in play whether that's enough.

## Village map (December 7)

- `Data/MapThemes/VillageMapTheme.asset`: `village-spiral-map.png`, the windmill (`village-windmill-fx.png`, 4 frames, one per beat) as the boss landmark, the Candle8 colours and 100 BPM.
- Each Area points to its own theme (`Area.mapTheme`); MapScene's theme is only the fallback.
- MapScene starts on `Area_Village`, so every run begins on this map.

## Node icons (December 8)

- **One shared set:** `Art/Map/node_<type>_16_key.png`. The December 2 files and the village copies from December 7 are gone.
- **Grey keys:** each icon is drawn in 8 fixed greys, black to white, one per role. `MapTheme.iconColors` says which of the area's 8 colours fills each grey (Outline, Deep, Dark, Muted, Mid, Light, Highlight, Peak), so every area colours the same icons.
- **States:** after the fill, locked and visited still swap slots with `IconSwaps` in `MapPixelArt.cs`, as in the table above.

## Player panel (December 1)

| Persona | Reaction | Notices it? | Playing on |
|---|---|---|---|
| Mika, the FNF fan | Love | Yes | More likely |
| Sam, the Spire veteran | Like the look, Meh on the choices | Yes | No change, unless routes branch more |
| Jordan, the rhythm purist | Meh | Only if it drifts | Less likely if it's off-beat |
| Lee, the casual Steam buyer | Love | Yes | More likely |
| Rae, the streamer | Love | Yes | More likely |

- **Mika:** the beat pulse makes the map feel like part of the song. Wants the boss visible on the map. A hop plus camera move over about a second gets boring between songs.
- **Sam:** plans routes, so a camera that hides most of the map means pressing Z every turn. 1 to 3 lanes that only link to neighbors give fewer real choices than Spire's seven columns.
- **Jordan:** the pulse must match the music exactly, or it trains bad timing before the fight.
- **Lee:** "walk the road to the middle" is clearer than a grid. On a small screen the icons are tiny and the tight turns look busy.
- **Rae:** the zoom-out over the lit spiral is the clip. Wants that shot at the end of every area with the seed on screen, and clear corners for a webcam.

**What the real testers say:** nobody has seen this map yet. Closest data: Wendy never reached a shop, so the village's guaranteed shop should sit early on the road and stand out.

**Summary**
- **Who it's for:** Lee and Rae most, Mika thanks to the beat pulse.
- **Biggest risk:** fewer meaningful routes than a grid map, and a camera that hides the plan from players who like to plan.
- **Smallest version:** keep the spiral, start each area with a short zoom-out over the whole spiral before flying to the player, let lanes sometimes link two apart so routes can cross, and drive the pulse from audio time.
- **Scope check:** the map is seen every run, so this moves toward v1.0.
- **Verdict:** Tweak first. Build the spiral with the area-start zoom-out and more lane crossings.
- **Ask real testers:**
  1. Before the first fight, where did you think the run ends?
  2. Did you use the whole-map view, and when?
  3. Did you pick your route on purpose, or just click the closest node?

## Mockups and demo

- [Mockup canvas](https://claude.ai/artifact/TNpiGz72QLViepWEVkkxcv): the Sanctum sigil and the village on rings, same map in both areas.
- [Playable demo](https://claude.ai/artifact/VnFy3ar6TQHHadmt2wi1rp): rings with a zoom camera, the spiral in the Sanctum, and the spiral in the village.
- Both links are private to Yesse's claude.ai account. The mockup images weren't saved to the vault.

## What's left

- Check the player at the entrance: the first node's icon overlaps his hat, since the entrance is 26 px below the first layer and the player is 32 px tall (found December 7, [[01 In Progress/(C) Area Transitions]]).
- Play full runs on the new map and check the icon states, especially the shop.
- Draw the remaining placeholders (pads, candles, brackets, arrow) if the code-drawn ones don't hold up.
- Add an end-of-area recap shot (a new run already starts on the whole map).
- Let lanes sometimes link two apart, then check if routes feel different.
- Decide how the village handles density: wider turns or fewer props.
