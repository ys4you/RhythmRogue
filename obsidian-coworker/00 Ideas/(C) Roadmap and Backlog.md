# (C) Roadmap and Backlog

> What is on the horizon. Pulled from past sessions and open PROTO tickets. Not committed work, a menu of what is next. Updated November 23, 2026.

## Immediate

- See [[01 In Progress/(C) Update 1 - Variety and Encounters]] for the active work. (The player character system that sat here is done, July 2.)

## Open PROTO tickets

- **PROTO-025:** Code cleanup and architecture pass. Remove dead code (UsageExamples files, leftover test scripts like MapTest), audit singletons and event subscribe/unsubscribe pairs, finish the BattleConfig -> RunState migration, add `[DisallowMultipleComponent]` where appropriate.
- **PROTO-026:** In-editor chart authoring tool. A Unity charting editor to create JSON files and place notes and sliders against the map.
- **PROTO-027:** Rebindable keybinds via the Unity Input System rebinding workflow, stored in PlayerPrefs, for rhythm lanes and UI navigation. **Closed** (`KeybindManager`, confirmed September 22).
- **PROTO-028:** Full keyboard and gamepad UI navigation across all screens (W/A/S/D or arrow keys), so the mouse is never required. **Closed** (`UI/Navigation`, confirmed September 22).

## Systems and content

- **New area: Village**, the new start area before the Sanctum. Worked out November 30 (vibe, unlosable first fight, ramp, item pool, Candle8 palette, mockups): [[00 Ideas/(C) New Area - Village]].
- **Sanctum battle background**, a cult hall with a ritual circle on the floor. Pixel base and Aseprite layers done December 2, DALL-E pass next: [[00 Ideas/(C) Sanctum Battle Background]].
- Assembly Definition files (planned, roughly a 20-minute task, add when recompile times start to hurt).
- ~~`ReviveEnemy` on `IBattleContext` for the last-stand modifier.~~ Done with Last Stand, September 22.
- More enemy types with distinct modifiers (Speed, Trick, Chaos). Mostly content, not code, since EnemyData already supports it. This is the fastest way to make map path choices feel meaningful, since right now most fights are the same enemy. Counter-Attack and Last Stand exist now (September).
- ~~Event nodes: risk/reward choices to break up the battle-to-battle cadence.~~ Done, 8 events.
- ~~Shop node completion.~~ Done, working shop.
- Tutorial, later in development, built fresh. The old onboarding was removed on November 30 because it wasn't polished (git history still has it).
- Calibration screen (GDD prototype scope; JudgmentSystem already reads the offset from PlayerPrefs, so it mainly needs a tap-along UI).
- Save system, needed for Continue Run and meta-progression.
- Meta-progression system (Score currency, unlockable relics / songs / pattern packs / cosmetics). Worked out November 30 as Isaac-style achievements and unlocks, possibly replacing the currency: [[01 In Progress/(C) Save Files, Achievements and Unlocks]].
- Boss battles with unique mechanics (tempo changes, lane swaps, multi-phase, counter-attack survival phases).
- Additional songs, pattern packs, music genres.

## Difficulty ladder (from the Ascension research doc)

Verdict on file: build a post-run difficulty ladder that is primarily a **strategy / economy** ladder, not a mechanical-rhythm one. A linear cumulative ladder of 8 to 12 tiers gated by beating the run, each adding one legible modifier, difficulty spread evenly (never two big knobs on one rung). Keep the mechanical floor (timing-window forgiveness, scroll speed) as a free toggle, not a locked rung. Optionally a Hades-style a-la-carte menu of rhythm mutators for self-expression. This is a later-stage feature; do not build it while content is still thin.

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
2. **A music plan.** 4 battle songs, all synthwave. The village roster gives each enemy its own folk song, so 5 new songs for one area, with no source decided (you, a composer, licensed).
3. **Calibration.** In the backlog, unscheduled. Wendy played on speakers.
4. **Characters talking.** No dialogue system. One line before and after each fight makes Wren a rival instead of a sprite. Playtester 1 asked for this (Undertale).

Still open from June: shop visibility and map commitment (Wendy).

- **Who it's for:** relics serve Sam and Rae, music Mika and Jordan, dialogue Mika and Lee.
- **Biggest risk:** the plan is mostly content for the rhythm side, while the roguelike side stays "pick a number".
- **Smallest version:** 3 relics that change a rule, each with a visible flash when it fires. Built on systems that exist: hold notes heal while held; while guarded, Perfects deal double but a Miss costs double; counter-attack notes you hit are reflected as damage.
- **Scope check:** relics, calibration and one-line dialogue are small and move toward v1.0. Music is required for v1.0 anyway. A daily seed (Rae) can be parked.
- **Dependency:** the village sits before the Sanctum, which needs area chaining, which is in Update 2.
- **Verdict:** Tweak first. Add rule-changing relics and a music plan to the roadmap before building the village roster. The self-playtest still comes first.
- **Ask real testers:** name one relic you have and what it does; which song do you remember; did any hit feel early or late?
