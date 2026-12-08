# (C) Sanctum Battle Background

> Worked out with Yesse on December 2, 2026. In the game since December 5 as the **Ritual Chamber**: the cleaned DALL-E plate with flickering fires, on the Sanctum theme as a prefab since December 7 (see In the game). Not played in full runs yet.

## Why

The village has a background for during the song; the Sanctum had none.

## The look

- **View:** a cult hall seen from a high camera, one-point perspective. The horizon sits at y=40 of 384x216 and the back wall is far away (floor line at y=92), so the floor fills most of the screen and the side walls run back toward the altar. The first version copied the village's horizon and vanishing point (the end of the path at y=138), which looked too much like the village.
- **Back wall:** a round window with the rotating sigil (an eye in a triangle), the altar with its fire under it, two banners and a row of hooded cultists.
- **Floor:** stone tiles in perspective with a few cracks, and a ritual circle between the two characters: a double outer ring, a rune band, an eight-pointed star, four seals and the eye-in-triangle sigil in the centre. The stone inside is scorched dark, the lines glow, and the glow spills over the rim.
- **The circle is an original design.** The reference was the Fullmetal Alchemist transmutation circle, so the circle only borrows its spirit and is built on the Sanctum's own sigil. That keeps it safe to ship.
- **Props:** two braziers, candles around the circle, a lectern with a book (left), a stack of books (right), two scrolls, an open spellbook with candles in the foreground, lanterns hanging in the top corners, and cultists along the side walls.
- **Characters** stand on the circle's rim, at their fixed positions from `BattleScene`. The circle's near edge stops above the receptors.
- **Floor colour:** BgLight `#703c67`, like the village's ground slot. A dark floor made the receptors and the empty part of the HP bar disappear.
- **Colours:** exactly the 8 Sanctum colours; lane colours are the only exception.

![[sanctum-battle.gif]]
![[sanctum-battle.png]]
![[sanctum-battle-no-notes.png]]
![[sanctum-battle-plate.png]]

The characters and HUD in the mockups are stand-ins: a hooded cultist drawn for the mockup (not the real Zealot sprite), the village stand-in player, and the village HUD mapped onto the Sanctum colours. The title "Zealot" uses the HUD font.

## Files

The December 2 pixel base. Copies are in `Art/Battle/Sanctum`, but the game doesn't use them anymore: the Sanctum theme has no layers since the Ritual Chamber replaced them (see In the game).

| File | Contents | Animation |
|---|---|---|
| `sanctum-battle-bg.aseprite` | Walls, Floor and Props layers | Static |
| `sanctum-battle-sigil.aseprite` | 4 frames, tag "Beat" | `BeatSpriteSwap`: 30 degrees per beat, loops every 4 beats |
| `sanctum-battle-crowd.aseprite` | 2 frames, tag "Bob" | `BeatSpriteSwap`, so the crowd bobs every other beat |
| `sanctum-battle-flames.aseprite` | 4 frames of 150 ms, tag "Burn" | Time loop, like the altar on the map |
| `sanctum-battle-plate-native.png` | The flattened plate at 384x216 | None |

- Every file is RGBA, 384x216, with a palette of the 8 Sanctum colours named by their `UIHelpers` slots.
- Import like the map files: PPU 32, Point filter, no compression, Import Mode Merge Frame. Put all four at the same position with a centre pivot, sorted bg, sigil, crowd, flames.
- The animated layers never cover a prop, so they can sit on top of the merged background.
- Fits the plan in [[01 In Progress/(C) New Area - Village]]: one ScriptableObject per area lists its layers and sort order.

## DALL-E pass

Upload `sanctum-battle-plate.png` (no HUD, no characters) with this prompt:

```
Edit this 16:9 pixel art game background of a dark cult hall. Keep the layout exactly: the camera angle, the back wall with the round glowing window and its dark eye-in-triangle sigil, the altar with fire under it, the ritual circle on the floor with its rings, eight-pointed star, four seals and centre sigil, the braziers, the candles, the lectern, the books and the open spellbook in the foreground.

Improve it like a real photo of this room: low-key firelight. The circle lines, the window and the fires are the only strong light sources, so warm light falls on the nearby floor, pillars and robes, and everything else falls off into shadow. Add depth: the back wall and crowd are lower in contrast, the foreground is darker. Add framing: dark pillar edges and hanging chains in the near left and right corners, and a dark vignette toward the edges.

Keep these areas calm: the top strip stays dark (UI goes there), and the bottom fifth of the floor stays flat with few details (arrows go there). Leave clear space on the circle's rim at about 25% and 75% of the width, where two characters will stand.

Style rules: NES-style pixel art at 384x216 pixels, upscaled 5x with hard square pixels. No anti-aliasing, no gradients, no blur, no texture noise. Only these 8 colours: #150c21 #332232 #5a2d2a #703c67 #b15b35 #eaa44a #f0ce6e #fcf8f4. Dark outlines in #150c21.

Avoid: text or letters, new characters, photorealism, 3D rendering, new colours, changing the circle's design.
```

After DALL-E:

1. Lock it back to 384x216 and the 8 colours with `pixelify.py` ([[05 Skills/pixel-art-conversion]]). It only makes square sprites, so use its palette-lock step with a straight 384x216 resize, like the village.
2. DALL-E returns one flat image, so split it back into the layers above in Aseprite. The sigil, crowd and flames stay as they are.

## DALL-E result (December 2)

Yesse likes it. Converted to 384x216 and the 8 Sanctum colours (straight box resize, nearest colour in Lab); most pixels were already close to the palette, so the lighting, framing and glow survived.

![[sanctum-battle-dalle.png]]
![[sanctum-battle-dalle-lanes.png]]

- **Floor problem:** DALL-E made the floor dark, and the receptors almost vanish on it (see the lanes check). Fix options: lighten the floor strip behind the receptors (about the bottom third) to BgLight like the pixel base (Claude's pick, art only), or give receptors a light backing in code (changes them in every area). Not decided.
- **Clean up in Aseprite:** stray purple specks on the side walls and floor, the back wall cultists turned into soft blobs.
- **The star changed** from eight points to a different star. Still an original design, fine to keep.
- **Still one flat image.** Next step: pick the floor fix, then split it back into Walls, Floor and Props, with the sigil, crowd and flames layers on top. The native file is `sanctum-battle-dalle-native.png`. (Done differently on December 5: the plate stayed one base sprite with the fires cut out on top. See In the game.)

## Idea: flickering light (December 2, option 2 built December 5)

The DALL-E lighting is baked in. URP 2D lights and see-through glows break the 8-colour rule, so a flicker has to stay inside the palette. Three options, simple to most work:

1. **Only the flames move.** The glow is painted once and stays still, like NES games did. Free, the flames layer already exists.
2. **Light pool frames.** Cut the glow around each fire (braziers, altar, lanterns) into its own small sprite with 3 versions (normal, a bit bigger, a bit smaller), each moving the glow edge one step on the colour ramp. Swap them on the flame timer or on the beat. Cheap and exact 8 colours.
3. **Palette-shift shader.** A grey light map says how lit each pixel is; a shader moves lit pixels one step up or down their ramp (BgSurface, Shadow, RustOrange, AmberOrange) from a flicker value. Most accurate, covers the whole scene, and could double as the per-area palette swap. Real shader work, every colour needs a ramp.

Claude's pick: start with 1, add 2 for the two braziers and the altar (3 sprites, 3 frames each). Only go to 3 if it still feels flat in a real fight.

Extra: flash the ritual circle's lines from AmberOrange to WarmGold on every beat with `BeatPulse`. The lines are their own colour, so it's a palette slot swap.

## Built in Unity (December 3)

The battle background system is in code, for every area. Committed December 5.

- **`BattleBackgroundTheme`** (Data, ScriptableObject): a list of layers, back to front. Each layer has its frames and one animation: Static, Beat Loop (a frame every N beats), Beat Flash (second frame right after each beat) or Time Loop (fixed frame time). Plus an edge colour for the camera, since screen shake shows 1 or 2 pixels of it at the edge.
- **`BattleBackground`** (Battle): builds one sprite per layer on the camera centre, snapped to the pixel grid, at sorting order -1000 and up, behind the lane backdrop, characters and receptors. Beat layers read the Conductor's song position, so they never drift and follow the Mayor's tempo change for free.
- **`Area.battleBackground`** picks the theme per area. `BattleManager._defaultBackground` is used when there is no run (playing BattleScene directly).
- **RhythmRogue > Build Sanctum Battle Background** imports `Art/Battle/Sanctum/sanctum-battle-{bg,sigil,crowd,flames}` (.aseprite or .png), fixes the Aseprite import settings (32 PPU, Merge Frame, centre pivot in canvas space, Point), fills `Data/BattleBackgrounds/SanctumBattleBackground.asset`, and links it to the Sanctum Area and BattleScene. Run it again after redrawing; it keeps animation settings changed on the theme.
- **Placeholder art:** the four December 2 pixel-base files are copied into `Art/Battle/Sanctum`. Overwrite them with the new art under the same names.
- **Art rules:** every layer and frame is 384x216, transparent where empty. Animated parts get their own file with frames. No rotation in code: rotating pixel art off 90 degrees breaks the grid, and a 4-blade windmill turned a quarter looks the same, so the village windmill is 2 frames (+ and x).
- **Lane backdrop:** the 62% dark lane panel still draws over the middle of the background. Turn it off in Settings to judge the art.
- **Since December 7** a theme can also hold a **prefab** for parts with their own scripts. **RhythmRogue > Use Ritual Chamber As Sanctum Background** saved BattleScene's RitualChamber as a prefab on the Sanctum theme and removed it from the scene.

## In the game (December 5 and 7)

- **Ritual Chamber** in `Assets/RitualChamber/` (outside `_Project`):
  - `RitualChamber_Base.png`: 384x216, 7 of the 8 Sanctum colours, 93% the same pixels as `sanctum-battle-dalle-native.png`, so the cleaned DALL-E plate.
  - `Fires/`: 15 fires (two braziers, two lanterns, the altar, ten candles), each with 4 flame frames and 3 glow sizes (two circle candles have no glow), placed from `RitualChamber_Manifest.json`.
  - `FireFlicker` loops each flame at 5 to 10 fps (set per fire on the prefab) and steps its glow between the sizes at random times. It runs on time, not on the beat, and uses `UnityEngine.Random` (visual only).
  - **Tools > Ritual Chamber > Build In Scene** builds it from the manifest. `RitualChamberImporter` sets 32 PPU, Point and no compression for everything in that folder.
- **The theme:** `Data/BattleBackgrounds/SanctumBattleBackground.asset` has an empty layer list and the `RitualChamber.prefab`. It is also BattleScene's default background.
- **Not in:** the beat-synced sigil and crowd layers, and the ritual circle flash on the beat.

## Open

- **Floor under the receptors:** still dark. The bottom third of the plate is 84% the two darkest colours, so the floor fix from the DALL-E result (lighter floor, or a receptor backing in code) wasn't done.
- Check it with the real Sanctum enemies in front of it (Acolyte, Cultist, Zealot, High Priest).
- Decide whether the lane backdrop goes away for good (the village mockup already drops it).

## Scope check

This is art for the existing area, so it moves toward a content-complete v1.0. The next tasks in Current Status (self-playtest, then external testers) still come first.
