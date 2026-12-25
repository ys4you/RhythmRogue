# (C) Area Checklist

> Everything one new area needs, in build order. Made December 20, 2026 from the village and Sanctum work. Copy the list into the area's note in `01 In Progress` and tick it off there. The goal is many areas, more than one run can visit, with branching between them once there are enough (see [[04 System/(C) Decision Log]], December 20).

## Already handled, no work per area

These systems take a new area as new assets, not new code:

- **Battle:** one battle scene; `Area.battleBackground` swaps the background.
- **Map:** the spiral frame, node states, player figurine and beat pulse are shared; `MapTheme` holds the look.
- **Icons:** map nodes and relics are grey keys that each area fills with its own colours.
- **Area transition:** Note hits reads the colours from the new area's MapTheme.
- **Bosses:** the boss meter and boss rules are reusable (approval for the Mayor).
- **Player and merchant:** fixed colours, no recolour. Only the merchant's disguise is new per area.

New code is only needed for a new boss gimmick or a new enemy modifier.

## 0. Before building

- [ ] The vibe in one line, and how it plays differently from the areas around it
- [ ] Where it sits: which areas lead into it and where it leads (`Area.nextAreas`), and its difficulty band
- [ ] Run the player panel on the idea ([[05 Skills/player-panel]])
- [ ] Scope check: is this the next area to build, or can it wait?

## 1. Palette

- [ ] 8 colours (Lospec), sorted dark to light, slot 0 as the background
- [ ] Map them to the Sanctum slots by brightness, like the village table in [[01 In Progress/(C) New Area - Village]]. Watch for two slots at almost the same brightness
- [ ] The player's blue and the lane arrows still stand out against it
- [ ] Not too close to a neighbouring area or to DMG4EVR (the glitch's colours)

## 2. Enemies

- [ ] 3 regular enemies, each with one thing to learn and real counterplay, so they don't get boring on repeat runs
- [ ] Elites in the area's own pool (the village still borrows Sanctum elites)
- [ ] A boss with a gimmick built on the boss meter and boss rules, and one big moment
- [ ] Sizes: regulars and elites 32x32, boss 48x48. Art tier from [[04 System/(C) Character Art Scope]] (start at T3)
- [ ] Per enemy: sprite (`.aseprite` in `~/Documents/art/RythmRogue`, only the PNG in Unity), `EnemyData`, song, beat map, `chartInstrument`, difficulty tweaks, `flipSprite` if drawn facing left
- [ ] Enemy HP sized so a typical player hears at least 3/4 of the song
- [ ] Pools on the Area: basic, elite and boss

## 3. Music

- [ ] Map music on `MapTheme.music`, with its BPM
- [ ] One battle song per enemy, played once (no loop), the boss song the longest
- [ ] The merchant theme in the area's instruments ([[00 Ideas/(C) Merchant Theme]]), on `ShopTheme`
- [ ] Licenses checked: credits written down, and no AI analysis of xDeviruchi audio (Yesse runs the beat analyzer himself)

## 4. Map

- [ ] `MapTheme` asset: spiral map art, boss landmark animated on the beat, 8 colours, BPM, `iconColors` for the grey key node icons
- [ ] `Area.mapTheme` points to it

## 5. Battle background

- [ ] `BattleBackgroundTheme`, 384x216, split into layers by what moves
- [ ] Cropped frames have an even width and height
- [ ] Nothing moves behind the characters or near the arrows
- [ ] `playerFeet` and `enemyFeet` set so nobody floats
- [ ] `spotLightSteps` filled (each colour and the one a step lighter), and Spot Light ticked on enemies too dark for the background
- [ ] Readability test under the HUD, arrows and enemy sprites, and with the battle camera zoom

## 6. Shop, rest and events

- [ ] `ShopTheme`: shop scene (384x216), 3 goods spread on a surface, UI clear of the CRT bars
- [ ] The merchant's disguise in the area palette; mask and pack keep the player's colours
- [ ] Rest scene (no area has real rest art yet)
- [ ] Events that belong to this area (optional)

## 7. Relics

- [ ] Relic icon colour table on the Area (fills the 8 grey keys)
- [ ] Hand-made icons for relics the table makes look wrong (`RelicData.areaIcons`)
- [ ] How relics behave per area: parked, Yesse plans to rework this later

## 8. Story

- [ ] The area's place in the story, and lore in its enemies, events and rest stop
- [ ] At least one foreshadowing hook toward the glitch (a wrong-colour enemy, a DMG4EVR spot, an off note)

## 9. Glitch act (once the glitch exists)

- [ ] A broken version of the boss gimmick
- [ ] A chunk layout that forms the boss silhouette
- [ ] A cut of the boss song for the act (check the license allows cuts and effects)
- [ ] A slice of the background for the finale

## 10. Wrap up

- [ ] Self-playtest a full run through it and time the area (a run should take 30 to 60 minutes)
- [ ] Run the session wrap ([[05 Skills/session-wrap]]) so Shipped Systems and the Decision Log are up to date
