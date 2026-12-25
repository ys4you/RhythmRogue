# (C) New Area - Archive

> Worked out with Yesse on December 20, 2026: concept, palette and a battle background reference made with DALL-E. In the game since December 23 as the third area, with stand-ins for what doesn't exist yet (see In Unity below). The three regulars (Clerk, Binder, Copyist) have concepts picked, the Clerk and the Binder have sprites, and the hall background is done as a layered file (December 22).

![[Archive Hall Reference v1.png]]

## Role

The last area before the glitch ([[00 Ideas/(C) Run Structure and Area Alternatives]]). The world inside the machine can't forget, and the Archive is where it keeps what doesn't belong: leftovers from the player's own runs. The glitch can assemble itself from this collection when it breaks out ([[00 Ideas/(C) Glitch Final Boss]]).

## The idea

- **A huge library by day.** Agreed: day, not night (Yesse's preference; 8 colours handle it fine as long as the light comes in as sunbeams into a shaded hall, not an evenly lit room).
- **An endless hall.** Agreed over a big open room: one-point perspective, the far end dissolves into hazy light with no back wall. It reads as "this never ends", the vanishing point sits in the middle strip between the two arrow groups, and repeating bays give depth with few colours.
- **The archivists catalogue strange objects** that keep turning up. The objects are leftovers from the player's runs. The archivists are wrong about what they are (relics of a lost age, omens); only the player knows. Example labels (proposal):
  - "Wind-wheel sail. Origin unknown. Possibly ceremonial."
  - "Scroll of an unknown decree. The ink is still wet."
  - "Wide-brimmed hat. Owner not found." (from a run you lost)
- **Exhibits are a separate sprite layer in Unity,** not part of the background, because they change per run. v1: only objects from areas visited this run (no save data). Later: objects from past runs (needs save data).

## Palette

Agreed: a cut of [Hidden Library](https://lospec.com/palette-list/hidden-library) by Pixel Hoo (14 colours) down to 8.

![[Archive Palette.png]]

| Hex | Role | From Hidden Library |
|---|---|---|
| `#314743` | outlines, deepest shade | kept |
| `#6c2c20` | book red, leather | nudged from `#582d27` |
| `#974133` | wood | kept |
| `#668a79` | cool shade | nudged from `#65856d` |
| `#dc7b59` | lit wood | nudged from `#d67654` |
| `#adca9a` | light on green | kept |
| `#ffb379` | sunlit walls | kept |
| `#ffe6a9` | sunbeams, paper | kept |

- **Rule (Yesse):** an area palette must not be the same as, or close to, any palette already in the game (Candle8, the Sanctum's "not a Bauhaus, a Bauhome", DMG4EVR).
- **Why the cut:** Hidden Library's violet darks and dark brown (`#582d27`) are practically the Sanctum's darks, its dusty red and mint white sit on the village's brick and cream, its sage is next to DMG4EVR's green, and its white is the Sanctum's off-white. Those were dropped or nudged. Yesse wanted `#582d27` for books; `#6c2c20` is the closest book colour that passes (same hue, a bit richer).
- **Check:** every colour is at least about 13 (CIE Lab distance) from every colour in Candle8, the Sanctum and DMG4EVR. Not checked against the player, who has no palette yet: keep him clear of teal and sage.
- **Runner-up:** [Octoyuu Pretendified 2022](https://lospec.com/palette-list/octoyuu-pretendified-2022) (rose, coral, periwinkle), also passes.
- **Rejected:** Insecta, Rust Gold 8, PurpleMorning8, Deserted (each has a colour too close to an existing palette).

Slot mapping from the Sanctum (proposal, by brightness):

| Sanctum slot | Sanctum | Archive |
|---|---|---|
| BgDeep | `#150c21` | `#314743` |
| BgSurface | `#332232` | `#6c2c20` |
| Shadow | `#5a2d2a` | `#974133` |
| BgLight | `#703c67` | `#668a79` |
| RustOrange | `#b15b35` | `#dc7b59` |
| AmberOrange | `#eaa44a` | `#adca9a` |
| WarmGold | `#f0ce6e` | `#ffb379` |
| OffWhite | `#fcf8f4` | `#ffe6a9` |

- **Grayscale caveat:** two pairs share almost the same brightness: `#314743` / `#6c2c20` and `#adca9a` / `#ffb379`. They only separate by hue. BgDeep/BgSurface and AmberOrange/WarmGold can swap targets.

## Colour theory (researched December 20)

- **Hue shifting:** the warm ramp goes red in the darks to yellow in the lights, the teal ramp goes blue-green to yellow-green. Saturation peaks in the middle of the warm ramp (terracotta). Good.
- **Warm light, cool shadow:** sunlit surfaces in peach, terracotta and cream, shade in teal. Shadows only have to be cooler than the light, not blue.
- **60-30-10:** about 60% warm sunlit colours, 30% cool shade, 10% accents (cream sunbeams, book red).
- **Readability:** keep the strongest contrast in the centre (far end, sunbeams), keep the areas behind the characters calm.
- Claude's code sketches failed these rules (85% warm pixels, no hierarchy, busy shelves behind the characters). Not kept.

## Battle background reference (DALL-E)

`Archive Hall Reference v1.png` is a reference, not final art.

- **Yesse liked:** the rolling ladder (left), the walkway bridge with its arch, the red banner, the carved diamonds on the pillars, the framed map, the reading table with books, ink pot and magnifying glass, the book pile, the step stool.
- **Yesse didn't like:** a hanging clock in the vault (weird), lots of random props (crates, baskets, scrolls, book cart, vase, display cases with objects: reads as AI), a world globe (out of place), a ladder leaning on a bookcase that can't exist there.
- **Lesson:** fill the hall with architecture and books, not props. A few purposeful props at most.
- **Fix by hand:** the top-right corner has a projecting box cornice with books on top at the wrong height for the perspective. Yesse wants the near bookcase to continue to the top instead. DALL-E kept breaking other parts when asked, so this is easier in Aseprite (copy two shelf rows up).
- **Open:** the framed map shows Earth's real continents; an invented land fits better.
- **Process that worked:** one base prompt, then small edits with ChatGPT's select tool on one area at a time. A full-image edit redraws parts that were fine.
- **Beat element:** not in the painting; a separate layer later (like the windmill).

**How the reference was made (DALL-E drafts, all in `06 Attachments`)**

| Image | What changed | Yesse's feedback |
|---|---|---|
| [[Archive Hall Draft 1.png]] | First pass from the base prompt below | Likes the depth and light. Too empty, the hanging clock is weird, too repetitive |
| [[Archive Hall Draft 2.png]] | Edit: work props (reading table, crates, baskets, scrolls, book cart), a walkway bridge, varied bays | Props feel random and read as AI. Liked the ladder, the bridge, the banner, the diamond on the pillars and the map |
| [[Archive Hall Draft 3.png]] | Edit: all loose props removed; architecture repeats in a rhythm (ladder, banner, map) | Liked. The second map in the distance is wrong |
| [[Archive Hall Draft 4.png]] | Second map removed; the reading table and book pile from Draft 2 added back | The bookcase the right ladder leans on can't exist there |
| [[Archive Hall Draft 5.png]] | Right bay rebuilt as a mirror of the left | Remove that ladder, bring back the book pile; a few props are okay, not too many |
| [[Archive Hall Draft 6.png]] | Right ladder removed; book pile, step stool and a globe added | The globe is out of place |
| [[Archive Hall Reference v1.png]] | Globe removed | Picked as the reference. The top-right corner (box cornice) is wrong |
| [[Archive Hall Draft 7.png]] | Corner edit | Went wrong: the ladder came back, the book pile vanished and the near balcony became one tall bookcase. Rejected |
| [[Archive Hall Draft 8.png]] | Balcony continued through the corner | Rejected: Yesse only wanted the corner box gone and the bookcase continued to the top. Keep the reference and fix the corner by hand |

The edit that gave the look Yesse liked (Draft 3):

```
Edit this 16:9 pixel art background of an endless library hall. Keep the one-point perspective, the glowing far end, the barrel vault, the galleries with balustrades, the wooden walkway bridge with its arch, the rolling ladders, the red banner, the framed map, the carved diamond on the pillars, the diagonal sunbeams, the cool teal floor and the colours.
Remove all loose props: the reading table and everything on it, the crates, baskets, paper tags, scrolls, the book cart, the stacks of books on the floor, the vase, and the display cases with the objects inside them. The floor is empty except for light and shadow.
Make the hall feel full through the architecture instead: every shelf is completely filled with books, from the floor up to the gallery and above it. The bays follow a calm repeating rhythm into the distance, alternating between the left and right side: a ladder, then a banner, then a framed map, then a ladder again; they get smaller as they recede. Every pillar has the same carved diamond.
Handcrafted look: fewer, larger shapes, soft light and simplified shadows. Detail only on the books, the bridge and the pillars nearest the camera. No small scattered objects anywhere.
Keep clear, calm floor at about 25% and 75% of the width in the lower third, where two characters will stand. No people. Keep the bottom edge plain floor.
(Style rules as in the base prompt.)
```

Base prompt (first pass, before the edits):

```
Create a 16:9 pixel art game background: the inside of an endless library hall in daytime, seen from the middle of the central aisle in one-point perspective. The hall never ends: no back wall, the far end dissolves into bright, hazy sunlight at the vanishing point in the centre. On both sides, tall dark wooden bookcases in repeating bays framed by carved pillars, with an upper gallery behind a balustrade, smaller, lighter and lower in contrast as they recede. Barrel-vaulted ceiling with cream panels, thin gold ribs and terracotta arches. Daylight from high windows on the left; shafts of sunlight fall diagonally across the aisle, alternating warm sunlit strips and cool shaded strips. Brightest area in the centre; nearest bookcases in cool shade, simple; image darkens toward the left, right and bottom edges. Shadows cool teal-green, sunlit surfaces peach and terracotta, sunbeams pale cream. Clear calm floor at about 25% and 75% of the width in the lower third for two characters. No people. Bottom edge plain floor.
Style rules: NES-style pixel art at 384x216 pixels, upscaled 4x with hard square pixels. No anti-aliasing, no gradients, no blur, no texture noise. Show light and haze with simple dithering. Only these 8 colours: #314743 #6c2c20 #974133 #668a79 #dc7b59 #adca9a #ffb379 #ffe6a9. Dark outlines in #314743. Roughly 60% warm sunlit colours, 30% cool shade, 10% accents.
```

## Battle background (December 22)

- **The hall is locked** to 384x216 and the 8 colours, made from the reference above, with the bookshelves redrawn book by book. Files in `~/Documents/art/RythmRogue`: `Archive Hall.png` and the layered `Archive Hall.aseprite` (groups Hall, Floor, Walls, Props).
- **No palette swap or dimming in fights** (Yesse). The Clerk and the Binder are dark, so they get the enemy spot light: a lit patch behind them, one palette step lighter. The ladder stays.
- **Spot light table for this area:** `#314743` to `#6c2c20`, `#6c2c20` to `#974133`, `#974133` to `#dc7b59`, `#dc7b59` to `#ffb379`, `#ffb379` to `#ffe6a9`, `#668a79` to `#adca9a`, `#adca9a` to `#ffe6a9`. Tested with the enemy's feet at (96, 172).
- **Open:** the framed map still shows Earth, and the books on the table.
- **In Unity since December 23:** `ArchiveBattleBackground`, one static layer, with the table above. Enemy feet at (96, 172), player feet at (288, 172).

## In Unity (December 23)

The run goes village, Sanctum, Archive. The Archive's boss ends the run. Assets are in `SCO/Enemy/Area_Archive`.

| Part | Now | Later |
|---|---|---|
| Map | own map since December 25 (`ArchiveMapTheme`), with the Sanctum's map music at 90 BPM | own map music |
| Regulars and elites | the Clerk and the Binder, Spot Light on, no mechanics yet | the Copyist, own elites |
| Boss | the High Priest as a stand-in, so he's fought twice per run | the Curator |
| Songs | Crash Runner (Clerk) and Neuro-Synth (Binder), borrowed from the Sanctum | own songs |
| Shop and events | the Sanctum's | own shop scene and events |
| Difficulty band | floor 0.30, ceiling 0.60, boss 0.70 (Claude's first guess, not playtested) | tune after a full run |
| Relic icon colours | the slot mapping above | |

Checked in the editor: 200 generated maps, both fights load, and the Sanctum to Archive transition ends on the map. Not played through yet.

## Map (December 25)

- **Look:** a dark red carpet spirals in between low bookshelves to the Great Catalogue, a round tower of tiny drawers where the boss stands. Rings of tall shelves around it fade into the dark. Sunbeams cross the map in the hall's colours, and small archivists with card faces watch from the aisles.
- **Beat:** two drawers slide out of the round wall on every beat and a third on the half beat, with catalogue cards rising inside them. The upper drum turns one column and lands on the beat (16 frames, 4 per beat). Reworked December 25: the first version was too simple, and its flat drawers didn't match the rest (Yesse).
- **The ladder on the tower stands where the carpet ends** (Yesse).
- **Props follow the spiral** (Yesse: flat, front-facing props looked pasted in). Desks, open books, lamps, ladders and banners are drawn along the curve, in the same view and light as the shelves. Keep this rule for anything added later.
- **Files:** `archive-spiral-map.aseprite` (11 layers) and `archive-catalogue-fx.aseprite` (3 layers, tag `Beat`) in `~/Documents/art/RythmRogue`, the PNGs in `Art/Map`. Drawn by Claude in code, from the hall's palette and the shared spiral layout.
- **Checked:** no shelf or prop covers a spot where a node can appear.
- **Open:** cleared nodes still get the shared candle. Its light uses the palette's teal, which looks off on the red carpet. Idea: a "FILED" stamp instead (needs code).

## Enemies

**Direction (Yesse, December 20): hostile.** The Archive is always the area right before the glitch, so its enemies should feel hostile, not friendly like the village.

- **Story:** the archivists see the traveller as one more strange object that walked in ("Origin unknown. Possibly dangerous. Acquire it."). Cold, institutional hostility: they want to catalogue him and put him behind glass. Different from the Sanctum's fanatic hostility.
- **Look:** faceless keepers in long coats, ink-stained hands, catalogue tags and wax seals, library tools as weapons. Dressed in the cool darks (`#314743`, `#6c2c20`) so they read as threats and stand out from the warm hall.
- **Play:** each one takes something from you. High difficulty band (denser charts, faster songs).

### Sprite rules for every Archive enemy (December 20)

- **No detail thinner than 2 pixels at 32x32.** Thin lines (thread, writing, long needles, fingers) vanish or break when shrunk. Add this line to every enemy prompt.
- **32x32 test before picking a concept:** crop the concept to the character, shrink it to 32x32 (box filter), lock it to the 8 colours, view at 10x. It's rough (the hand-drawn sprite will be cleaner) but shows whether the silhouette and the focal point survive.
- **One bright focal point** per enemy, in the cream or pale sage, so the eye knows where to look.
- **Match the existing sprites (December 21):** upright, facing the viewer, big head (about a third of the height), full 32 px height, with the traveller, Wren, Bea and the Blacksmith as the style reference ([[Archive Enemy Style Reference.png]]). Never the cultists. A concept drawn near 32 px on a coarse grid can be sampled per cell with codixel; a detailed concept shrunk down turns to mush.
- **Never use `#ffb379` on an enemy:** it's the hall's sunlit wall colour, so those pixels vanish in the background.
- DALL-E can't place pixels at 32x32 (its "32x32" art is really a much finer grid), so small details get fixed by hand in Aseprite, not with more DALL-E passes.

### The Clerk (regular, concept picked)

![[Archive Clerk Concept v2.png]]

- **Look:** a hunched clerk in a long dark teal coat. His face is hidden behind a paper catalogue card hanging from the brim of his cap. A huge rubber stamp held like a war hammer, ink pad on his belt, a paper tag with a wax seal on his coat. Faceless in a different way from the traveller's hat shadow and the merchant's mask, and a hint that the archivists are catalogued too.
- **Mechanic (proposal):** every miss gets stamped "FILED": that lane's receptor stays covered for the next bar. Lesson: don't let one mistake snowball.
- **Sprite (December 21):** `clerk.aseprite` in `~/Documents/art/RythmRogue` (32x32, Archive palette, one frame). Made with codixel from concept v4 below, not from v2: v2 shrunk to 32x32 came out muddy and was rejected ("super ugly").
- **Why v4:** v1 to v3 were a side-on action pose with a tiny head and lots of small bits, unlike the other sprites. v4 was made in the style of the traveller, Wren, Bea and the Blacksmith (upright, facing the viewer, big head, full 32 px height), with [[Archive Enemy Style Reference.png]] uploaded as reference. The cultists are not a style reference: Yesse wants to redraw them, they lack detail.
- **How the sprite was made:** v4 is drawn on a rough 30 px grid, so it was sampled one colour per cell (grid size and offset picked by colour uniformity) instead of shrunk. Concept tones mapped by hand: outline and dark teal to `#314743`, mid teal to `#668a79`, the light green highlights to `#adca9a` (the lit folds). Then: stamp as a clean block with a `#dc7b59` face, hands `#dc7b59` (DALL-E made them `#ffb379`, the hall's wall colour, so they'd vanish), chest bits pale sage so the card stays the only bright shape, silhouette holes filled. The card keeps the sampled shape (Yesse preferred it), with its text redrawn as two lines that step up to the right with the card's tilt.

![[Archive Clerk Sprite v1.png]]

![[Archive Clerk Concept v4.png]]

v4 prompt (uploaded with the style reference):

```
Create a 32x32 pixel art battle sprite for a 2D rhythm game enemy: "the Clerk", a hostile archive clerk. Match the reference sprites exactly in size, proportions, pose style and level of detail.
Proportions and pose, like the references: facing the viewer, turned slightly to the right, standing upright with feet apart, filling the full 32 pixel height. Big head: the head with its cap takes about a third of the height. Big, readable shapes with the same amount of small texture, folds and highlights as the reference sprites.
Character: a clerk's cap with a short brim, dark teal. His face is a pale cream paper card hanging from the brim, exactly as big as his face, with two short dark lines of writing on it; no eyes and no face. A long dark teal coat with folds, lighter teal on its lit side. In his right hand, held up beside his head, a big rubber stamp: a chunky terracotta block on a short dark handle. Dark boots.
Style rules: exactly 32x32 pixels, upscaled 10x so every pixel is a sharp square block. No anti-aliasing, no gradients, no blur. Dark outline in #314743 like the references. Only these 8 colours: #314743 #6c2c20 #974133 #668a79 #dc7b59 #adca9a #ffb379 #ffe6a9. Plain flat #ffb379 background.
```

- **Earlier base (replaced):** concept v2 (above).
- **Card rule for the 32x32 sprite:** at least 6x7 pixels, straight (not tilted), cream, with two 1-pixel dark lines of "writing", a dark pin pixel above it and a dark gap around it. A tilted card at this size is a 1-pixel step and looks broken; a card of 4x5 makes the two lines read as eyes and a mouth, so he looks like he has a face again.
- **Stamp:** give the stamp a `#dc7b59` face or rim in the sprite; in the 32x32 test it turned into a dark red blob against his arm.
- **Layers (December 22):** `clerk.aseprite` has the same structure as wren, blacksmith and mayor: Body (Leg Left, Leg Right, Torso), Stamp (below the arms, so the fist sits over the handle), Arms (Arm Left, Arm Right), Head (Face, Hat), tag `idle`. A straight cut of the flat sprite: nothing is drawn behind the parts yet. See [[Archive Clerk Layers.png]].
- **Next:** a name, the idle and four sing poses.

32x32 tests, left to right: v1, v2, v3, v2 with the card drawn by hand:

![[Archive Clerk 32px Tests.png]]

Card tests at 32x32: straight 6x7 with two lines and a pin (works), tilted, plain tilted:

![[Archive Clerk Card Tests.png]]

**Concept history**

- **v1** ([[Archive Clerk Concept v1.png]]): first concept. Strong design, but at 32x32 the stamp merged with his arm, the handle was 1 pixel, the legs were thin and the tags vanished. The red ink on his hands could read as blood.
- **v2** (picked): sprite-friendly edit. Bigger stamp with a terracotta rim, gap between stamp and head, card as the biggest pale shape, dark teal-black ink on the hands, one tag, thicker legs. Passed the 32x32 test except the stamp colour.
- **v3** ([[Archive Clerk Concept v3.png]]): tried to make the card read as paper with DALL-E (tilt, two lines, pin). The card got smaller and the lines too thin, so it read worse at 32x32. Rejected; the card is fixed by hand instead.
- Yesse's call on the card: it wouldn't read as a note at 32x32. Option picked: keep the card and make it read as paper (over swapping it for glinting spectacles under the visor, which would look too close to the traveller).

v1 prompt:

```
Create a pixel art character concept for a 2D rhythm game enemy: "the Clerk", a hostile clerk of an endless sunlit library archive.
Character: a thin, hunched man in a long dark teal clerk's coat with a high collar and black sleeve protectors. His face is completely hidden behind a paper catalogue card hanging on a string from the brim of a clerk's visor; the card shows a catalogue number and a few lines of writing; no face or eyes visible. He holds a huge wooden rubber stamp like a war hammer, raised over his shoulder, ready to slam it down; the stamp's face is dark red with ink. Ink-stained hands, an ink pad on his belt, a few paper tags with wax seals pinned to his coat. Pose: leaning forward, threatening, facing right.
Look: hostile and cold, not friendly. A clear silhouette that still reads at 32x32 pixels: the hunched shape, the raised stamp and the pale card on his face read first.
Style rules: NES-style pixel art sprite, drawn at 32x32 pixels and upscaled 8x with hard square pixels. No anti-aliasing, no gradients, no blur. Full body, centred, on a plain flat #ffb379 background. Only these 8 colours: #314743 #6c2c20 #974133 #668a79 #dc7b59 #adca9a #ffb379 #ffe6a9. Dark outlines in #314743. Dress him mostly in the dark teal and dark red so he stands out against a warm background; the card on his face is the brightest spot.
```

v2 edit prompt (uploaded with v1):

```
Edit this character concept so it reads as a 32x32 pixel sprite. Keep the character, the cap with the catalogue card over his face, the coat, the hunched pose and the colours.
Changes: make the rubber stamp head bigger and blockier, with a lighter terracotta rim so it stands out from his arm; make the handle twice as thick. Leave a clear gap of background between the raised stamp and his head, so the two shapes don't merge. Keep the catalogue card on his face as the biggest and brightest pale shape on him. Make his ink-stained hands dark teal-black, not red. Keep only one paper tag. Thicker legs and a wider, steadier stance. No detail thinner than 2 pixels at 32x32 size.
Style rules: NES-style pixel art sprite, drawn at 32x32 pixels and upscaled 8x with hard square pixels. No anti-aliasing, no gradients, no blur. Full body, centred, on a plain flat #ffb379 background. Only these 8 colours: #314743 #6c2c20 #974133 #668a79 #dc7b59 #adca9a #ffb379 #ffe6a9. Dark outlines in #314743.
```

### The Binder (regular, concept picked)

![[Archive Binder Concept v2.png]]

- **Look:** a tall, upright bookbinder in the long dark teal coat with a dark red leather apron. His whole head is wrapped in a red leather book cover, stitched shut down the middle with pale thread. He holds a thick bookbinder's needle like a spear, diagonally across his body, with a short loop of thread to his hand. A spool of thread on his belt, one paper tag. Upright and wide, so he reads differently from the hunched Clerk.
- **Mechanic (proposal):** ties two of your lanes together for a few bars, so notes come as two-lane chords and holds. Lesson: chords and holds. Gives the Scratch relic something to work with.
- **Sprite (December 22):** `binder.aseprite` in `~/Documents/art/RythmRogue`, made with codixel from concept v4, in the village style like the Clerk (v1 and v2 were side-on with a small head).
- **Head:** a closed book: red leather cover facing the viewer, darker corners, a stripe of page edges down its right side (cream and pale sage, because the concept's page lines are thinner than a sprite pixel), stitched shut down the middle with three cream stitches across a teal seam. Yesse asked what the head was; the first box head read as a red box or a fez, not a book.
- **Coat longer than the apron (Yesse):** the apron ends higher, dark trousers show between the coat flaps below it.
- **Cleanup after sampling:** stitches redrawn as three clean bars, holes filled, the needle tip restored (the bump cleanup had clipped it). A flare on the coat's bottom-left corner was tried and reverted (Yesse preferred it without).
- **Open:** Yesse felt the left side of the coat looks too straight; not resolved yet.
- **Layers:** Body (Leg Left, Leg Right, Torso, Apron), Needle and Thread (below the arms, like Wren's Lute), Arms (Arm Left, Arm Right), Head (Book, Stitches), tag `idle`. See [[Archive Binder Layers.png]].

![[Archive Binder Sprite v1.png]]

![[Archive Binder Concept v4.png]]

v3 prompt (village style, uploaded with [[Archive Enemy Style Reference.png]], which now includes the Clerk):

```
Create a 32x32 pixel art battle sprite for a 2D rhythm game enemy: "the Binder", a hostile bookbinder of an archive. Match the reference sprites exactly in size, proportions, pose style and level of detail, and make him look like he belongs with the last one (the Clerk).
Proportions and pose, like the references: facing the viewer, turned slightly to the right, standing upright with feet apart, filling the full 32 pixel height. Big head: the head takes about a third of the height. Big, readable shapes with the same amount of small texture, folds and highlights as the reference sprites.
Character: his whole head is wrapped in a dark red leather book cover, a boxy shape stitched shut down the middle with three thick pale cream stitches; no face and no eyes. A long dark teal coat with folds, lighter teal on its lit side, and a dark red leather apron over it. He holds a thick pale cream bookbinder's needle like a spear, diagonally across his body, pointing forward, with a short thick loop of thread to his hand. Dark brown leather gloves and dark boots.
Style rules: exactly 32x32 pixels, upscaled 10x so every pixel is a sharp square block. No anti-aliasing, no gradients, no blur. Dark outline in #314743 like the references. Only these 8 colours: #314743 #6c2c20 #974133 #668a79 #dc7b59 #adca9a #ffb379 #ffe6a9, but never use #ffb379 on the character itself, only for the background. Plain flat #ffb379 background.
```

v4 edit prompt (uploaded with v3, [[Archive Binder Concept v3.png]]):

```
Edit this 32x32 pixel art sprite. Keep everything exactly as it is (the pose, the coat, the needle, the thread loop, the boots, the colours), except two changes:
1. His head becomes a closed book: a red leather book standing upright, turned slightly to the right. The front cover faces the viewer, with darker leather corners. Down the right side of the book, a stripe of pale cream page edges with thin dark lines, like the pages of a closed book. The cover is stitched shut down its middle with three thick pale cream stitches. No face and no eyes. Keep the head the same size.
2. The red apron ends higher, so the teal coat hangs clearly longer than the apron, with dark trousers showing between the coat flaps below the apron.
(Style rules as in v3.)
```

- **Earlier base (replaced):** concept v2 (above).
- **Fix by hand in the sprite:** a 1-pixel dark gap between the head and the collar (in the 32x32 test the head blends into the coat), and the stitches as three clear cream pixels.
- **Next:** a name, the idle and four sing poses.

32x32 tests, left to right: v1, v2:

![[Archive Binder 32px Tests.png]]

**Concept history**

- **v1** ([[Archive Binder Concept v1.png]]): first concept. Yesse worried it would look bad at 32x32, and the test agreed: the long thin needle became a broken 1-pixel line and forced the body smaller, the loose thread loops vanished, the box head merged with the collar, and there was no bright focal point.
- **v2** (picked): sprite-friendly edit. Bigger, lighter head with thick cream stitches, a shorter and thicker pale needle held across the body, the loose thread removed, one tag, a wider stance. Passed the 32x32 test except the neck gap and the stitches.
- Codixel was discussed for the sprite step: it pixelates a reference, so it can't add thickness the concept doesn't have. Fix the concept first, then it could be tried for the sprite and the sing poses. Not run yet.

v1 prompt (uploaded with the Clerk v1 concept as a style reference):

```
Create a pixel art character concept for a 2D rhythm game enemy: "the Binder", a hostile bookbinder of an endless sunlit library archive. Same family and style as the reference image (the Clerk).
Character: a tall, thin, upright figure in a long dark teal coat with a dark red leather apron over it, and paper tags with wax seals pinned to the coat. His whole head is wrapped in a dark red leather book cover, stitched shut down the middle with thick pale thread; no face or eyes visible. He holds a huge curved bookbinder's needle like a spear, longer than he is tall, with a long pale thread trailing from its eye and looping around his other arm like a rope. A spool of thread on his belt. Pose: standing tall, needle held ready to strike, facing right.
Look: hostile and cold, not friendly. A clear silhouette that still reads at 32x32 pixels: the tall straight body, the long needle and the stitched head read first.
Style rules: NES-style pixel art sprite, drawn at 32x32 pixels and upscaled 8x with hard square pixels. No anti-aliasing, no gradients, no blur. Full body, centred, on a plain flat #ffb379 background. Only these 8 colours: #314743 #6c2c20 #974133 #668a79 #dc7b59 #adca9a #ffb379 #ffe6a9. Dark outlines in #314743. Mostly dark teal and dark red so he stands out against a warm background; the thread is the brightest part.
```

v2 edit prompt (uploaded with v1):

```
Edit this character concept so it reads as a 32x32 pixel sprite. Keep the character, the stitched book-cover head, the coat, the apron and the colours.
Changes: make the stitched head bigger and a lighter red, with a clear dark gap between it and the collar; draw the stitches as three thick pale cream marks. Make the needle shorter (about as long as he is tall) and twice as thick, pale cream, held diagonally across his body and pointing forward; it must not stick far out of the frame. Remove the loose thread loops; keep only a short, thick loop of thread from the needle's eye to his hand. Keep only one paper tag. Give him a wider stance, so the body isn't a thin pole. No detail thinner than 2 pixels at 32x32 size.
Style rules: NES-style pixel art sprite, drawn at 32x32 pixels and upscaled 8x with hard square pixels. No anti-aliasing, no gradients, no blur. Full body, centred, on a plain flat #ffb379 background. Only these 8 colours: #314743 #6c2c20 #974133 #668a79 #dc7b59 #adca9a #ffb379 #ffe6a9. Dark outlines in #314743.
```

### The Copyist (regular, concept picked)

![[Archive Copyist Concept v1.png]]

- **Look:** small, low and crouched in a long dark teal coat that drags on the floor, one tag with a wax seal. His face is a big sheet of paper tied around his head, with a drawing of someone else's face on it. A thick quill held like a dagger with a drop of ink, an inkwell on his belt. Low and wide, so he reads differently from the hunched Clerk and the upright Binder.
- **Mechanic (proposal):** a forger: he sings your last phrase back at you, and on your answer your notes fade out halfway down. Lesson: playing from memory. Reuses the archived Vanish modifier.
- **Base for the sprite:** concept v1 (above). Best silhouette of the three at 32x32; the paper face is a strong focal point.
- **Fix by hand in the sprite:** DALL-E drew a bowler hat with a curly moustache (goofy, not hostile, and not the traveller), and at 32x32 it becomes a dark blob with two dots that reads as a plain face. Instead, draw the traveller's own 32x32 head (his hat and eyes) on the paper in ink colours: a literal copy of the player's sprite. Drop the moustache curls.
- **Watch:** the copy must not make him look so much like the traveller that players mix them up.
- **Next:** the 32x32 sprite in Aseprite (after the traveller's sprite exists, since the paper copies it), a name, the idle and four sing poses.

32x32 test of the roster so far, left to right: Clerk v2, Binder v2, Copyist v1:

![[Archive Roster 32px Test.png]]

v1 prompt (uploaded with the Clerk v1 concept as a style reference):

```
Create a pixel art character concept for a 2D rhythm game enemy: "the Copyist", a hostile forger of an endless sunlit library archive. Same family and style as the reference image (the Clerk).
Character: a small, crouched, wiry figure in a long dark teal coat that drags on the floor, with one paper tag with a wax seal pinned to it. His face is covered by a big flat sheet of paper tied around his head; on the paper is a crude, bold ink drawing of a different face: a big round-crowned hat with the brim curled up on both sides, and two dot eyes. He holds a thick quill like a dagger, with a big drop of ink at its tip. Dark ink-stained gloves. An inkwell hangs from his belt. Pose: low and crouched, quill raised, about to lunge, facing right.
Look: hostile, sneaky and unsettling, not friendly. A clear silhouette that reads at 32x32 pixels: the low crouch, the quill and the big pale paper face read first. No detail thinner than 2 pixels at 32x32 size.
Style rules: NES-style pixel art sprite, drawn at 32x32 pixels and upscaled 8x with hard square pixels. No anti-aliasing, no gradients, no blur. Full body, centred, on a plain flat #ffb379 background. Only these 8 colours: #314743 #6c2c20 #974133 #668a79 #dc7b59 #adca9a #ffb379 #ffe6a9. Dark outlines in #314743. Mostly dark teal so he stands out against a warm background; the paper face is the brightest spot.
```

### Rest of the roster (proposal, not picked yet)

- **The Collector** (elite): confiscates your strongest relic at the start of the fight and puts it in a glass case beside him. One full phrase without a miss breaks the glass and gives it back.
- **The Shutter Keeper** (elite): closes the shutters; the highway goes dark except for the sunbeam strips, and notes only show in the light.
- **The Curator** (boss, 48x48): "Another one. Origin unknown." Boss meter Noise: your hits make noise, and at each threshold he shushes you and the music cuts for 2 bars (arrows and a soft tick only). Big moment "Closing time": at low HP the music stops and you play the last section from memory. When he falls, the glass cases crack and the glitch breaks out.

## Other notes

- **Music:** chamber music, harpsichord or music box. Not HydroGene's "Ancient Library": that's already the merchant's shop theme.
- **Merchant disguise (proposal):** a visiting scholar, same backpack and mask.

## Area checklist

- [x] Vibe in one line: a sunlit library that never ends, keeping things nobody can explain
- [x] Where it sits: last area before the glitch
- [ ] Player panel on the idea
- [ ] Scope check
- [x] Palette picked and checked against the other palettes
- [ ] Enemies
- [ ] Music
- [x] Map (December 25)
- [x] Battle background (in Unity December 23, not tested in a full fight yet)
