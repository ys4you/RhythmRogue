# (C) Player Character

> Status: concept sprite in the game (Dec 10). `Art/Player/player.png` is the base sprite on `PlayerVisual`, posed with the same bob and lean as the enemies in battle. The map uses a smaller 18px version, `Art/Player/player-map.png` (the 32px sprite was twice the size of the houses and node icons). Sing poses and the final Aseprite pass are still to do.

## Why

The game needs a player sprite that works in every area: the village, the Sanctum, and later areas like candyland and a dream area with floating clouds. He has to be readable at 32x32 next to any enemy and any background.

## The idea

- **Vibe:** a mysterious wandering traveller and musician. Calm, quiet, a bit mysterious, not scary. A visitor everywhere, so he fits every area without belonging to one.
- **Inspiration:** the Knight from Hollow Knight, without copying it. Borrowed principles: a hidden face, the head shape carries the silhouette, very few colours. Avoided: a pale horned mask with hollow eyes and a dark cloak together.
- **Humanoid, not necessarily human:** two arms, two legs and a head is what the sing poses need.
- **Outsider look:** the villagers all have big, expressive faces. A player whose face you never see reads as the outsider straight away.

## Current design

- **Hat:** pointed crown with the tip flopping over to the right, gold band above the brim.
- **Face:** hidden in the shadow under the hat. Only two eye pixels show, each 1 pixel wide and 2 tall, drawn by hand.
- **Body:** long traveller's coat, thin scarf wrapped once with one end hanging down, dark boots.
- **Hands:** empty, half-hidden in the coat sleeves.
- **Size:** 32x32 canvas, about 20 pixels wide, full 32 pixels tall. Village style: chunky, about 3 heads tall, soft clustered shading with 2 to 3 shades per material, lit from the top left.
- **Sprite:** concept idle (Dec 1), in the game as `Assets/_Project/Art/Player/player.png` since Dec 10, still needs a hand pass in Aseprite. Saved as `06 Attachments/player-concept-32.svg`, pixel for pixel the 32x32 sprite, so it stays crisp at any size.

![[player-concept-32.svg|256]]

### Considered and dropped

- **Wind-up doll and bell head:** original, but less mysterious than a hidden face.
- **Top hat with lantern:** most unique silhouette, but the hat ate half his height.
- **Curled brim (version 4):** at 32 pixels it looks too much like Wren's straw hat.
- **Saturated blue:** read as purple and was twice as saturated as the villagers.

### Watch out

- **Black mage look:** a pointed blue hat with a dark face and glowing eyes is close to the Final Fantasy black mage. The pastel colours, gold band and floppy tip help. **Checked (Yesse, December 20):** it doesn't read as a black mage.

## Art

- **The player has his own fixed 8-colour palette.** He never recolours per area. This matches the NES, which had separate palettes for sprites and backgrounds.
- **Updated art rule:** every area gets 8 colours, the player gets his own 8, and the lane arrows are the only other exception.
- **Pastel palette:**

| Role | Hex |
|---|---|
| Outer outline, face shadow | `#393245` |
| Blue shadow, lines inside the sprite | `#4f5190` |
| Blue main (hat, coat) | `#5f73bc` |
| Blue highlight | `#7697dd` |
| Gold shadow | `#b77754` |
| Gold main (scarf, hat band) | `#e0b773` |
| Gold highlight | `#ebd696` |
| Eyes | `#e8e4dc` |

- **Outline rule:** the outer silhouette edge always uses `#393245`. Lines inside the sprite use `#4f5190`. That keeps him readable on dark areas without a 9th colour.
- **Why blue:** it's the hue no area owns. Tested against Candle8, Bastille-8, Nyx8, Amphibian8, Entomophobia and FairyRust 8x: the blues stay clearly apart from all of them. The golds are close to Candle8's sand and clay, which is fine since the blue body carries his identity.
- **Why pastel:** it matches the villagers (they average about half the saturation of the first version), keeps the lane arrows the loudest thing on screen, and looks like one game in screenshots.

## Animation ideas

- **Eyes follow the notes:** in each sing pose the eyes look toward that lane.
- **Hat on the beat:** a small bounce or tilt every beat. Tilted down reads as focused, tilted up as cocky.
- **Scarf reacts:** flows out on held notes, drops on a miss.
- **Arms:** swing out of the sleeves per lane while the eyes and hat do the expression.

## Pipeline

1. Generate with DALL-E, attaching the four village sprites as the style reference. Flat `#FF00FF` background.
2. Cut sheets into single sprites before running `pixelify.py`, since it crops to the drawn content.
3. Run `pixelify.py --size 32 --bg FF00FF` with the player palette instead of Candle8.
4. Fix the eyes and the outer outline by hand in Aseprite.
5. Check him in a village screenshot and a Sanctum screenshot.

## Player panel (Dec 1)

Question: pastel or darker colours for the player?

| Persona | Reaction | Notices it? | Playing on |
|---|---|---|---|
| Mika, the FNF fan | Like darker | Yes | No change |
| Sam, the Spire veteran | Meh | Only if told | No change |
| Jordan, the rhythm purist | Like pastel | Yes | Less likely with darker, if it distracts |
| Lee, the casual Steam buyer | Love pastel | Yes | More likely to buy with pastel |
| Rae, the streamer | Like pastel, with a caveat | Yes | No change |

- **Mika:** the hero should have a bit more punch than the townsfolk.
- **Sam:** doesn't care, as long as status effects and intents read cleanly over him.
- **Jordan:** the lane arrows should stay the loudest thing on screen.
- **Lee:** a mismatched character looks like an asset from another game.
- **Rae:** pastels turn to mush after stream compression, so keep a strong dark silhouette edge.

**What the real testers say:** nobody has seen the player sprite yet.

**Summary**
- **Who it's for:** Jordan and Lee clearly, Rae with a caveat.
- **Biggest risk:** a pastel player gets muddy on dark areas and on compressed streams.
- **Smallest version:** pastel palette plus a darker outer silhouette edge.
- **Scope check:** a palette swap on a sprite that's on every screen. Cheap, moves toward v1.0.
- **Verdict:** Pastel, tweak first.

## Ask real testers

1. During a busy song, did you ever lose track of your character?
2. Does the player look like he belongs in the same game as the villagers?
3. What caught your eye first: the arrows or the characters?

## Open questions

- The four sing poses (left, down, up, right) still need designing.
- If candyland happens (only an idea for now), retest the blue against its palette; it will likely be the most saturated.

Answered December 20 (Yesse):
- Black mage look: no.
- Sanctum palette: looks OK.
- The village doesn't know him.
- No name. He's "the Traveller", one of several playable characters planned for later.