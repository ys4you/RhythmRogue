# (C) Brainstorm 2026-12-14: Mayor, Story and Relics

> Late night brainstorm in chat, December 14, 2026. No code changed. "Agreed" means Yesse picked it, "Idea" means discussed but not picked. Decisions are also in [[04 System/(C) Decision Log]].

## Where it started

Yesse's open loose ends before the next playtest:

1. The Mayor has no gimmick that makes him the mayor. He reuses what's already there (plain Last Stand).
2. Rest, event and shop have no real art yet.
3. There should be a reason for the 8-colour rule.
4. Relics that change how you play.

Playtesting waits until Yesse feels the loose ends are closed, then the build goes to all testers.

## 1. The Mayor: approval and decrees

**Agreed: approval + decrees, linked.**

- The Mayor has an **approval** meter next to his HP. Player hits lower it, misses raise it.
- Approval decides **which decrees** he can pass:
  - Low (under 35%): **Curfew**, the last bars speed up slightly
  - Mid: **Tax**, each miss costs gold or block for a while
  - High (over 75%): **No left!**, left notes hurt you for a few bars
- One decree active at a time. He announces it in a quiet part of the song with a scroll and a sound. Each lasts a set number of bars.
- **Finale:** the windmill tempo change is his last decree. How hard it hits depends on his approval at that moment.
- Playing well doesn't just do damage, it takes away his power.

**Looking away from the lanes is on purpose.** Yesse likes the chaos: the player has to plan when to glance at the bar. Keep it manageable:
- Sparse chart sections as safe moments to glance
- The bar moves slowly, never a split-second emergency
- Sound cues at thresholds (crowd cheer, boo)
- Bar placed close to the lanes
- Optional flavour: the crowd or the Mayor's sprite reacts to approval

**Rejected for the Mayor:** fake notes ("empty promises"). They fit the dream area much better as illusions, see below.

**Parked for a later update: Call to the square.** Wren, Bea and the Blacksmith join the fight mid-song. Needs a song with layered stems: each villager's instrument fades in when they join and drops out when beaten (Wren melody runs, Blacksmith heavy percussion hits, Bea hold notes). Yesse can't compose, so this waits for money to commission music. A cheaper version is a song that already builds up, with villagers timed to when instruments enter.

Other Mayor ideas that came up but weren't picked: speech (call and response), paperwork cards, bribe offer.

## 2. Reusable systems this creates

- **Boss meter:** a ScriptableObject on `EnemyData`. Start value, how much a hit, miss or other event moves it, thresholds that trigger effects. One float and a few checks per hit.
  - Mayor: Approval
  - Sanctum boss: Ritual progress (fills over time, your hits slow it, full means a big attack)
  - Candyland: Sugar rush (high means the song speeds up)
  - Dream area: Lucidity (low means more fake notes)
- **Boss rules:** temporary rules that change the fight for a set number of bars. Decrees now, rituals and the like later.
- **Fake notes:** a note modifier (`isFake` flag plus a pop animation). Notes that vanish right before the hit line; pressing them counts as a miss. **Agreed: saved for the dream area.**

## 3. The 8-colour rule

Checked: it isn't an NES hardware limit. The NES showed up to 25 colours on screen (4 background palettes of 3 plus a shared backdrop, 4 sprite palettes of 3), with only 3 to 4 per sprite or 16x16 tile. No console did "8 freely chosen colours per area". The ZX Spectrum had 8 fixed colours.

So the rule is a design choice: **"NES-inspired, with an 8-colour palette per area."** Why it works:
- Each area gets its own identity
- Everything in an area matches
- Faster art decisions
- Makes the Note hits transition possible (colours pulled into the lanes)
- Pays off in the glitch ending

Optional, more NES-accurate rule for later: each sprite uses at most 3 colours plus transparent from the area's 8.

## 4. Setting and story

**What Yesse wants:** a real story and a world the player can get lost in, not just a rhythm game with roguelike elements.

- The traveller is neutral on purpose (made so he fits every area). The areas are the stars.
- Story told **across runs** (like Hades): a little more each run, NPCs that remember you, lore in enemies, events and rest stops.
- Settings rejected as "not feeling it": a plain world like Slay the Spire, a game-inside-a-cartridge, a mixtape, a dream. (December 17: the game now runs on an old arcade machine, see [[00 Ideas/(C) Glitch Final Boss]].)

**Agreed: the final area is a glitch.** Yesse's idea. It reuses the enemies and areas seen in that run, with their palettes scrambled together into a glitch identity. Cheap: palette lookups on existing art. Every run's ending looks a bit different.

**Idea: one thread through every area, each reacting differently.** The cult worships the glitch.
- Village: hasn't noticed, or pretends not to
- Sanctum: worships it
- Candyland: covers it up with sweetness
- Dream area: close to the source

**Idea: the traveller causes it.** Note hits pulls each area's colours into the lanes, so the traveller carries every area's colours with him. At the end they collide. The neutral traveller turns out to be the centre of the story. Not decided.

**Inscryption feel without copying.** Yesse likes the feel. Copy the feeling ("something is wrong and the game is hiding it"), not the tricks (game master at the table, cabin, found footage, deleting files). December 17: changed. The glitch is now a memory leak in an old arcade machine, see [[00 Ideas/(C) Glitch Final Boss]].

**Agreed: use all of these, building toward the glitch area:**

| Foreshadowing | Cost |
|---|---|
| Rare wrong-colour enemies (one colour from an area not seen yet) | Cheap, demo |
| The merchant repeats a line or says "you again?" | Cheap, demo |
| An occasional off note or record skip | Cheap, demo |
| Small things that stay changed after a death (a missing house, a shifted palette) | Medium, needs save data |
| NPCs remembering you | Medium, needs save data |
| Messages hidden in the chart arrow patterns | Later, needs hand-tuned charts |
| The glitch area itself | Later |

For the demo a few small wrong things are enough: no answers yet, just the feeling that something's off.

**Open:** the tone (dark, sad, strange or hopeful). What the glitch is was answered December 17: a memory leak made of your own runs, so it's built from the traveller's runs ([[00 Ideas/(C) Glitch Final Boss]]).

## 5. Relics

**Yesse's direction:** the game should be strategic and relics should matter a lot. Relics are the strategy layer. Not adding to relics right now, it would overscope the demo; more later.

**Yesse's pushback:** trigger-based "synergies" (perfect hit gives damage, streak gives a burst) are still numbers only. Agreed. The current 9 relics are number tweaks too (see the December 1 player panel in [[00 Ideas/(C) Roadmap and Backlog]]).

**The test for a new relic:** with this relic, does the player *do* something different? If not, it's a number.

What makes relics strategic (from Slay the Spire, Peglin, Balatro, Isaac, Hades):
- They change a rule, not a number
- Always a choice (pick 1 of 3 or skip), never a random gift
- Strong ones come with a real downside
- During a song the player has no room for strategy, so the strategy is in picking relics and the route; the song is where it pays off
- Show the next enemy or its tempo on the map, so the player can plan around their build
- Rest sites could offer heal *or* upgrade a relic

**Rule-changing relic ideas (none picked yet):**

Change what you choose to hit
- **Rest note:** letting a note pass on purpose gives block. You decide which notes to skip.
- **Drone:** hold a lane and it auto-hits every note in it, but you take damage while holding.
- **Ghost tap:** pressing on the beat when there's no note gives block.

Change the chart or song
- **Jukebox:** before each fight, choose between two songs.
- **Branching chart:** play well and the song switches to a harder branch with better rewards, play badly and it drops to an easier one (Taiko no Tatsujin does this).
- **Broken drumstick:** one lane gone from every chart, the others hit harder.
- **Mirror:** lanes flipped. (Lane mirror was called invisible as an enemy modifier in [[08 Archive/(C) Enemy Modifiers - Speed Trick Chaos]]; as a relic the player picks it, so they know.)

Change how the fight works
- **Parry:** hitting a note right as the enemy attacks blocks it completely.
- **Encore:** if the song ends with both alive, the final section plays again instead of a draw. Ties into the planned draw rule.

Change the run
- **Compass:** see one node further on the map, or skip one node per area.

When relics get picked up again: keep a few number relics as filler and add 3 to 5 rule-changers. Cheapest on existing systems: Mirror, Broken drumstick, Rest note, Ghost tap, Parry. Check how Rest note, Ghost tap and Parry interact with the guard and Counter-Attack before building.

## Still open from this session

- Rest, event and shop art. Ideas: one scene per type with the background swapped per area; a campfire for rest using the Ritual Chamber's glow-frame setup; a travelling merchant who shows up palette-swapped in every area (also a good recurring story NPC); a small framed illustration per event.
- Story tone. (What the glitch is: answered December 17, [[00 Ideas/(C) Glitch Final Boss]].)

## Player panel (2026-12-14): the village shop, and what the Sanctum shop should be

On the village shop scene as built (wagon, 3 relics on the table, price tags, info panel, LEAVE sign, no merchant sprite yet).

| Persona | Reaction | Notices it? | Effect |
|---|---|---|---|
| Mika, the FNF fan | Like | Yes | No change until the merchant exists |
| Sam, the Spire veteran | Meh | Yes | No change |
| Jordan, the rhythm purist | Meh | Only if told | No change (bob not synced to the music bugs him) |
| Lee, the casual Steam buyer | Love | Yes | More likely |
| Rae, the streamer | Like | Yes | More likely |

What they expect in the Sanctum: the same layout and controls (Lee), the same merchant clearly out of place among the cultists (Mika, Rae), and something that plays differently, like paying a tithe in HP or rarer, stranger relics (Sam).

- **Who it's for:** Lee and Rae now, Mika once the merchant is drawn. Sam isn't served: same choice, new coat.
- **Biggest risk:** the Sanctum shop becomes a reskin with nobody behind the counter.
- **Smallest version:** a new ShopTheme, no code: the merchant's goods on an altar cloth in a candlelit side chapel, Sanctum colours, nervous lines ("Keep your voice down.").
- **Scope check:** art content toward v1.0, but the Sanctum already has the working card shop, so it doesn't block the playtest. HP tithe and cursed relics wait for relics that change how you play.
- **Verdict:** Tweak first. Draw the merchant (both scenes need him) and sync the bob to the music, then paint the Sanctum shop.
- **Ask real testers:** Did you find the shop on the map? What did you buy or skip, and why? After buying, could you say what the relic does?
- **Real testers so far:** one walked past the shop to heal, Wendy never found a shop, one said it was worth it because you pick the relic. Finding the shop on the map is the proven problem; this screen is untested.

## Merchant design (2026-12-15)

- Idea (Yesse): the merchant tries to blend into whatever area he is in, so he gets one disguise per area.
- Fixed kit in every disguise, in the player's colours: mask (always the same colour), pack with bedrolls, straps, square buckle, bell, round trinket. Only the hat, hood, smock and robe use the area palette.
- Mask: round, two dark eye holes, a crack, a thin smile. The beak mask was dropped (looks like a plague doctor).
- Talking: mouth frames (closed, half open, open) cycle while the speech bubble types out. On hold: the speech bubble was removed from the shop on December 15.
- Theme: one song in every area, with the instruments as his musical disguise: HydroGene's "Ancient Library". See [[00 Ideas/(C) Merchant Theme]].
- Status: DALL-E reference exists for the village and Sanctum disguises. The 48x48 sprites are not final yet and nothing is in Unity. Next step is a layered `.aseprite` for Yesse to clean up, then a preview in both shops.

## Related

- [[01 In Progress/(C) New Area - Village]] (the Mayor, the windmill tempo change)
- [[01 In Progress/(C) Area Transitions]] (Note hits)
- [[00 Ideas/(C) Player Character]] (the traveller)
- [[00 Ideas/(C) Roadmap and Backlog]]
