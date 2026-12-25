# (C) Roadmap and Backlog

> What is on the horizon. Pulled from past sessions and open PROTO tickets. Not committed work, a menu of what is next. Updated December 23, 2026.

## Immediate

- See [[01 In Progress/(C) Update 1 - Variety and Encounters]] for the active work. (The player character system that sat here is done, July 2.)

## Open PROTO tickets

- **PROTO-026:** In-editor chart authoring tool. A Unity charting editor to create JSON files and place notes and sliders against the map.
- ~~**PROTO-025:** Code cleanup and architecture pass.~~ **Closed** December 5.
- ~~**PROTO-027:** Rebindable keybinds via the Unity Input System rebinding workflow.~~ **Closed** (`KeybindManager`, confirmed September 22).
- ~~**PROTO-028:** Full keyboard and gamepad UI navigation across all screens.~~ **Closed** (`UI/Navigation`, confirmed September 22).

## Systems and content

- **New area: Village**, the new start area before the Sanctum. Worked out November 30 (vibe, unlosable first fight, ramp, item pool, Candle8 palette, mockups): [[01 In Progress/(C) New Area - Village]]. Being built since December 7: start area, map, battle background, Wren, Bea, the Blacksmith and the Mayor (boss) are in. Not in yet: the Town Crier, the Mayor's tempo change, the can't-lose rule and the village songs.
- ~~**Sanctum battle background**, a cult hall with a ritual circle on the floor.~~ Done December 5: [[03 Done/(C) Sanctum Battle Background]].
- **Area transitions**, worked out December 7 (every area starts on its map, Note hits as the direction, a playable demo): [[01 In Progress/(C) Area Transitions]]. Built in Unity on December 8 together with area chaining (village to Sanctum), not tested yet.
- **Mayor gimmick, story and relic direction**, brainstormed December 14: approval meter and decrees for the Mayor (built as a reusable boss meter and boss rules), a glitch final area with foreshadowing toward it, and rule-changing relic ideas for after the demo playtest: [[00 Ideas/(C) Brainstorm 2026-12-14 - Mayor, Story and Relics]].
- **Glitch final boss**, worked out December 17: the game runs on an old arcade machine, the glitch is a memory leak made of your runs (a core with one eye and orbiting tile chunks, DMG4EVR), and it fights Unbeatable-style with every area of the run: [[00 Ideas/(C) Glitch Final Boss]]. Not for the demo.
- **New area: Archive**, the last area before the glitch. Concept, palette, hall background and two enemy sprites done December 20 to 22, nothing playable yet: [[00 Ideas/(C) New Area - Archive]].
- **Relics that change how you play**, worked out December 19. Scratch is built; Cherry Bomb, Tape Rewind, Sampler and Ricochet are next in line: [[00 Ideas/(C) Relics That Change Play]].
- **Grades, later steps** (idea, December 19, after fight grades were built): save the best grade per enemy to the profile and show it (for example on the map or in an enemy list); grade achievements such as "S rank a boss" or "Perfect Pitch on an elite"; and relic shards (every fight gives a shard, a good grade gives two, three shards open a relic choice), so relics can get rarer and stronger. Parked: build only after the grades have been playtested. Reward ideas for clean play (relic upgrade, Encore token, small heal, shards): [[00 Ideas/(C) Rewards for Clean Play]].
- Assembly Definition files (planned, roughly a 20-minute task, add when recompile times start to hurt).
- ~~`ReviveEnemy` on `IBattleContext` for the last-stand modifier.~~ Done with Last Stand, September 22.
- More enemy types with distinct modifiers (Speed, Trick, Chaos). **Parked December 5:** [[08 Archive/(C) Enemy Modifiers - Speed Trick Chaos]]. Mostly content, not code, since EnemyData already supports it. This is the fastest way to make map path choices feel meaningful, since right now most fights are the same enemy. Counter-Attack and Last Stand exist now (September).
- ~~Event nodes: risk/reward choices to break up the battle-to-battle cadence.~~ Done, 8 events.
- ~~Shop node completion.~~ Done, working shop.
- Tutorial, later in development, built fresh. The old onboarding was removed on November 30 because it wasn't polished (git history still has it).
- Calibration screen (GDD prototype scope; JudgmentSystem already reads the offset from PlayerPrefs, so it mainly needs a tap-along UI).
- Mid-run save, needed for Continue Run. The profile save (unlocks, achievements, stats) is built, November 30.
- Meta-progression system (Score currency, unlockable relics / songs / pattern packs / cosmetics). Worked out November 30 as Isaac-style achievements and unlocks, possibly replacing the currency: [[01 In Progress/(C) Save Files, Achievements and Unlocks]].
- Boss battles with unique mechanics (tempo changes, lane swaps, multi-phase, counter-attack survival phases).
- Additional songs, pattern packs, music genres.
- **Multiple playable characters** (Yesse, December 20): the Traveller is one of several. Later, not for the demo.
- **Run length** (Yesse, December 20): a full run should take 30 to 60 minutes; one area can take a long time.
- **Branching between areas** (Yesse, December 20): once there are enough areas, players pick the next area, and there are more areas than one run can visit. Fixed order (village, then Sanctum) until then. What each area needs: [[04 System/(C) Area Checklist]]. Run structure with Isaac-style alternatives per step: [[00 Ideas/(C) Run Structure and Area Alternatives]].

## Difficulty ladder (from the Ascension research doc)

Verdict on file: build a post-run difficulty ladder that is primarily a **strategy / economy** ladder, not a mechanical-rhythm one. A linear cumulative ladder of 8 to 12 tiers gated by beating the run, each adding one legible modifier, difficulty spread evenly (never two big knobs on one rung). Keep the mechanical floor (timing-window forgiveness, scroll speed) as a free toggle, not a locked rung. Optionally a Hades-style a-la-carte menu of rhythm mutators for self-expression. This is a later-stage feature; do not build it while content is still thin.

**December 20 (Yesse):** make it prestiges. The relaxed, normal and hard modes get removed; beating the run unlocks the next prestige, and each prestige is harder. See [[00 Ideas/(C) Glitch Final Boss]].

## Player panel (2026-12-01)

Question: what is the game missing, looking at everything lined up (village and its roster, player sprite, achievements, lane mirror, Speed enemy, area chaining)?

| Persona | Reaction | Notices it? | Buying / playing on |
|---|---|---|---|
| Mika, FNF fan | Like | Yes | More likely, if every enemy gets its own song and a line of trash talk |
| Sam, Spire veteran | Dislike | Only if told | Less likely: every relic is a stat bump |
| Jordan, rhythm purist | Like | Yes | Less likely without calibration before the Mayor's tempo change |
| Lee, casual Steam buyer | Like | Yes | More likely: the village fixes the enemy 2 wall |
| Rae, streamer | Like | Yes | No change: relics give nothing to clip |

**Missing, in order:**

1. **Relics that change how you play.** All 9 are number tweaks (`RelicEffects.cs`: +5 ms window, +2 damage, +0.05 combo rate). That also explains why both testers didn't understand relics: you can't see a wider window. Nothing on the roadmap adds a different kind of relic.
2. **A music plan.** 4 battle songs, all synthwave. The village roster gives each enemy its own folk song, so 5 new songs for one area, with no source decided (you, a composer, licensed). December 10: free and cheap 16-bit packs explored and the map music picked, see the Music section in [[01 In Progress/(C) New Area - Village]].
3. **Calibration.** In the backlog, unscheduled. Wendy played on speakers.
4. **Characters talking.** No dialogue system. One line before and after each fight makes Wren a rival instead of a sprite. Playtester 1 asked for this (Undertale).

Still open from June: shop visibility and map commitment (Wendy).

- **Who it's for:** relics serve Sam and Rae, music Mika and Jordan, dialogue Mika and Lee.
- **Biggest risk:** the plan is mostly content for the rhythm side, while the roguelike side stays "pick a number".
- **Smallest version:** 3 relics that change a rule, each with a visible flash when it fires. Built on systems that exist: hold notes heal while held; while guarded, Perfects deal double but a Miss costs double; counter-attack notes you hit are reflected as damage.
- **Scope check:** relics, calibration and one-line dialogue are small and move toward v1.0. Music is required for v1.0 anyway. A daily seed (Rae) can be parked.
- **Dependency:** the village sits before the Sanctum, which needs area chaining. Built December 8, not tested yet.
- **Verdict:** Tweak first. Add rule-changing relics and a music plan to the roadmap before building the village roster. The self-playtest still comes first.
- **Ask real testers:** name one relic you have and what it does; which song do you remember; did any hit feel early or late?
