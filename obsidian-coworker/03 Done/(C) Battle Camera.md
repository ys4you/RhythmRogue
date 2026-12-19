# (C) Battle Camera

> Worked out and built with Yesse on December 19, 2026. In the game: `BattleCamera` on `Battle_camera` in `BattleScene`. Tested on Wren in the village with an idle player; not played with real input or in a full run yet.

## What it does

The battle felt static, so the view now follows the song like FNF: it zooms toward whoever is singing and goes back to the full picture when both sides sing or nobody does.

- **Middle:** zoom 1.0, the full 384x216 picture, the same as before.
- **Focus:** zoom 1.2 toward the singer. At 1080p that is 6 screen pixels per art pixel, so the pixel art stays clean when the camera is still. The view never goes past the edge of the background, so the edge colour never shows.
- In the village a focus pans 32 art pixels: the singer moves toward the centre and gets bigger, the other character stays on screen near the edge.

## How it decides

On every beat each highway is asked: do you have a note, or a hold still sounding, between 2 beats ago and 1 beat ahead?

- Only the enemy: focus on the enemy. Only the player: focus on the player. Both or neither: middle.
- **Lead, 1 beat:** the camera starts moving a beat before a side's first note.
- **Quiet, 2 beats:** a short rest between phrases doesn't send it back to the middle.
- Going from a singer back to the middle needs two beats in a row, so when the turn passes from one side to the other it goes straight across instead of stopping in the middle for a beat.
- It reads the live note lists, so counter-attack notes, an escalated chart and authored charts all count.
- With the generated charts: intro, breaks and outro on the enemy, verses on the player, choruses in the middle. Wren's test matched the sections exactly.

## Motion

- Eases (SmoothDamp) in about 1 beat at the song's BPM, so faster songs get a quicker camera.
- Freezes while paused, sits in the middle during the intro and goes back to the middle when the song stops (win, loss), so the area transition still captures the full picture.
- Aims at each character's sprite centre, measured once at battle start, so sing poses don't shake it.

## How it's built

- **The camera doesn't move.** The arrows and notes are world sprites on the same Main Camera, and its Pixel Perfect Camera sets the size every frame. So `BattleCamera` puts the background, the enemy and the player under a `BattleStage` object and moves and scales that. Arrows, notes, particles, UI and the CRT stay put. One transform per frame, nothing while at rest.
- `HighwayBase.HasNotesBetween(from, to)`, implemented by `NoteHighway` and `EnemyHighway`.
- `BattleManager` hands the background and characters to `BattleCamera.Setup` after spawning them.
- Anything new that should move with the background (crowd layer, boss props) goes under `BattleCamera.Stage`.
- Tuning on the component: Focus Zoom 1.2, Lead Beats 1, Quiet Beats 2, Move Beats 1.

## Setting

**Settings > Display > Camera Movement**, on by default (`CameraMovementSetting`). Off snaps straight back to the full picture, also mid-fight from the pause menu. The Display rows were tightened (start -210, gap 70) so six rows fit above Back.

## Open

- Play it with real input and in a full run, also in the Sanctum (feet at y=158, so the camera sits lower there).
- The hit shake still moves the Main Camera, so it shakes the arrows too, as before.
- Seen while testing in the editor: twice the song ended early with the enemy alive (the Conductor treats a stopped AudioSource as the song's end). It looked tied to the editor's audio during screenshots, not to the camera, but worth watching.
