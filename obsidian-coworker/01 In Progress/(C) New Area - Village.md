# (C) New Area - Village

> Worked out with Yesse on November 30, 2026, through brainstorming, player panel checks and mockups. Being built since December 7: the village is the start area of every run, with its map, battle background, Wren the Busker, Bea the Baker and the Blacksmith. The rest of the roster isn't in yet (see Enemy roster). Not played in full runs yet.

## Why

The Sanctum is full of cultists, which isn't a friendly first impression. The bigger problem is the difficulty: both June testers hit a wall at the second enemy (Wendy never saw a shop). A calm first area with a gradual ramp fixes the jump instead of just looking friendlier.

## The idea

- **A new start area: the village.** Every run begins here, before the Sanctum.
- **Stands on its own.** It doesn't foreshadow or lead into the Sanctum, so it still works if the area after it changes later.
- **Vibe:** calm, warm, homely, golden hour. Peaceful, but not boring.
- **Music:** folk and acoustic, mid tempo, steady 4/4, a clear kick. Calm music with a mushy beat teaches bad timing.
- **First fight:** a friendly rival sparring with you, a fight you can't lose even if you play badly (like the first enemy in Die in the Dungeon, or the FNF tutorial). Short song. Also the natural spot to measure timing offset silently.
- **Ramp:** 4 or 5 nodes that get steadily harder, up to where the Sanctum starts. Use a low `DifficultyCurve` area band.
- **Good play means clearing faster, not harder enemies.** Give clean or fast clears a small reward, or skill means nothing in a roguelike.
- **Its own enemies,** not recolored Sanctum enemies.
- **Item pool:** simple common relics that each do one obvious thing (Perfect Lens, Power Chord, Combo Crown, Rhythm Heart fit; of those only Power Chord is still a relic in the game). A pick of 3 before leaving the village. Rare and synergy relics start in the Sanctum. One guaranteed shop node.
- **Boss:** needs a big, showy moment, since the area has to carry itself.

## Art

- **NES rule:** every area uses exactly 8 colors. The lane and arrow colors are the only exception.
- **Palette:** [Jehkoba's Candle8](https://lospec.com/palette-list/jehkobas-candle8): `#42333c` `#9a5552` `#cd8769` `#eac378` `#5c668a` `#58979d` `#79d86d` `#e0f0af`.
- **Slot mapping from the Sanctum** (by brightness, so shadows stay shadows):

| Sanctum slot | Sanctum | Village |
|---|---|---|
| BgDeep | `#150c21` | `#42333c` |
| BgSurface | `#332232` | `#5c668a` |
| Shadow | `#5a2d2a` | `#9a5552` |
| BgLight | `#703c67` | `#58979d` |
| RustOrange | `#b15b35` | `#cd8769` |
| AmberOrange | `#eaa44a` | `#79d86d` |
| WarmGold | `#f0ce6e` | `#eac378` |
| OffWhite | `#fcf8f4` | `#e0f0af` |

- **Grayscale caveat:** BgSurface/Shadow and AmberOrange/WarmGold land on almost the same brightness in the village. Shading that steps between those slots looks flatter. AmberOrange and WarmGold can swap targets without losing contrast.
- **Relics are never recolored.** A relic looks the same in every area so players learn to recognize it. The recolor test turned Golden Touch moldy green.
- **What the strict 8-color rule needs in code:**
  - `UIHelpers` colors become a palette per area (today they are fixed Sanctum colors).
  - No see-through effects: the lane backdrop (62%) and HP bar background (80%) blend into off-palette colors. Either drop the backdrop or fake it with a darken lookup (each color two steps down its ramp).
- **Patched mockup (preferred so far):** no lane backdrop, calm strip right above the receptors (fence moved up behind the characters, one thin grass edge, no dither or details in the lanes), `#42333c` backing behind every receptor, combo number in `#e0f0af` (the most visible color) with a dark outline, score in gold.
- **Animation:** windmill steps a quarter turn on every beat (BeatBob style), characters bob and lean on hits. Cheap and gives streamers something to clip.

![[village-battle.gif]]
![[village-battle-patched.png]]
![[village-battle-patched-no-notes.png]]
![[village-recolor-preview.png]]
![[village-concept-ai.png]]

The last image is the AI village concept (November 30). Use it as a layout reference only: it isn't on the 8-color palette or a real pixel grid yet.

The mockup characters are stand-ins, not designs. The rival's name is kept: **Wren the Busker** (decided November 30); the look is still open.

## Building it in Unity (November 30)

Build the background as a few layers, split by what moves. Not one flat sprite, and not every object separate.

| Layer | Contents | Notes |
|---|---|---|
| Sky | Bands, clouds, sun | Static |
| Far | Far hills, background houses, windmill body | Static |
| Windmill blades | The four blades | Own sprite, rotated in code on the beat |
| Village | Near hills, houses, trees, fence, grass, path | Static |
| Small animated bits | Chimney smoke, laundry (optional) | Own small sprite with a few frames, only if animated |

Why:

- Anything that moves is already separate, so the beat-synced windmill is just a rotation in code.
- Sky, far layer and village are already apart if parallax is wanted later (intro, map).
- Every layer uses the same 8 colors, so the per-area palette swap covers all of them.
- One layer can be redrawn without touching the others.

Only split the houses into separate sprites if the village layout should change per run from the seed. That is a bigger feature; start with layers.

One ScriptableObject per area lists its layers and their sort order, matching the existing rules (config in ScriptableObjects, visuals built in code). The Sanctum and later areas use the same setup.

**In the game (December 10):** `VillageBattleBackground` has thirteen layers in `Art/Battle/Village`: Sky, Clouds (Scroll, 2 px/s), Back, Sails (Beat Loop, 4 frames, a 22.5° turn per beat), Front, Forge Glow (Flicker, flares on every beat), three Window layers (Flicker), Dust, Leaves, Leaves Right and Falling Leaves (Time Loop; both foreground trees, top left and top right, rustle with the wind; the whole leaf corner rustles in a wave with an 8 s gust, and three leaves fall and drift right; leaf frames are crops placed with `topLeft`). Not seen in Unity yet. Rotation in code was dropped on December 3, since rotating pixel art breaks the grid; the 2-frame windmill (+ and x) was replaced by 4 frames on December 10. Still to draw: bakery chimney and smoke. The leaf tips are now their own layer, so a front layer exported again from Aseprite must leave them out. See [[03 Done/(C) Sanctum Battle Background]].

## Layout issues found while mocking up

These come from the real positions in `BattleScene` and `BattleUI.cs`, so they affect the Sanctum too:

- The combo counter sits on top of the rightmost player lane. Hold notes run through it.
- The enemy HP bar covers the top of the inner lanes, where notes enter in downscroll.
- Player HP sits bottom left, under the enemy's lanes, while the player character stands on the right.
- The score uses the AmberOrange slot, which is hard to read on light backgrounds.
- The lanes cover almost 80% of the screen width, so the middle strip carries most of the background art.

## Related ideas from the same session (parked)

- **Area choice after a boss** (Shogun Showdown, Isaac's alt floors): a casual path and a high risk, high reward path. Smallest version: the risky path is a variant of an existing area (darker palette, higher band, modifiers, better rewards). Plan for an area pointing to more than one next area; build the content later.
- **Area transitions:** worked out December 7 in [[01 In Progress/(C) Area Transitions]], replacing the plan of a title card and a palette fade.
- **Random palettes** (like Minecraft's splash text): main menu only, never in gameplay, because players read note colors.
- **Other area ideas:** Catacombs, Bell Tower, Drowned Chapel, Pilgrim's Road, Void Altar.

## Open questions

- The rival is Wren the Busker, a street musician. Still open: personality and final look.
- The rest of the village roster and the boss (only Wren and Bea are in).
- Which three relics go in the opening pick.
- The reward for a clean or fast clear.
- How the unlosable first fight works: today a fight is lost when the song ends with the enemy alive (`OnSongEnded`), so it needs its own rule or very low enemy HP. Not built yet (December 8).

## Player panel (November 30)

| Check | Verdict | Key point |
|---|---|---|
| Start area, first pass | Tweak first | Testers' problem was difficulty, not looks. Keep random palettes out of gameplay |
| Start area with unlosable opener and ramp | Build | The gradual ramp answers the real playtest problem |
| Area choice after a boss | Tweak first | Scope doubles; use variants, one fork in v1 |
| Vibe, look, item pool | Build | Village, golden hour, simple readable relics, guaranteed shop |
| Area stands on its own | Build | Park transitions, title card for now |
| Palette | Candle8 | Clearly different from the Sanctum; test against Sunset 8 in grayscale |
| Battle art | Tweak first | Busy strip above receptors, receptors vanish, HP on wrong side. Fixes 1, 2 and 4 applied in the patched mockup |

## Enemy roster (player panel, November 30)

Suggested by the panel, not decided. Every fight adds one new thing; enemies are friendly and funny, each with its own song.

| Node | Enemy | Teaches | Built on |
|---|---|---|---|
| 1 | Wren the Busker | Hitting notes, a fight you can't lose | New "can't lose" rule |
| 2 | The Baker | Hold notes (kneading the dough) | Existing charts |
| 3 | The Blacksmith | The enemy hits back, guard matters | Counter-Attack (exists) |
| Elite | The Town Crier | Watching the enemy side: he calls, you answer | New modifier |
| Boss | The Mayor (owns the windmill) | Phase 2: the windmill and the song speed up | Mid-song BPM change and a Last Stand style chart splice |

**In the game today (December 10):** Wren, Bea and the Blacksmith, in `BasicEnemies_Village`. The village's elite and boss pools are still the Sanctum's (`BasicEnemies_Sanctum` and `BossEnemies_Sanctum`), so village elites are Sanctum enemies and the village boss is the High Priest. The Town Crier, the Mayor and the can't-lose rule aren't built.

- **Boss:** the panel suggested the Miller; he and the Mayor are combined into one boss, the Mayor, who owns the windmill.
- **Sprite sizes:** the Busker, Baker, Blacksmith and Town Crier are 32x32; the Mayor, as a boss, is 48x48. See [[04 System/(C) Character Art Scope]].
- **Verdict:** Build the Busker, Baker, Blacksmith and Mayor. Tweak first on the Town Crier (needs a new modifier).
- **Biggest risk:** if every village enemy is only a lesson, the village gets boring on repeat runs. Each needs real counterplay.
- **Jordan's rule:** warn a bar ahead before the Mayor's tempo change.
- **Tech risk:** chart generation across a mid-song tempo change needs testing.
- **Other ideas from the panel:** an oma who shreds on the accordion (Mika), a healer and a fast, fragile enemy (Sam).
- **Ask real testers:** Which enemy do you remember, and why? Did you notice the Blacksmith hitting back? Did the Mayor's speed-up feel fair or cheap?

## Wren the Busker (November 30)

The first village enemy and the friendly rival. A young street musician: friendly but tough, cocky and confident. Big straw hat with the brim tilted up to the right, a red band and a green feather, messy red-brown hair, teal vest over a cream shirt, red-brown trousers, dark boots, a lute with its neck pointing up-right, wide stance. 32x32, Candle8 colors only.

- **Base look (chosen):** `wren-idle-32.png`, a DALL-E concept shrunk to 32x32 and locked to the 8 colors. It has no eyes yet.
- **Plan:** Yesse makes his own final version in Aseprite later, using these as references.
- **Feature guide:** the DALL-E "upgrade" shows what to add (eyes and smile, hat band, cream sleeves, belt buckle, knee patch, boot highlights). Shrunk to 32x32 it loses those details, because DALL-E draws him about 49 pixels tall, so they need to be placed by hand.
- **Poses:** idle plus left, right, up and down. Every pose is the idle plus one change (arms, head, lute, a lean of at most 2 pixels); the boots stay on the same pixels so any pose can follow any other. Draw all four sides: flipping turns him away from the player and swaps his lute hand.
- **If poses come from DALL-E:** generate large from the first concept, then shrink every pose with the same scale as the idle, feet on the bottom row, and the same 8-color lock. `pixelify.py` crops each image on its own, which would shift him between poses.
- **In the game (December 8):** sprite `Art/Enemies/wren.png`, EnemyData `SCO/Enemy/Enemies_data/Wren.asset` ("Wren the Busker"), in `BasicEnemies_Village` at weight 1. `minDepthT` 0, so he can take the opener. Chart leans on `pulse` and `walk` (x2 each), with a lower difficulty (-0.1) and HP (x0.8) flavour. Song is a stand-in: `stellar_saga` (the Acolyte's), bpmModifier 0.8. **No can't-lose rule yet:** he has no modifier, so you can lose to him like any other enemy.

![[wren-idle-32-big.png]]
![[wren-concept-dalle.png]]
![[wren-concept-dalle-upgrade.png]]

## The Baker (November 30)

The second village enemy; teaches hold notes. A young village baker girl: warm and cheerful, proud of her bread and a little competitive. Blonde hair with a bun on the side, teal dress with rolled sleeves, wide cream apron, dark shoes, a rolling pin on her shoulder. Musical identity: a steady 4/4 groove with long holds, like kneading dough; her down pose can be pressing the dough. 32x32, Candle8 colors only. Name: **Bea the Baker** (December 8).

- **Concept (chosen):** `baker-concept-32.png`, a DALL-E concept shrunk to 32x32 the same way as Wren and locked to the 8 colors.
- **Scale:** drawn at 94% of Wren's scale, so the bun fits the 32x32 canvas.
- **Hair:** keep it flat (`#eac378` with one `#cd8769` shadow tone). Detailed hair shading turns into noise at 32x32.
- **Headscarf:** DALL-E dropped it. If wanted, add it by hand: one row of `#9a5552` with a `#42333c` line above and below.
- **Rolling pin:** stays `#cd8769`. In the final sprite, give it a clear rolling-pin silhouette: a thick body with a thin handle at each end and a dark outline, so it doesn't blend into her hand.
- **Plan:** Yesse makes the final version in Aseprite, like Wren.
- **In the game (December 8):** final sprite `Art/Enemies/baker.png` (source `baker.aseprite`, split into layers; it isn't in the repo), EnemyData `SCO/Enemy/Enemies_data/Baker.asset` ("Bea the Baker"), in `BasicEnemies_Village` next to Wren at weight 1. Chart leans on the `hold` family (x3) and `pulse` (x1.5). `minDepthT` 0.25 keeps her out of the opener, so fight 1 is always Wren and her hold fragments (difficulty 2) can unlock. Song is a stand-in: `neuro_synth` (the Cultist's), bpmModifier 0.8.

![[baker-concept-32-big.png]]
![[baker-concept-dalle.png]]

## The Blacksmith (November 30)

The third village enemy; the first who clearly hits back, teaching that the guard matters (Counter-Attack). The village's big, burly blacksmith: gruff and a bit smug, friendly underneath. Short hair and a thick beard, teal sleeveless shirt, red-brown leather apron, slate trousers, dark boots, a hammer on his shoulder. Musical identity: hard downbeats like anvil strikes; raising the hammer signals his counter-attack. 32x32, Candle8 colors only. Name still open (ideas: Henk, Bram, Joost).

- **Concept (chosen):** `blacksmith-concept-32.png`, a DALL-E concept shrunk to 32x32 like Wren (92% of his scale), then fixed by hand:
  - The face was redrawn (brows, eyes, nose, a white grin in the beard), then blended into the painterly style with gold highlights on his right and a ragged hairline and beard edge.
  - The apron is shaded with the sun on his right: highlight clusters on the right, shadow clusters on the left, two folds.
- **Colors:** hair, beard and apron are all `#9a5552`; the teal shirt collar keeps the beard and apron apart. Making the beard `#42333c` looked like a mask, so it stays red-brown.
- **To fix in the final version:** the hammer's handle isn't visible, so the head seems to float. Add a 1 or 2 pixel `#cd8769` handle from the head down behind his shoulder.
- **Plan:** Yesse makes the final version in Aseprite, like Wren and the Baker.
- **In the game (December 10):** final sprite `Art/Enemies/blacksmith.png` (source `blacksmith.aseprite`, split into layers like Wren and Bea, with the hammer on its own layer at the bottom; the handle is added; Yesse touched up the face and legs), EnemyData `SCO/Enemy/Enemies_data/Blacksmith.asset`, in `BasicEnemies_Village` at weight 1. Name is a placeholder ("The Blacksmith") until his name is picked. Chart leans on `pulse` (x2, the Backbeat hard downbeats) and `pair` (x2.5, slow same-lane repeats like hammer strikes). `minDepthT` 0.5, so he shows up after Wren and Bea. Counter-Attack through his own gentler copy, `SCO/Modifiers/CounterAttack_Blacksmith.asset` (2 bursts instead of the Cultist's 3, 0.35 notes per beat instead of 0.5). HP 250, markerDifficulty 0.3. Song is a stand-in: `crash_runner` (the Zealot's), bpmModifier 0.8. Not played yet.

![[blacksmith-concept-32-big.png]]
![[blacksmith-concept-dalle.png]]

## The Town Crier (November 30)

The village elite. Loud, self-important and theatrical. Dark tricorn hat with a gold edge, a big curled red-brown mustache, a slate long coat with one gold front edge over a red-brown vest, dark boots, a gold hand bell raised high with a small green ribbon. Musical identity: call and response, he rings and shouts a phrase and you answer it, which teaches watching the enemy side. This needs a new modifier, so the mechanic gets worked out before he is built. 32x32, Candle8 colors only. Name still open (ideas: Kees, Gerrit, Willem).

- **Concept (chosen):** `towncrier-concept-32.png`, the simplified DALL-E concept shrunk to 32x32 the painterly way (86% of Wren's scale), with only the face redrawn and blended (angry brows, eyes, curled mustache, shouting mouth).
- **Lesson:** the first concept had too many small details (scroll, buttons, sash, cravat) and turned busy at 32x32. Fewer, bigger color areas and one prop work much better.
- **Not wanted:** a clean, hand-redrawn version of the whole sprite. Keep the painterly look and correct only specific parts.
- **Plan:** Yesse makes the final version in Aseprite, like the other three.

![[towncrier-concept-32-big.png]]
![[towncrier-concept-dalle.png]]

## The Mayor (November 30)

The village boss: the Miller and the Mayor combined. He rules the village and owns the windmill. Smug and proud, a ruler who likes to show off. Dark top hat with a gold band, pale sideburns, a red-brown robe with a cream fur collar, cream cuffs and a gold front edge, a slate vest, a gold chain of office with a teal medallion, dark trousers and boots, and a staff topped with a small gold windmill and a green ribbon. Musical identity (from the Miller idea): in phase 2 the windmill and the song speed up. 48x48, Candle8 colors only. Name still open.

- **Concept (chosen):** `mayor-concept-48.png`, the DALL-E concept shrunk to 48x48 the painterly way (36x48 drawn), with only the head touched up:
  - The hat is `#42333c` instead of brown, so it no longer blends into the robe, with a few `#5c668a` pixels on its right edge for the sun. The gold band stays.
  - The right eye is dark so both eyes show, the left brow is two pixels wide, and the mouth is darker with a small smirk.
- **Under the mouth:** this concept keeps the gold line from the shrink. It can read as a stalk of wheat in his mouth, so check it in the final version.
- **Not wanted:** a redrawn face. The redrawn one looked weird; the face from the shrink is better.
- **Why 48x48:** room for detail and the authority of a ruler, like `HighPriest.png`.
- **Plan:** Yesse makes the final version in Aseprite, like the others.

![[mayor-concept-48-big.png]]
![[mayor-concept-dalle.png]]

## Ask real testers

1. Describe the first area in three words.
2. In the first fight, did you notice you couldn't lose? How did that feel?
3. At which fight did it start feeling hard?
4. Which side of the screen was yours?
5. Did anything behind the arrows make them harder to read?
6. Did you find the shop?

## Scope check

This is content, so it moves toward a content-complete v1.0. It is a full area of art and music (tileset, enemies, boss, songs). The next tasks in Current Status (self-playtest, then external testers) still come first.
