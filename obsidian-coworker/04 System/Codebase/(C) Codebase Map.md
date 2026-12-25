# (C) Codebase Map

> A navigable index of the RhythmRogue script codebase. Read from the desktop machine on July 1, 2026, at `Assets\_Project\Scripts`. About 150 source files across nine top-level areas. Roles for files marked (read) were confirmed by opening the file; the rest are described from names, signatures, and prior session context. `.meta` files omitted throughout.
>
> **Updated November 23, December 8 and December 23, 2026:** the scripts folder now has 289 `.cs` files, plus 2 in `Assets/RitualChamber`. Files added since July 1 (and a few the first pass missed) are in [[#Added since July 1]] at the bottom.

## Dependency direction

`Util` (generic framework, zero game knowledge) <- `Data` (ScriptableObjects, enums, pure services) <- `Core` and `Battle` and `Map` <- `UI`. `DevTools`, `Editor`, and `Tests` sit off to the side and depend inward. Assembly Definition files are not yet added, so this direction is currently a convention rather than compiler-enforced.

## Area summary

- **Util**: reusable engine-agnostic framework: Singleton, Events, Pooling, Random, FSM, Timing, Extensions, a developer console, and GameLog.
- **Core**: game-wide singletons and cross-scene state: Conductor, RunState, scene transitions, audio, display, keybinds, global pause.
- **Data**: all ScriptableObject configs, enums, and pure-data services: enemies, relics, economy, events, and the charting data types.
- **Battle**: the rhythm battle: the coordinator, the highways, input, judgment, combo, damage, health, and chart assembly.
- **Map**: node-based run map: generation, data, and the map and rest screens.
- **UI**: code-generated screens and the keyboard/gamepad navigation layer.
- **DevTools**: in-game dev console and cheat panel.
- **Editor**: import defaults and starter-asset generators.
- **Tests**: manual in-scene test harnesses (candidates for cleanup or an Editor test assembly).

---

## Util (framework)

Generic, reusable, ships no game-specific enums.

| Area | Files | Role |
|---|---|---|
| root | `Singleton.cs`, `GameLog.cs` | Generic MonoBehaviour singleton base (with a statics reset for Editor play sessions). GameLog wraps logging behind Conditional attributes for zero-overhead release stripping. |
| Events | `EventBus.cs`, `IEventBus.cs`, `IEvent.cs`, `EventBinding.cs`, `EventBindingGroup.cs`, `EventBusProvider.cs`, `GameEvents.cs` | Typed pub/sub EventBus with struct events, bindings, and bulk-cleanup groups. `GameEvents.cs` holds all game-wide event structs. |
| Pooling | `ObjectPool.cs`, `MonoPool.cs`, `IObjectPool.cs`, `IPoolable.cs`, `IPoolFactory.cs`, `PrefabFactory.cs`, `PoolableMonoBehaviour.cs`, `PoolRegistry.cs` | Object pooling for high-frequency spawns (notes, hit effects). |
| Random | `SeededRandom.cs`, `ISeededRandom.cs`, `RunSeed.cs`, `IRunSeed.cs`, `SeedEncoder.cs`, `ISeedEncoder.cs`, `RandomDomain.cs`, `WeightedSelector.cs`, `IWeightedSelector.cs`, `WeightedEntry.cs`, `WeightedTable.cs` | Deterministic seeded RNG with the XXXX-XXXX code encoder, per-domain forking (`RandomDomain`), and weighted selection. |
| FSM | `StateMachine.cs`, `MonoStateMachine.cs`, `IStateMachine.cs`, `IState.cs`, `BaseState.cs`, `LambdaState.cs` | Generic finite state machine with a `TKey`. BattleManager uses `StateMachine<BattlePhase>` with LambdaStates. |
| Timing | `Timer.cs`, `TimerManager.cs`, `TimerService.cs`, `ITimer.cs`, `ITimerManager.cs`, `Cooldown.cs` | Scaled and unscaled timers and cooldowns. |
| Extensions | `FloatExtensions.cs`, `IntExtensions.cs`, `VectorExtensions.cs`, `ColorExtensions.cs`, `TransformExtensions.cs`, `CollectionExtensions.cs`, `ComponentExtensions.cs`, `StringExtensions.cs` | C# and Unity convenience extensions. |
| Console | `DeveloperConsole.cs`, `IConsoleCommand.cs`, `ConsoleCommandBase.cs`, `LambdaConsoleCommand.cs`, `ConsoleArgs.cs`, `ConsoleOption.cs`, `ConsoleCompletion.cs` | The generic developer console engine (game commands live in DevTools). |

## Core (singletons and cross-scene state)

| File | Role |
|---|---|
| `Conductor/Conductor.cs` (read) | Central beat clock. Tracks song position in beats via `AudioSettings.dspTime`, `PlayScheduled` start, pause/resume with drift correction, BPM changes, and `OnBeat`/`OnHalfBeat`/`OnBpmChanged`/`OnSongFinished` events. `[DefaultExecutionOrder(-100)]`. |
| `Conductor/IConductor.cs`, `Conductor/ConductorDebugOverlay.cs` | Conductor interface and an F-key debug overlay. |
| `RunState.cs` (read) | The run's cross-scene state as a ScriptableObject: seed, RunSeed, MapData, SelectedNode, SelectedChart, ActiveRelics, currency (Beats) with AddCurrency/TrySpendCurrency, and run stats. Runtime fields are `[NonSerialized]` to avoid stale data between Editor sessions. Since December 8 also `CurrentArea`, `AreaIndex` and `EnterNextArea` (relics, HP, currency and stats carry over into the next area). |
| `SceneTransitionManager.cs` | Scene loading and the scene-name constants for seven scenes, plus `INTRO_SCENE` (the arcade intro, December 18). |
| `KeybindManager.cs` | Keybinding state. |
| `GlobalPauseManager.cs` | Global pause coordination outside battle. Not in the main menu, the battle or the arcade intro. |
| `Audio/AudioManager.cs`, `Audio/MusicManager.cs`, `Audio/MusicTrack.cs`, `Audio/SfxLibrary.cs`, `Audio/SfxId.cs`, `Audio/AudioSettings.cs`, `Audio/UISelectableSounds.cs` | SFX and music playback, cross-scene music continuity, the calibration offset (`AudioSettings.CalibrationOffsetSeconds`), and UI selection sounds. Note the `RhythmRogue.Core.Audio.AudioSettings` vs `UnityEngine.AudioSettings` name clash. `MusicManager.PlaceInWorld` and `ReturnToScreen` (December 18) play the music as 3D sound from a point in the world, for the arcade intro. |
| `Display/DisplaySettings.cs`, `CRTOverlay.cs` | Display settings and the CRT overlay. `CRTOverlay.SetSuppressed` hides it for one scene (the arcade intro); it clears on the next scene change. |

## Intro (the arcade intro blockout, December 18)

| File | Role |
|---|---|
| `Intro/ArcadeIntroCamera.cs` | The intro camera: a Catmull-Rom walk through path keys, a hold, and a push-in until the cabinet screen fills the view. Fades the post effects, turns SMAA off for the push and hides the CRT overlay for the scene. `PreviewAt` also works in edit mode. |
| `Intro/ArcadeIntroSequence.cs` | The title theme as 3D sound from the cabinet, the main menu preloaded and activated at the cut, Space or Enter to skip. |
| `Editor/ArcadeIntroBlockoutBuilder.cs` | **RhythmRogue > Arcade Intro > Build Blockout Scene**: builds the hall, lights, post effects and camera from primitives, and adds the intro's Forward+ renderer to the URP asset once. |

## Data (configs, enums, pure services)

| File | Role |
|---|---|
| `EnemyData.cs` (read) | Enemy ScriptableObject: patternLibrary, shapeLibrary, songBeatMap, chartInstrument, markerDifficulty, HP, isBoss, bpmModifier, sprite, modifiers. `EffectiveSong` reads the clip off the SongBeatMap. |
| `EnemyModifier.cs`, `EnemyPool.cs` | Modifier base with virtual hooks; weighted enemy pool. |
| `EliteConfig.cs` | Elite scaling (HP, BPM, difficulty boosts). |
| Charting data | `SongBeatMap.cs`, `BeatMarker.cs`, `MarkerType.cs`, `ChartInstrument.cs`, `SongSection.cs`, `SongSectionType.cs`, `SectionType.cs`, `NotePattern.cs`, `NotePatternLibrary.cs`, `LaneShape.cs`, `ShapeLibrary.cs`, `NoteData.cs`, `NoteType.cs`, `ChartData.cs`, `ChartLoader.cs` | The two charting data families. Pattern family (NotePattern, NotePatternLibrary) feeds PatternAssembler; shape family (LaneShape, ShapeLibrary) feeds ShapeAssembler. SongBeatMap holds markers, sections, BPM, clip, and audio offset. See [[04 System/Codebase/(C) Chart Generation|(C) Chart Generation]]. |
| Configs | `JudgmentConfig.cs`, `DamageConfig.cs`, `ComboConfig.cs`, `EconomyConfig.cs` | Tunable ScriptableObjects that replaced hardcoded serialized fields; load from `Resources/Configs/` as a fallback. |
| Economy | `EconomyService.cs` | Pure economy service alongside EconomyConfig. |
| Relics | `RelicData.cs`, `RelicEffect.cs`, `RelicRarity.cs`, `RelicPool.cs`, `RelicApplier.cs`, `RelicEffectAggregator.cs`, `RelicEffectHandler.cs`, `RelicModifiers.cs` | Relic system: pure-data relics, weighted pool by rarity, and the aggregator that folds active relics into a `RelicModifiers` struct consumed by the battle systems. |
| Events (map node) | `EventData.cs`, `EventChoice.cs`, `EventPool.cs`, `EventOutcomeApplier.cs` | Data for Event nodes: choices and their risk/reward outcomes. |
| Area | `Area.cs` | Area definition: enemy pools (basic, elite, boss), difficulty band and enemy HP, and since December its battle background, map theme and next areas (`nextAreas`, first entry used). |
| Scroll settings | `ScrollSpeedSetting.cs`, `ScrollDirectionSetting.cs` | Player-facing scroll speed (units per second) and direction. |

## Battle (the rhythm fight)

| File | Role |
|---|---|
| `BattleManager.cs` (read) | The coordinator. Reads enemy/elite/boss from RunState.SelectedNode, delegates chart to ChartProvider, aggregates relics, runs the Intro/Playing/Won/Lost FSM, owns end conditions and stats. See [[04 System/Codebase/(C) Battle Flow|(C) Battle Flow]]. |
| `ChartProvider.cs` (read) | Resolves the chart: legacy JSON, else SongBeatMap via PatternAssembler (preferred) or ShapeAssembler (fallback). Computes the note-free lead-in. |
| `PatternAssembler.cs`, `ShapeAssembler.cs`, `RuntimeBeatAnalyzer.cs` | The two assemblers (pattern-fragment and lane-shape). RuntimeBeatAnalyzer (raw-audio onset detection) is not on the current battle path. See [[04 System/Codebase/(C) Chart Generation|(C) Chart Generation]]. |
| `BattleChart.cs`, `ChartSection.cs`, `StampedNote.cs` | The assembled chart output (player and enemy note lists) and its pieces. |
| Highways | `HighwayBase.cs`, `NoteHighway.cs`, `EnemyHighway.cs`, `NoteView.cs`, `NotePool.cs`, `ReceptorAnimator.cs` | The dual scrolling highways, pooled note views, and receptor animations. |
| Input and judgment | `InputHandler.cs`, `NoteMatcher.cs`, `NoteMatchResult.cs`, `JudgmentSystem.cs`, `Judgment.cs`, `JudgmentResult.cs` | 4-lane input, note matching, and hit judgment (Perfect/Good/Bad/Miss). |
| Holds | `HoldTracker.cs`, `HoldState.cs`, `HoldResult.cs` | Sustained-note tracking. |
| Combo and damage | `ComboSystem.cs`, `DamagePipeline.cs`, `DamageResult.cs`, `AccuracyTracker.cs` | Forgiving combo, damage math (judgment x multiplier), and accuracy stats. |
| Health | `HealthComponent.cs` (read), `PlayerHealth.cs`, `EnemyHealth.cs` | Pure-C# HP pool wrapped by the player (persists across battles) and enemy (full each battle). The death-latch clear lives here. |
| Feedback | `HitFeedback.cs`, `HitParticles.cs` | Judgment text, screen shake, and hit particles. |
| UI and pause | `BattleUI.cs`, `PauseMenu.cs` | The battle HUD and the pause overlay. |
| Flow types | `BattlePhase.cs`, `BattleResultHandler.cs`, `BattleStats.cs` | The FSM phase enum, post-battle routing (Reward when the win earned a relic, otherwise straight back to the map; after a boss, a relic pick over the battle and then the next area with the transition, or Summary when there is none), and the stats struct. |
| Debug | `BattleDebugOverlay.cs`, `JudgmentDebugOverlay.cs` | F-key debug overlays. |

## Map

| File | Role |
|---|---|
| `MapGenerator.cs` | Seeded procedural map generation (branching nodes). At most 3 nodes per layer since December 1. |
| `MapData.cs`, `MapNode.cs`, `NodeType.cs` | Map graph, node model, and the node-type enum (Enemy, Elite, Event, Shop, Rest, Boss). |
| `MapScreen.cs`, `MapUI.cs` | The map screen controller and its code-generated UI (including the player marker, the reskin target for the player character system). MapScreen builds the current area's map (the village on a new run, from its `_area` slot) and hands it to the spiral view; MapUI has a world-space mode that only draws the HUD and the info panel. |
| `RestScreen.cs` | The Rest node screen. |

## UI

| File | Role |
|---|---|
| `MainMenuScreen.cs`, `SummaryScreen.cs`, `ShopScreen.cs`, `EventScreen.cs`, `RewardPickScreen.cs` | Code-generated screens. |
| `RelicBar.cs`, `RelicDetailCard.cs` | The Slay-the-Spire-style relic HUD and detail card. One of four relic display surfaces. |
| `CurrencyReadout.cs` | The Beats currency HUD. |
| `SettingsPanel.cs`, `UIHelpers.cs` | The shared settings panel (Audio/Controls/Display) and the shared UI construction helpers. |
| Navigation | `UINavigationHelper.cs`, `MapNavigationBuilder.cs`, `UIEventSystemProvider.cs`, `UIFocusSetter.cs`, `UIFocusFrame.cs`, `UICancelHandler.cs`, `UINavigationGate.cs`, `UISelectableStyle.cs` | The keyboard/gamepad navigation layer so the mouse is never required (PROTO-028 territory). |

## DevTools, Editor, Tests

| File | Role |
|---|---|
| `DevTools/Console/DevConsoleUI.cs`, `DevTools/Console/DevConsoleContext.cs`, `DevTools/Console/GameConsoleCommands.cs` | The in-game dev console UI and its game-specific commands. |
| `DevTools/DevCheatPanel.cs`, `DevTools/DevAssets.cs` | A cheat panel and dev asset references. |
| `Editor/SpriteImportDefaults.cs` | Auto-sets Point filter and no compression on imported sprites. |
| `Editor/BeatMapImporter.cs` | Imports beat map data (from the Python generator). |
| `Editor/StarterPatternGenerator.cs`, `Editor/StarterShapeGenerator.cs` | Generate starter pattern and shape assets for the two charting families. |
| `Tests/*` | Manual in-scene harnesses: ChartGymController, ConductorTest, EventBusTest, FSMTest, HoldTest, InputTest, JudgmentTest, MapTest, TimerTest, WeightedRandomTest. Several are cleanup candidates (PROTO-025). |

---

## Added since July 1

Described from commit messages and each file's doc comment, not a full read.

| Area | File | Role |
|---|---|---|
| Battle | `BattleContext.cs` | Battle-layer implementation of `IBattleContext`, the surface modifiers act through. Since September also answers section and onset queries. |
| Battle | `EnemyModifierRunner.cs` | Runs the fight's cloned modifiers at the BattleManager seams. |
| Battle | `BattleAnnouncer.cs` | Transient headline over a fight ("IT REFUSES TO DIE"): screen flash, text pop, fade out. |
| Battle | `PerformerCharacter.cs`, `PlayerCharacter.cs`, `EnemyCharacter.cs`, `CharacterAnimator.cs`, `PlayerCharacterFactory.cs`, `EnemyCharacterFactory.cs` | Player and enemy character system. See [[03 Done/(C) Player Character System]]. |
| Battle | `BeatBob.cs` | Beat scale-pop. Superseded by `EnemyCharacter` on July 2 but still referenced by `BattleManager` and `EnemyCharacterFactory`. Cleanup candidate. |
| Battle | `HighwayBackdrop.cs`, `LaneBackdropFactory.cs` | Runtime-built dark lane panel, plus its visibility and tint. |
| Battle | `PlayerHealthAcquireContext.cs` | Battle-layer `IRelicAcquireContext`: lets relic effects act on player health when a relic is picked up. |
| Core | `PersistentSystems.cs` | Creates the global overlays (`GlobalPauseManager`, `CRTOverlay`) once at startup. |
| Data | `IBattleContext.cs` | The modifier-facing battle surface (Data layer). |
| Data | `Modifiers/LastStandModifier.cs`, `Modifiers/CounterAttackModifier.cs` | The two concrete enemy modifiers. See [[01 In Progress/(C) Update 1 - Variety and Encounters]]. |
| Data | `DifficultyCurve.cs` | Chart difficulty and enemy HP from area band, depth, run tier and elite config. Also the run-level forgiveness tier. |
| Data | `ICharacterVisual.cs`, `CharacterVisualConfig.cs`, `RuntimeCharacterVisual.cs`, `SpritePoser.cs`, `PlaceholderCharacterArt.cs` | Character visuals, data side. |
| Data | `BackdropSettings.cs` | Per-side lane backdrop visibility and colour in PlayerPrefs, with an `OnChanged` event. |
| Data | `RelicEffectDef.cs`, `RelicEffects.cs`, `RelicModifiersBuilder.cs` | Typed relic effect system (June 13): a relic holds a list of polymorphic effects that write into a builder, sealed into `RelicModifiers`. |
| UI | `RelicRarityPalette.cs` | Single source of truth for rarity colours on relic cards. |
| Data | `IUnlockable.cs`, `IUnlockState.cs`, `UnlockFlag.cs` | Unlockable content (relics, events, flags such as Hard difficulty) and the read-only check the pools use. |
| Data | `ProfileData.cs` | The saved profile: unlocked ids, completed achievements, lifetime stats (`ProfileStats`). |
| Data | `AchievementData.cs`, `AchievementCondition.cs`, `AchievementList.cs`, `FightFacts.cs` | Achievement assets, their stat or fight conditions, the load-order list in Resources, and what a finished fight reports. |
| Core | `ProfileStore.cs`, `ProfileService.cs` | JSON save in `persistentDataPath` with temp-file swap and backup; the one shared loaded profile. |
| Core | `UnlockService.cs`, `AchievementService.cs` | Permanent unlocks (plus tier gating), and achievement checking with reward granting. |
| Battle | `AchievementFightTracker.cs` | Watches a fight for chorus perfection, guard blocks, clean counter-attacks and boss revives; reports `FightFacts`. |
| UI | `AchievementToast.cs`, `UnlockablesPanel.cs` | Self-bootstrapping achievement banner, and the main-menu Unlockables screen. |
| Editor | `UnlockIdValidator.cs`, `AchievementStarterGenerator.cs` | Validate Unlock Ids menu, and the Create Starter Achievements menu. |
| Editor | `UnlockManagerWindow.cs`, `UnlockManager.uss` | **RhythmRogue > Unlock Manager**: UI Toolkit dashboard with summary tiles and Overview, Content, Achievements and Save tabs. |
| Editor | `EventBuilderWindow.cs`, `EventBuilder.uss` | **RhythmRogue > Event Builder**: create events from templates (asset, id and pool entry automatic), edit choices and effects, live in-game preview and checks. |
| DevTools | `PlaytestReporter.cs` | Development builds only. F8 writes a bug report (run context, recent log, system info) to the clipboard and to `persistentDataPath`. |
| Editor | `RelicDataEditor.cs`, `RelicMigration.cs` | Custom relic inspector, and (by its name) a migration tool from the relic refactor. |
| Data | `BattleBackgroundTheme.cs` | One area's battle background: layers back to front (full 384x216 or cropped and placed with `topLeft`), each Static, Beat Loop, Beat Flash, Time Loop, Flicker or Scroll, plus an optional prefab for parts with their own scripts (the Ritual Chamber). Picked per area by `Area.battleBackground`. |
| Battle | `BattleBackground.cs` | Spawns the theme's prefab and builds its layers behind the fight, animating the layers from the Conductor's song position. Spawned by `BattleManager`. |
| Editor | `BattleBackgroundBuilder.cs` | **RhythmRogue > Build Sanctum Battle Background**: imports the Sanctum layers, fills the theme, links the Sanctum Area and BattleScene. **RhythmRogue > Use Ritual Chamber As Sanctum Background**: saves BattleScene's RitualChamber as a prefab on the Sanctum theme and removes it from the scene. |
| Map | `Transition/AreaTransition.cs` | Plays the Note hits transition between two areas and hands over to the new area's map (December 8). See [[01 In Progress/(C) Area Transitions]]. |
| Map | `Transition/NoteHitsEffect.cs` | The transition's drawing: exit flights, lane build, swap, enter swirl, notes and receptors, into CPU pixel buffers. |
| Map | `Transition/TransitionCapture.cs` | Takes the transition's pictures with a temporary render-texture camera, snapped to an area's 8 colours, with the player kept apart. |
| Battle | `BattleTransitionHandoff.cs` | Clears the battle screen before the area transition (HUD fades, receptors glide into place) and says what the transition's first picture keeps. |
| Map | `Spiral/SpiralLayout.cs` | The spiral's geometry in map pixels: the track winds inward to the altar, layers spread along it, nodes in lanes across it. |
| Map | `Spiral/SpiralMapView.cs` | Draws the run map on the painted spiral (nodes, paths, player figure, animated landmark), handles picking and the player's hop, then tells MapScreen which node was confirmed. |
| Map | `Spiral/SpiralNodeView.cs`, `Spiral/SpiralPathView.cs` | One node (pad, icon, candle once cleared, brackets) and one path (solid, marching dashes or faint dots by state). |
| Map | `Spiral/SpiralMapCamera.cs` | Follows the player until they pan or zoom, then goes back to following when a node is picked. Rests on whole-number zoom steps, whole-map view on Z, and `HoldWholeMap` for the area transition. Rewritten December 19. |
| Map | `Spiral/MapBeat.cs` | The map's beat clock from the audio clock, at the MapTheme's BPM. |
| Map | `Spiral/MapTheme.cs`, `Spiral/MapPixelArt.cs` | One area's map look (map art, landmark frames, 8 colours, tempo, grey key icons and which colour fills each grey), and the code-drawn placeholder sprites plus the icon recolouring. |
| Editor | `SpiralMapBuilder.cs` | **RhythmRogue > Build Spiral Map**: imports the Sanctum map art and altar sheet, creates the Sanctum MapTheme and wires MapScene. Safe to run again. |
| Editor | `PlaytestBuilder.cs` | **RhythmRogue > Build Playtest**. See [[04 System/(C) Tools and Resources]]. |
| Data | `PatternFamilyBias.cs` | One entry of `EnemyData.patternBias`: a pattern family and how much more (or less) likely its fragments are. |
| Editor | `RitualChamberBuilder.cs` | **Tools > Ritual Chamber > Build In Scene**: builds the Ritual Chamber and its fires from `RitualChamber_Manifest.json`. No namespace. |
| Outside `_Project` | `Assets/RitualChamber/Scripts/FireFlicker.cs`, `Assets/RitualChamber/Editor/RitualChamberImporter.cs` | One fire's flame loop and glow flicker, and the import settings for that folder. No namespace, and FireFlicker uses `UnityEngine.Random` (visual only, but against the SeededRandom rule). |
| Battle | `BattleCamera.cs` | FNF-style camera: moves and scales a stage with the background and characters toward whoever sings (December 19). See [[03 Done/(C) Battle Camera]]. |
| Battle | `BattleGradeView.cs` | The grade side of the battle HUD: live accuracy line, stats overlay, and the grade part of the result panel. Owned by `BattleUI`. |
| Battle | `ScratchHandler.cs` | The Scratch relic: judges taps on empty lanes during a hold, deals the damage or misses the hold. Idle without the relic. |
| Battle | `BattleSpotLight.cs` | Puts the spot light material on the background layers behind an enemy with Spot Light on (December 22, not committed). Shader: `Resources/Shaders/SpotLightSprite.shader`. |
| Battle | `EnemyHPCalculator.cs` | Sizes enemy HP by playing the chart through with a reference player, once per fight (December 14). |
| Battle | `BossHud.cs`, `BossMeterTracker.cs` | The boss meter bar and status line under the enemy HP bar, and the meter's live value (December 14). |
| Data | `Grade.cs`, `GradeCalculator.cs`, `GradeConfig.cs` | Grades and clear tags, the grading maths (accuracy, relic, heal, Encore drop, Beats share), and its tuning in `Resources/Configs/DefaultGrade`. |
| Data | `StatsOverlaySetting.cs`, `CameraMovementSetting.cs` | Two on/off settings in PlayerPrefs, both on by default. |
| Data | `RelicIcons.cs` | Fills a relic icon's 8 grey keys with an area's colours, cached per icon and area. |
| Data | `EnemyHPConfig.cs` | How enemy HP is sized from the song. `Resources/Configs/DefaultEnemyHP`. |
| Data | `BossMeter.cs`, `BossRule.cs`, `Modifiers/BossRulesModifier.cs` | Reusable boss pieces: the meter's config, the base for temporary rules, and the modifier that schedules and announces them. |
| Data | `BossRules/TaxRule.cs`, `BossRules/ForbiddenLaneRule.cs`, `BossRules/TempoRule.cs` | The Mayor's rules: misses cost Beats, one lane is off-limits, and the song speeds up. |
| Data | `ShopTheme.cs` | One area's shop: scene, positions, UI colours and music. |
| UI | `ShopStallView.cs`, `PixelUI.cs` | The shop drawn as a scene on the 384x216 art grid, and the helper that builds pixel-art UI on that grid. |
| UI | `EncoreTokenCounter.cs` | Shows the player's Encore tokens. A prefab placed in the scene. |
