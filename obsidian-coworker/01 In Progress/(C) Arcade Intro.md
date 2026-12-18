# (C) Arcade Intro

> Worked out and built as a blockout with Yesse on December 17 and 18, 2026. Not the start scene yet: the game still boots into the main menu.

## The idea

The game is played on an old arcade machine, and the intro shows it openly. You walk into an open, busy arcade at night, walk around the central group of cabinets to your cabinet in the middle of its back row, and dive into its screen. The main menu takes over at the cut.

## Decided

- **Shown openly from the start**, not saved as a twist for the glitch. The twist is that the machine is broken.
- **Open and busy:** a prize counter with a checkout and tokens, claw machines, a dance machine, racing seats, air hockey and rows of cabinets, all switched on.
- **Your cabinet blends in:** no back room. It stands in the middle of the back row of the central group, facing the back wall, so its screen first shows when the camera rounds the group. Only its DMG4EVR-like paint (the glitch's colours) sets it apart.
- **No 8-colour rule outside the machine:** full colour and full 1920x1080. The rule only applies inside the machine.
- **Real-time 3D in Unity**, not pre-rendered or AI video: the screen shows the real game, the scene can be reused (GAME OVER pull-out, the glitch reveal, the ending) and it can be skipped. Kling only for mood reference.
- **The CRT belongs to the machine:** the cabinet screen shows the menu with the CRT baked in. The live CRT overlay is off in the hall and comes back when the menu scene starts.
- **3D music:** the title theme plays from the cabinet, quiet and muffled at the door, louder and clearer up close, flat and at full volume during the dive, and it keeps playing into the menu without a restart.

## Floor plan

12 by 8 metres. The door is front left, with the change machine beside it. Along the front wall: the prize counter (register, token machine, prize shelves) and three claw machines. A dance machine in the back left corner, two racing seats on the right wall, air hockey in the middle, 5 cabinets on the left wall, 10 along the back wall, and the central group of 7 cabinets back to back. Camera path: the door, past the counter, up the right side between the group and the racing seats, behind the group, turn to your cabinet.

## How the blockout works

- **Build:** RhythmRogue > Arcade Intro > Build Blockout Scene rebuilds `Scenes/ArcadeIntroBlockout.unity` from primitives (`ArcadeIntroBlockoutBuilder`). Change the numbers there and rebuild.
- **Play:** open the scene and press Play. About 13 seconds: door, counter, round the group, hold, dive. Space or Enter skips to the menu, R restarts, Tab shows a 384x216 render of the hall for comparison. Escape doesn't pause here.
- **Camera:** `ArcadeIntroCamera` walks a Catmull-Rom path through 7 keys, holds, then pushes in until the cabinet screen exactly fills the view. Bloom and vignette fade out and SMAA turns off during the push, so the last frame is the menu's own pixels. Checked: the last frame matches the real menu with its CRT (largest difference 1 of 255), and a frame log of the cut shows the CRT is never drawn twice or missing.
- **Sound and scene:** `ArcadeIntroSequence` starts the title theme through `MusicManager.PlaceInWorld()`, preloads MainMenuScene and activates it at the cut. `MusicManager.ReturnToScreen()` makes the music flat again.
- **Rendering:** a second URP renderer (`Settings/IntroUniversalRenderer.asset`, Forward+) used only by the intro camera. The 2D renderer stays the default, so the game scenes are unchanged.
- **Screen picture:** `Art/Intro/Blockout/MainMenuSnapshot.png`, a 1920x1080 capture of the main menu with the CRT on. Retake it when the menu changes.

## Open

- Make the intro the first scene in Build Settings, and skip it or start at the cabinet after the first launch.
- Real art: the cabinet modelled in Blender, pixel art textures from Aseprite, props, baked lighting.
- People in the hall: none, only a cashier, or a few players.
- Time the walk to the title theme (footsteps and the turn on the beat).
- The screen shows a still of the menu. A live render would also show the menu's animation.
- A player who turns the CRT off in Settings still sees it on the cabinet. Two snapshots would fix that.
- The CRT's 2% screen tint lifts dark colours a lot, because UI blends in linear space: the menu background goes from about (26, 16, 38) to (42, 41, 45). Probably the same in every scene. Check whether that's intended.
- The main menu's seed field and Go button sit far apart at 1920x1080. Possibly a layout bug.
