# (C) New Area - Village

> Worked out with Yesse on November 30, 2026, through brainstorming, player panel checks and mockups. Being built since December 7: the village is the start area of every run, with its map, battle background, Wren the Busker, Bea the Baker, the Blacksmith and the Mayor as its boss. The rest of the roster isn't in yet (see Enemy roster). Not played in full runs yet.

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

## Shop scene animation (December 15)

`VillageShopTheme` has three animated layers in `Art/Shop/Village`, drawn over the back and behind the merchant and the front:

| Layer | Mode | Frames | Crop | topLeft |
|---|---|---|---|---|
| Sails | Beat Loop, 1 beat per frame | 3 (45°, 75°, 105°) | 48x48 | 324, 18 |
| Lantern | Time Loop, 0.05 s | 160 (8 s), reusing 14 PNGs | 36x62 | 296, 48 |
| Leaves | Time Loop, 0.2 s | 20 (4 s) | 92x44 | 60, 0 |

- **Sails:** turn 30° counter-clockwise on every beat, like the battle windmill, so a quarter turn per 3/4 bar of Ancient Library (its 102-beat loop divides by 3). All three frames come from one sail shape, with the sun and sky filled in behind. The sails are plain brick now, so the few terra specks of the old sails are gone. The windmill is the only thing on the beat.
- **Lantern:** swings in the wind as one pendulum with its chain, turning about the hook. Centre of mass about 36 px below the hook (chain counted), period 1.18 s, light damping. The gust that rustles the leaves pushes it: per 8 s a strong one (3° right, 2° back, then it settles) and a weak one (2° right, 1° back). Tilts from -2° to +3° in 1° steps (RotSprite-style rotation, at most 1° per 0.05 s); files are `village-shop-lantern-<tilt>-<light>` (l2 to r3; dim, mid, bright). The flicker is baked into the same frames (glass core 1 px smaller or bigger, a short glow on the left edge when bright) and repeats every 8 s. The background behind the lantern is filled in, so no hole shows at any tilt. Its lowest point stays 12 px above the LEAVE sign.
- **Leaves:** the 17 top leaf clumps right of x 64 rustle on Slynyrd's loop (up and right 1 px, down 1 px, back) in a wave from left to right every 4 s. The clumps next to the Beats counter stay still. Leaves and lantern run on the same Time Loop clock, so they stay in step.
- **Front:** the lantern and the moving leaf clumps are cut out of `village-shop-front.png`. `Village Shop.aseprite` still has them in its front layer, so a re-export brings them back unless they are left out.
- **Skipped:** the lit windows (next to the LEAVE sign), chimney smoke (the houses have no chimneys), the bottom leaves (next to the goods and the info panel) and the clouds (shops have no Scroll).
- Not seen in Unity yet.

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

**In the game today (December 10):** Wren, Bea and the Blacksmith, in `BasicEnemies_Village`, and the Mayor as the village boss in `BossEnemies_Village`. The village's elite pool is still a Sanctum one, so village elites are Sanctum enemies. The Town Crier, the Mayor's tempo change and the can't-lose rule aren't built.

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
- **In the game (December 10):** sprite `Art/Enemies/mayor.png` (the concept unchanged; source `mayor.aseprite`, split into layers: Body with Leg Left, Leg Right, Robe, Vest, Chain; Staff; Arms; Head with Face, Hair, Hat), EnemyData `SCO/Enemy/Enemies_data/Mayor.asset`, the only entry in the new `BossEnemies_Village`, which `Area_Village` now uses for its boss. Name is a placeholder ("The Mayor"). Phase 2 is plain Last Stand through his own copy, `SCO/Modifiers/LastStand_Mayor.asset` (same values as the High Priest's, announce text "He refuses to step down"); the windmill speed-up isn't built. Chart leans on the three village lessons: `pulse`, `hold` and `pair` (x1.5 each). HP and difficulty come from the Area (`bossHP` 560, `bossDifficulty` 0.4). Song is a stand-in: `obsidian_overdrive` (the High Priest's), bpmModifier 0.8. Not played yet. The gold line under his mouth is still in.

![[mayor-concept-48-big.png]]
![[mayor-concept-dalle.png]]

## Music (December 10)

Looking for real songs to replace the synthwave stand-ins and the shamanic map track.

### Sources

| Pack | Price | License | Notes |
|---|---|---|---|
| HydroGene, *High Quality 16-bit RPG Music* (28 tracks) | Free | CC0 | Intro, loop and full files in mp3, ogg and wav, plus MIDI files with the exact tempo, key and every note. Downloaded to `~/Downloads` on the Linux laptop |
| xDeviruchi, *16-bit Fantasy & Adventure* (22 tracks) | Free | No redistribution, resale, OST release or AI training; credit optional | Full-length songs (2 to 4 min), no MIDI. Mind the public repo |
| xDeviruchi, *16-bit Fantasy: Battles* (10 tracks) | $3 (40% off $5) | Same as above | Dramatic JRPG battle themes; more Sanctum or later bosses than village. Yesse might buy it |
| xDeviruchi, *8-bit Fantasy & Adventure* (10 tracks) | Free | CC BY-SA 4.0 | NES style fits the art, but Creative Commons counts music synced to moving images as an adaptation, so ShareAlike could reach the whole game. Skipped |

**xDeviruchi license, read December 10** (`DOCUMENTATION & LICENSE.pdf`, in `~/Downloads`):
- **Allowed:** commercial games sold on Steam or itch.io, trailers, live streams, videos and social posts, as long as the music isn't sold, distributed or accessed separately from the game. Looping, trimming, fades and syncing to visuals are allowed.
- **Credit is required** wherever credits exist: "Music by Marllon Silva (xDeviruchi)", plus a link to his YouTube channel when possible. (The itch.io TL;DR calls it optional; the license wins.)
- **Not allowed:** redistributing or uploading the files (so not in a public repo), any OST release, including a game soundtrack on Steam, and claiming authorship.
- **AI and algorithms:** no use for training, testing or "feeding" any AI, machine learning, neural network or algorithmic model. Claude doesn't analyze these files; whether the beat analyzer counts is unclear, so ask the composer (music.emsmarllon@gmail.com) before running it.
- **Loops:** "Loopable + oneshot" files carry LOOPSTART and LOOPLENGTH tags, and there are separate intro and loop files. Tales of Firelight Town: loop starts at 2.675 s, loop length 71.287 s. The "loop2x + 10s fadeout" mp3 (2:34) is one play-through.

Listen: [16-bit Fantasy & Adventure](https://xdeviruchi.bandcamp.com/album/16-bit-fantasy-adventure), [16-bit Fantasy: Battles](https://xdeviruchi.bandcamp.com/album/16-bit-fantasy-battles), [HydroGene pack](https://hydrogene.itch.io/high-quality-16-bit-music).

### Map music (decided)

- **Village map:** "Peaceful Village" (HydroGene). **Sanctum map:** "Holy Sanctuary" (HydroGene). Per area through `MapTheme.music`; the map pulses at 101 and 90 BPM, read from the MIDI files. See the Decision Log.
- **Yesse's listening notes, HydroGene:** Lively City feels like a menu, or a Pokemon village you walk around. Peaceful Village is also a Pokemon village, better for a map, though it could pass as a shop theme. Long Journey is exploring but hyped. Spirit Forest is exploring and more of a map track (keep it in mind for the dream area). Wood Forest Town is wistful, shop vibes. Unknown Island works as a map: its opening gives a sense of the unknown, ready to explore. Holy Sanctuary fits the Sanctum.
- **Yesse's listening notes, xDeviruchi:** Definitely Our Town is also nice for a map. Tales of Firelight Town is too hyped for a map. Where The Winds Roam sounds like a cutscene or someone's house. The Journey is too hyped and fast for a map, more a travel cutscene. Shop is too much shop music.

### Battle music (in progress)

- **Rules** (from The idea): folk and acoustic, mid tempo, steady 4/4, clear kick.
- **HydroGene shortlist** from the MIDI files, all 98 to 105 BPM so the ramp comes from how busy a song is: Wren "Goofy Monster", Bea "Lively City" (the most long notes, for her holds), the Blacksmith "Dwarven Mine", the Mayor "Battle Theme III", the Town Crier "Military Base". These are 32 to 85 s loops, so a fight repeats them; Goofy Monster (32 s) is too short for Wren.
- **Wren (decided December 10): Tales of Firelight Town** (xDeviruchi). **In the game:** `Resources/Audio/Songs/Tales of Firelight Town.ogg`, played once (1:14, no looping in a fight, 2 s fade at the end), beat map `Data/BeatMaps/tales_of_firelight_town_beatmap.asset` at 134.665 BPM. The BPM Finder read 134.7; the composer's loop points confirm it: the loop (71.287 s) is exactly 160 beats and the intro 6 beats at 134.665, while 135 would drift about 0.4 beat by the end, `chartInstrument` Melody (Yesse wants Wren to follow the foreground, the part that pops out most). Yesse ran the generator himself; Claude doesn't analyze xDeviruchi audio. Yesse checked the beat: easy to follow, and the layers give a clear foreground and background, so held notes can sit in the background while the taps follow the foreground. Earlier notes: "it screams friendly musician at a square of a village". Battle 1 (2:25): he loves the song, but it's a little too fast for Wren. The Journey: Wren has an instrument as his prop, and his instrument doesn't come back in this song.
- **Decisive Battle 1** (xDeviruchi, 3:45): Yesse is super into it; not placed yet (a Mayor candidate).
- **Bea (decided December 10): Port Town** (xDeviruchi). Played once: `Resources/Audio/Songs/Port Town.ogg`, 1:19 (intro plus one pass, 2 s fade). 112.5 BPM: the BPM Finder read 112.5, and the loop (76.8 s) is exactly 144 beats (36 bars) with a one-bar intro. Beat map `Data/BeatMaps/port_town_beatmap.asset` (148 beats), `chartInstrument` Melody, for her holds. Yesse's notes on the other candidates: Lively City is too short; Shop sounds fun to play but doesn't resonate; Definitely Our Town seems fair for a first area but doesn't resonate; The Journey and Battle 1 are too fast, and Battle 1 is cheerful but has a rivalry feel, not friendly-baker. Port Town was the one that was "also possible". Other village packs to try later: ElvGames 16-BIT Village Music, Bit By Bit Sound 16-Bit Village Game Music Pack, Clement Panchout Retro RPG Town and Village Themes, Bit By Bit Sound 16-Bit Starter Pack (licenses not checked).
- **The Blacksmith (decided December 10): Battle 1** (xDeviruchi). Played once: `Resources/Audio/Songs/Battle 1.ogg`, 1:13 (10.76 s intro plus one 62.608 s loop, 2 s fade). Too fast for Wren and too rival-like for Bea, which is right for the first enemy who fights back. 92 BPM (BPM Finder site read 92; `Tools/bpm_finder.py` confirmed it: best grid fit, loop exactly 24 bars, first beat at 0.03 s; the loop starts half a beat early as a pickup, 122.67 fit much worse, 184 is the same grid doubled). Beat map `Data/BeatMaps/battle_1_beatmap.asset` (112.5 beats), `chartInstrument` Drums for his hammer-blow downbeats, except the intro (beats 0 to 16.5, the 10.76 s before the loop), which follows Melody (Yesse's call) through the new `EnemyData.instrumentRanges`. Yesse: it's a hard song, so the Blacksmith should be a hard fight. **Made hard as hell (December 10, Yesse's call):** `difficultyFlavor` +0.3 (the maximum), `bpmModifier` 1.0 (was 0.8), and his Counter-Attack copy at the Cultist's full strength (3 bursts, 0.5 notes per beat; was 2 and 0.35). Risk noted: the village exists because June testers hit a wall at enemy 2, so watch whether he becomes a wall in the starter area (he only appears from halfway, `minDepthT` 0.5).
- **The Mayor (decided December 10): Decisive Battle 1 - Don't Be Afraid** (xDeviruchi). Played once: `Resources/Audio/Songs/Decisive Battle 1.ogg`, 1:48 (0.167 s intro plus one 107.502 s loop, 2 s fade), the longest village song, as fits the boss. Yesse is super into it. 72 BPM with the first beat at 0.706 s (`bpm_finder`: 72 fits at 3.00, everything else, 96 included, about 1.2 to 1.7; the loop is 43 bars only with 3 beats per bar, so the song may be in 3/4, which only affects phrasing). Beat map `Data/BeatMaps/decisive_battle_1_beatmap.asset` with `audioOffsetSeconds` 0.706 (new generator `--offset`); if the first notes land half a beat off in play, regenerate with `--offset 0.289`. `chartInstrument` All. **Made really hard (Yesse's call, final boss of the area):** `difficultyFlavor` +0.3 on the village `bossDifficulty` 0.4, so chart difficulty 0.7 (the Blacksmith is 0.5 to 0.62), `bpmModifier` 1.0, Last Stand unchanged (revive at 30% HP, phase two +0.2 difficulty). Watch: that's above the Sanctum's boss (0.52), which comes after, so the Sanctum likely needs a bump too. **Still too easy (Yesse's first try, December 10)**, he expected way more spam and holds while hitting other notes. Cause: at 72 BPM the densest patterns in the library were about 2.5 notes per beat, so the chart topped out near 3 notes per second whatever the difficulty. Fix: 7 new patterns at 4 to 5.75 notes per beat (tier 9: Sixteenth Stream, Sixteenth Trill, Anchor Hold; tier 10: Hold Swap, Twin Holds, Jumpstream, Hold Jumps), the village `bossDifficulty` raised to 0.6 so the Mayor charts at 0.9 (tier 9) and his Last Stand at 1.0 (tier 10), and his pattern bias set to anchor x2, hold, stream16 and jumpstream x1.5. No other enemy reaches tier 9 today. Considered: The Mighty Kingdom (regal but short), Battle Theme III (HydroGene). Decisive Battle 2 - The Calamity and Final Battle - For Love are kept in mind for the Sanctum and the High Priest.
- **Still open:** the Town Crier.
- **Rule from Yesse:** battle songs don't loop; a fight is one song. If the song ends and you're alive, it's a draw. Today the code counts that as a loss (`BattleManager.OnSongEnded`); what a draw does is still open.
- **Parked (December 10): every foreground note.** Yesse wants Wren's chart to hit every foreground note. The generator can't: its Melody stem mixes lead, chords and pads (real instrument separation needs a neural network, which the xDeviruchi license forbids), and `PatternAssembler` places authored rhythm fragments by bar density rather than one note per onset. The way to get it is a hand-made chart: a tap-along recorder in Unity plus an Authored Chart field on `EnemyData` (the legacy JSON chart loader already exists). Yesse keeps the Melody chart for now and will improve the beat map generation later.
- **Watch:** at 1:14 Wren's song is much shorter than the others (2 to 4 min), so his HP has to fit about a minute or most fights end in a draw.
- **Watch out:** Bea is the fight that teaches holds. If Wren's chart already uses the background for holds, the ramp loses a step; keep Wren to taps (his `chartInstrument`) or only a few easy holds.
- **Idea:** a MIDI to `SongBeatMap` converter for the HydroGene songs, so charts follow the real notes (markers tagged Drums, Bass or Melody, holds from long notes, direction from pitch). xDeviruchi songs have no MIDI and go through the audio-analysis pipeline.

## Player panel (December 10): Wren's song

Options: Tales of Firelight Town, Battle 1, The Journey (xDeviruchi); Goofy Monster, Lively City (HydroGene). Song descriptions came from Yesse's listening notes and the HydroGene MIDI files; the panel can't hear them.

| Persona | Pick | Reaction | Notices it? | Playing on |
|---|---|---|---|---|
| Mika, the FNF fan | Tales of Firelight Town, Battle 1 close second | Like | Yes | No change |
| Sam, the Spire veteran | Whatever is shortest | Meh | Only if told | No change |
| Jordan, the rhythm purist | Goofy Monster or Lively City, unless Tales has a clear kick | Meh | Yes | Less likely if the opener's beat is mushy |
| Lee, the casual Steam buyer | Tales of Firelight Town | Love | Yes | More likely |
| Rae, the streamer | Tales of Firelight Town | Like, with a caveat | Yes | No change |

- **Who it's for:** Lee and Mika clearly, Rae with a caveat. Jordan only if the beat is clear.
- **Biggest risk:** Wren opens every run, so his song is the most-heard song in the game and the fight where timing gets learned (and later calibrated). A soft groove wears thin or teaches bad timing.
- **Smallest version:** Tales of Firelight Town, one play-through per fight, charted with the audio-analysis pipeline. Check the kick in the first bars before charting.
- **Scope check:** content toward v1.0, cheap.
- **Verdict:** Build Tales of Firelight Town, after the beat check. Battle 1 can go to a later village fight.
- **Real players:** Playtester 1 (June) said each enemy's music has its own quirks, so a song that fits Wren's character is worth it.
- **Ask real testers:** After three runs, are you tired of the first song? Did the first fight feel in time with the music? Does Wren come across as a musician?

## Ask real testers

1. Describe the first area in three words.
2. In the first fight, did you notice you couldn't lose? How did that feel?
3. At which fight did it start feeling hard?
4. Which side of the screen was yours?
5. Did anything behind the arrows make them harder to read?
6. Did you find the shop?

## Scope check

This is content, so it moves toward a content-complete v1.0. It is a full area of art and music (tileset, enemies, boss, songs). The next tasks in Current Status (self-playtest, then external testers) still come first.

## Player panel (December 10): village events

**Found while checking:** there was one shared `DefaultEventPool` of dark Sanctum events, and `EventScreen` always picked from it. So a village event node rolled a cultist event, which breaks "stands on its own". `EventPool.PickOne` also doesn't skip events already seen this run, so a small pool can repeat.

**In the game (December 10):** `Area` has an `events` field. `EventScreen` picks from the current area's pool and falls back to its own `_eventPool`. `Area_Village` uses the new `VillageEventPool` (`SCO/Events/Village/`) with the 4 events below (Bea's Fresh Loaves, The Wishing Well, Wren's Street Jam, The Lost Dog), all unlocked, title in WarmGold like most events. `Area_Sanctum` points at `DefaultEventPool`. The Event Builder now shows one "In <pool>" toggle per pool and only warns when an event is in no pool; new events still go into `DefaultEventPool` first. The dev console's unlock list reads every pool. Not played yet.

- **`DefaultEventPool` holds only 3 events** (Coin-Eater, Mirror Pool, Hollow Choir), and has since June 1. The other 5 (Gambler's Skull, Quiet Spring, Starving Altar, Tithe Bell, Wandering Debtor) were added June 3 but never put in the pool, so they never appear. That includes the Gambler's Skull, the reward of the Wanderer achievement ("Finish 5 different events"). Before the village pool, Wanderer couldn't be earned at all (3 reachable events). Not changed yet; Yesse decides.
- **Paid choices are never blocked:** the cost is clamped to what you have, so a broke player gets the Wishing Well's relic for free (the same holds for the Tithe Bell today). Runs start with 0 Beats.

**Event ideas** (suggested, not decided; all use the existing effect kinds, no new code):

| Event | Choices |
|---|---|
| The Wishing Well (built) | Toss a coin (-25 Beats, +1 random relic) / Fish out the old coins (+35 Beats, -8 HP, you slip) / Walk on |
| Bea's Fresh Loaves (built) | Buy a warm loaf (-15 Beats, heal 30%) / Help her knead (heal 10%) / Walk on |
| The Mayor's Tax Collector (spare, not built) | Pay up (-25 Beats) / Dodge him (-10 HP, you trip over a crate) |
| Wren's Street Jam (built) | Drop a coin in his hat (-10 Beats, heal 15%) / Sing along (+20 Beats, the crowd pays you to stop) / Walk on |
| The Lost Dog (built) | Search the hedges (-10 HP, +1 random relic from the kid) / Wish them luck |

Village rules: small costs, always one safe option, one or two lines of text, and the village's own characters (meet them before you fight them).

| Persona | Reaction | Notices it? | Effect |
|---|---|---|---|
| Mika, the FNF fan | Like | Yes | More likely |
| Sam, the Spire veteran | Like | Yes | No change |
| Jordan, the rhythm purist | Meh | Yes | No change |
| Lee, the casual Steam buyer | Love | Yes | More likely |
| Rae, the streamer | Like | Yes | No change |

- **Who it's for:** Lee and Mika, and Sam if at least one event is a real trade-off. Matches playtester 1 (June 6), the only tester who reached events: "RP for events, more storytelling".
- **Biggest risk:** all-upside events are no choice at all (Sam), and text events are dead time for Jordan and on stream (Rae).
- **Smallest version:** an `EventPool events` field on `Area`; `EventScreen` uses `_runState.CurrentArea.events` and falls back to its own `_eventPool`. `Area_Sanctum` points at `DefaultEventPool`, a new `VillageEventPool` gets 4 events made in the Event Builder. No art.
- **Later (needs code):** Wren's Street Jam as a short no-fail chart that pays by accuracy (the clip moment, and the one event Jordan would care about); no repeat events within a run.
- **Scope check:** content toward v1.0, about one evening. Fixes a tone clash testers would hit in the first area.
- **Verdict:** Build the pool field and 4 text events. Park the jam chart.
- **Ask real testers:** Did any village event make you laugh or stick with you? Did you read the events or click through? Did any event feel like a free gift or a trap?
