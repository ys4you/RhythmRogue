# (C) Shipped Systems

> What is built and working, organized by area. Written June 29, 2026. Updated November 30, December 8 and December 23 with everything since, in the last two sections. Built means in the game; most of it has not been played in a full run or by a tester yet, and each entry says so.

## Core rhythm engine

- **Conductor** (singleton): tracks song position in beats using `AudioSettings.dspTime`, not `Time.time`, to avoid frame-rate drift. Broadcasts beat events. Handles BPM changes mid-song. Supports `Pause()` / `Resume()` / `IsPaused`. Fires `OnSongFinished` when the AudioSource stops naturally.
- **Note data model + charts:** notes defined in beat positions, not milliseconds, so BPM changes rescale timing automatically.
- **Note Highway + input:** 4-lane arrow-key input, object-pooled note views scroll using the Conductor beat position. Hit detection compares input time against expected beat time, adjusted by the calibration offset.
- **Scoring / Combo / HP:** thin systems subscribing to judgment events. Combo uses the forgiving reset model (resets only on Miss, Bad still increments). Shared health model, player HP persists across battles.
- **Dual highway architecture:** `NoteHighway` and `EnemyHighway`, both extending `HighwayBase`.

## Battle flow

- **BattleManager** coordinates all systems via serialized references. Phases: Intro (countdown), Playing, Won, Lost.
- Three end conditions: enemy HP hits 0 (Win), player HP hits 0 (Lose), song ends with enemy alive (Lose). A `_battleEnded` flag prevents double-triggers.
- **PauseMenu:** dim overlay with Resume and Quit to Menu, Escape to resume, full keyboard navigation. Fully built and wired into BattleManager. If it ever seems missing, the cause is the component not being present in BattleScene or the Inspector slot being empty, not missing code.

## Game flow and scenes

- FSM game flow across nine scenes (MainMenu, Map, Battle, Rest, Shop, Event, Reward, Summary, plus the ChartGym test scene). Full loop is wired: MainMenu -> Map -> Battle -> Reward -> Map -> Boss -> Summary. Since December 8 a boss win in an area with a next area plays the area transition into that area's map instead: village Map -> village Boss -> Note hits -> Sanctum Map -> Sanctum Boss -> Summary.

## Enemy systems

- **Enemy modifier framework:** `IBattleContext`, `ModifierNote` (Data), `BattleContext`, `EnemyModifierRunner`, `EnemyModifier` with virtual hooks (Battle), wired into BattleManager at five seams.
- **Enemy HP bar polish:** 780 x 48, WarmGold frame panel, size-30 bold HP number with a dark Outline.
- **BeatBob:** beat-driven scale-pop, auto-attached to the enemy sprite in `InitializeBattle`, auto-subscribes to Conductor beat events, only animates while the song plays. Superseded on July 2 by `EnemyCharacter` (see [[03 Done/(C) Player Character System]]), but the file is still referenced.
- **EliteConfig** ScriptableObject for elite variants.

## Relics and rewards

- **Relic system:** `RelicData` (SO per relic), `RelicEffect` (enum of modifier types), `RelicPool` (weighted random by rarity), `RelicApplier` (aggregates active relics into modifier values). BattleManager calls `RelicApplier.ComputeModifiers()` at start and feeds values to JudgmentSystem, DamagePipeline, ComboSystem.
- **RewardPickScreen:** code-generated reward pick UI with relic cards. Since December 19 it has a Skip button under the cards (not on Escape), not tested yet.
- **Fight grades** (December 19, not playtested): `GradeCalculator` and `GradeConfig` (FNF-style weighted accuracy, S+ to D, clear tags Perfect Pitch / Clean Take / Rough Mix), `AccuracyTracker.Result`, `BattleGradeView` (bottom-centre line, stats overlay on the player's side with a Settings > Display toggle, grade part of the result panel with early/late and a Beats count-up). The result panel waits for a key after `_endDelay`. A relic pick after a normal fight only on a Perfect Pitch (`relicRewardTag`), after an elite always (`elitesAlwaysGiveRelic`), and a 10% heal on a Clean Take or better (`healTag`, `healPercent`). Beats bonus by grade, worked out in `BattleManager.CollectStats` and paid by `BattleResultHandler`.
- **Encore tokens** (December 19, not playtested): `RunState.EncoreTokens` (reset each run, `AddEncoreTokens` / `TrySpendEncoreToken`, `OnEncoreTokensChanged`). A won fight with a Clean Take or better has a 25% chance to drop one (`encoreTag`, `encoreChance` in `DefaultGrade`), rolled on its own seeded stream in `BattleManager.CollectStats`, shown on the result panel and given by `BattleResultHandler`. Events can give them (`EventEffect.EffectKind.EncoreTokens`). Spent on the relic screen: the **Reroll** button swaps the offer for relics you don't own and weren't just shown (seeded per reroll). The counter (`EncoreTokenCounter`, prefab in `Prefabs/UI`) and the Reroll button are scene objects on `EncoreCanvas` in RewardScene, so they can be moved by hand. Console: `encore <n>`. Not in the shop yet.
- **Boss relic pick** (December 19, tested with `nextarea`, not in a full run): beating an area boss always offers a relic pick (`bossesAlwaysGiveRelic` in `DefaultGrade`). The relic screen opens over the battle (`RewardPickScreen.ShowOverlay` loads RewardScene additively, switches off its camera and lifts its canvases above the battle HUD), titled "BOSS". When it closes the battle hand-off and the Note hits transition play as before. The last area's boss still ends the run with no pick.
- Starter relics referenced in April: Perfect Lens (wider window), Power Chord, Combo Crown, Rhythm Heart. Only Power Chord is still a relic. The 10 today: Bass Boost, Fever Pitch, Gold Record, Golden Touch, Groove Goggles, Power Chord, Scratch (December 19), Second Wind, Soft Rock and Sound Barrier.
- Shop node with Beats currency, working (confirmed September 22). 9 relics as of September.
- **Area-coloured relic icons** (December 18, not tested): icons are drawn in 8 grey keys (since December 19, the same greys as the map node icons) and filled from the `relicIconColors` table on each `Area`, the Sanctum included (`RelicIcons`, cached per icon and area). `RunState.RelicOrigins` remembers where each relic was found, so the relic bar shows it in that area's colours for the rest of the run; reward and shop screens use the current area. `RelicData.areaIcons` holds hand-made icons per area that win over the recolour (the Gold Record has one for the village). Icons need Read/Write on.

## Chart generation

The stable design insight, which held across two rewrites: **human-authored pattern fragments placed algorithmically. The algorithm decides when and which fragment to use, never where individual notes go.** Lane assignments come entirely from the hand-authored fragments.

Pipeline (confirmed against live code, see [[04 System/Codebase/(C) Chart Generation|(C) Chart Generation]]):
- `ChartProvider` resolves the chart. When the enemy has a `SongBeatMap` and a `NotePatternLibrary` is available, `PatternAssembler` places authored fragments. With no pattern library, `ShapeAssembler` (older lane-shape system) is the fallback. Both families coexist.
- The run seed (RandomDomain.Charts, forked per node) chooses which matching fragment is placed, so the same seed reproduces the same chart.
- The battle path reads hand-authored markers from the `SongBeatMap`. `RuntimeBeatAnalyzer` (runtime audio onset detection) still exists but is NOT called on the battle path anymore.
- Difficulty is a 0.0 to 1.0 float (`EnemyData.markerDifficulty`) that gates fragment eligibility and density, nudged up for elites.

**Naming settled:** the April `HybridAssembler` / `PatternData` / `PatternLibrary` names were renamed to `PatternAssembler` / `NotePattern` / `NotePatternLibrary`. The June proposal to delete the older shape classes was not executed; `ShapeAssembler` / `ShapeLibrary` / `LaneShape` are still present as the fallback path.

## UI and navigation

- **KeybindManager** plus a UI / Navigation subfolder.
- Keyboard navigation work in progress across screens.
- `RestScreen` (~14 KB), `MainMenuScreen` (~39 KB).

## Editor tooling

- `StarterPatternGenerator` and `StarterShapeGenerator` make the starter assets for the two charting families. There is no `StarterChartGenerator` in the code today.
- `SpriteImportDefaults` editor script auto-sets Point filter and no compression on imported sprites.

## Added since June 29 (plus June work this note missed)

- **Guard mechanic** (June 8, recovery debt June 16): enemy notes only damage you while your guard is down. A Miss drops it, and it comes back after `guardRecoveryHits` clean hits. GUARDED/EXPOSED badge on the HUD.
- **Difficulty model** (June 14 to 17): `DifficultyCurve` computes chart difficulty and enemy HP from the area's band, node depth, run tier and elite config. Charts target notes per second, so difficulty no longer depends on BPM.
- ~~**Onboarding** (June 18 to 21): scripted practice area with lessons, coach-marks and lane key labels.~~ Removed November 30 because it wasn't polished. A new tutorial comes later.
- **Dev tools** (June 10 to 21): developer console, cheat panel, and `PlaytestReporter` (F8 bug report in development builds).
- **Player and enemy character system** (July 2): see [[03 Done/(C) Player Character System]].
- **Lane backdrop** (September 22): `LaneBackdropFactory`, `HighwayBackdrop`, `BackdropSettings`, with per-side toggle and colour in settings.
- **Last Stand modifier** with `BattleAnnouncer` and a mid-fight chart splice (September 22), on the High Priest.
- **Counter-Attack modifier** (September 25) with layered enemy-note insertion on `EnemyHighway`, on the Cultist. Since December 10 also on the Blacksmith, through a gentler copy (2 bursts, 0.35 notes per beat).
- **Dev shortcuts** (September): boss-only map and a force-enemy toggle for testing.
- **Nix flake** (November 20): dev shell and `nix run` apps for the Python beatmap tools. `git-lfs` added November 30.
- **Unlockables and profile save** (November 30): relics, events and unlock flags can start locked, and the pools skip locked items. Unlocks, achievements and lifetime stats save to `profile.json` with a backup. `unlock` console command and a **Validate Unlock Ids** menu.
- **Achievements** (November 30): 14 achievements, and every locked item is unlocked by one. Fight tracking for perfect choruses, clean counter-attacks, guard blocks and boss revives. A toast on completion, an Unlockables screen on the main menu, and Hard locked behind beating the High Priest. `achievement` console command and a **Create Starter Achievements** menu. Details: [[01 In Progress/(C) Save Files, Achievements and Unlocks]].
- **Dev cheat panel on F9** (November 30): F10 opens the menu bar on Linux.

## Added since November 30

- **Unlock Manager and Event Builder** (November 30): **RhythmRogue > Unlock Manager** is a UI Toolkit dashboard (Overview, Content, Achievements and Save tabs). **RhythmRogue > Event Builder** creates events from templates and edits their choices and effects, with a live preview. Also fixed: the Hollow Choir id and the Mirror Pool title; Flawless now needs an elite fight.
- **Spiral map** (December 1 and 2, village December 7, icons December 8): one track that winds in to the boss, a beat pulse on the map tempo, a camera that follows the player and a whole-map view (Z). Each area has its own `MapTheme` (`Area.mapTheme`). Node icons are one shared set of grey keys that each area colours. Not played in full runs yet. See [[03 Done/(C) Map Redesign - Spiral Map]].
- **Battle backgrounds per area** (December 3 to 7): `Area.battleBackground` picks a `BattleBackgroundTheme` (layers plus an optional prefab). The Sanctum uses the Ritual Chamber (the cleaned DALL-E plate with 15 flickering fires), the village the Village Square (13 layers since December 10: windmill sails on the beat, forge glow, flickering windows, scrolling clouds, both foreground trees in the wind with falling leaves, dust; layers cropped and placed with `topLeft`). See [[03 Done/(C) Sanctum Battle Background]].
- **Enemy chart signatures** (December 5): `EnemyData.patternBias` gives each enemy its own pattern families, and the library grew from 14 to 21 fragments. See [[04 System/Codebase/(C) Chart Generation]].
- **Lane backdrop sync** (December 5): a Sync button in Settings copies the player side's backdrop to the enemy side.
- **The village** (December 7 and 8): the start area of every run, with its own difficulty band, map and battle background, three enemies, Wren the Busker, Bea the Baker and the Blacksmith, and its own boss, the Mayor (December 10). Its elites are still a Sanctum pool, and Wren's "can't lose" rule isn't built. See [[01 In Progress/(C) New Area - Village]].
- **Area chaining and the Note hits transition** (December 8): `Area.nextAreas` (first entry used), the village leads into the Sanctum, a boss win with a next area heals to full and plays the transition (`AreaTransition`, `NoteHitsEffect`, `TransitionCapture`, `BattleTransitionHandoff`). `nextarea` console command to test it. Played once by Yesse, not in a full run. See [[01 In Progress/(C) Area Transitions]].
- **Mayor approval and decrees** (December 14): an approval meter, the Tax and No left! decrees, and the windmill finale at 35% HP, built from reusable boss rules with a boss HUD. Enemy HP is sized from the song. Not played in a full run.
- **Shop scene** (December 15): a scene per area with the travelling merchant (village and Sanctum), merchant disguises with a beat idle, and shop music. The main menu plays the Title Theme and the run summary plays no music.
- **Battle camera** (December 19): zooms 1.2 toward whoever is singing and back to the full picture when both or nobody sing, with a Camera Movement toggle in Settings > Display. See [[03 Done/(C) Battle Camera]].
- **Free map camera** (December 19): pan and zoom the map to plan a route; picking a node makes it follow the player again. See [[03 Done/(C) Map Redesign - Spiral Map]].
- **Combo count on the highway** (December 19): `ComboDisplay` is a scene object on the player's highway that Yesse places himself; in play mode it draws on the HUD canvas so it stays crisp.
- **Scratch relic** (December 19, tested on the dummy, not in a full run): the first relic that changes how you play. While you hold a note, tapping an empty lane on the beat (eighth notes, 70 ms either way) deals 3 damage, +2 for each scratch in a row during that hold (streak up to 8), times the combo multiplier. An off-beat scratch misses the held note, unless it's within 250 ms of a note on its own lane. Scratches never touch accuracy. Uncommon, in the main pool. `ScratchHandler`, `ScratchEffect`. No sound clips yet for `SfxId.Scratch` and `ScratchFail`.
- **Dev console** (December 19): `win <grade>` ends a fight on that grade, `encore <n>` gives tokens, `dummy` makes every battle the holds-only Test Dummy (`dummy off` stops it).
- **Enemy spot light** (December 22, not committed, no enemy uses it yet): an oval behind the enemy where every background pixel steps to the next lighter colour of the area's palette, so dark enemies stand out without a palette swap or an outline. Tick Spot Light on the `EnemyData`; the area needs a `spotLightSteps` table on its `BattleBackgroundTheme` (village and Sanctum have one). `BattleSpotLight`, `SpotLightSprite.shader`.
- **Relic descriptions wrap** on the reward and shop cards (December 20, not committed).
