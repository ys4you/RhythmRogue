# (C) Save Files, Achievements and Unlocks

> Idea from Yesse, November 30, 2026. Status: unlockables and achievements built November 30. They compile, and the menu, First Blood and Flawless have been seen working in play mode; not played in full runs yet. Slot was Update 2; Yesse pulled unlockables forward (see [[04 System/(C) Decision Log]]).

## The idea

Save files plus Isaac-style progression. You die in the dungeon, and certain content is locked behind an unlock or achievement. Two parts:

- Achievements
- Unlocks

## What it adds for the player

- Goals beyond "win the run". Every achievement is a hint about something to try.
- New content shows up over time, so run 20 doesn't feel like run 2.
- Maps onto Steam achievements later with no extra design work.

## How it changes the backlog

The backlog had meta-progression as a Score currency spent on unlocks (Hades / Rogue Legacy style). Isaac has no currency: doing a thing unlocks a thing.

Claude's pick: drop the currency and go Isaac-style. One system instead of two, no grind, and every unlock has a reason behind it.

## Holes to watch

1. **Content is thin.** 9 relics, 8 events, 4 enemies, 1 area. Lock a third of that and a new player sees about 6 relics. Rule: the starting pool is a complete game on its own, and unlocks add variety on top. In practice most locked content is content made later, so the unlock list grows with content, not ahead of it.
2. **Playtesters never see locked content.** They play 2 or 3 runs. Needs dev console commands (`unlock all`, `reset profile`), and playtest builds can start fully unlocked.
3. **Seeds.** Two players with different unlocks get different runs from the same XXXX-XXXX code. Isaac accepts this. Simplest: accept it too.
4. **Stable ids.** `RelicData` only has `relicName`, which is display text. A save needs an id per unlockable that never changes, or renaming a relic wipes someone's unlock.
5. **"Save file" is three different things:**
   - Settings: already in PlayerPrefs. Leave as is.
   - Profile: unlocks, achievements, lifetime stats. This idea.
   - Mid-run save (Continue Run): RunState, map, HP, relics, RNG state. Much harder, its own task.
6. **Achievement bloat.** 15 to 20 meaningful ones beat 50 trivial ones. Each one should unlock something.

## Sketch

- `ProfileData` (Data): plain serializable class with a version number, unlocked ids, completed achievement ids and lifetime stats.
- `SaveService` (Core): JSON in `Application.persistentDataPath`. Write to a temp file then swap, keep one backup. The version field covers future migrations.
- `AchievementData` (Data, ScriptableObject): stable id, name, description, condition, and what it unlocks.
- Conditions use the same polymorphic pattern as `RelicEffectDef`: a small set of typed conditions (win a run, beat enemy X, full combo a fight, win with N relics, reach depth D).
- `AchievementTracker` (Core): listens on the EventBus, checks conditions, writes to the profile. Check `GameEvents.cs` for run end, battle won and relic acquired events, and add what's missing.
- Lockable content: `RelicData`, `EventData` and `EnemyData` get a stable `id` and `lockedByDefault`. Pools skip locked entries. `RelicPool.PickOptions` already builds an eligible list, so that's one extra check.
- UI: an Isaac-style unlock popup on the summary screen, and a simple achievements screen off the main menu.
- Steam: later. Local achievements first, Steam mirrors the same ids.

## Design: unlockables first (November 30)

Yesse wants unlockables built before achievements. Achievements plug in later by calling `UnlockService.Unlock`.

| Layer | Piece | Job |
|---|---|---|
| Data | `IUnlockable` | On content: `UnlockId`, `StartsLocked` |
| Data | `IUnlockState` | Read-only `IsUnlocked(item)`, what the pools ask |
| Data | `ProfileData` | Serializable: version and unlocked ids. Later also achievements and stats |
| Core | `ProfileStore` | Load and save JSON in `persistentDataPath`, temp file then swap, one backup |
| Core | `UnlockService` | Implements `IUnlockState`, `Unlock` and `UnlockMany` (save, publish `UnlockAcquiredEvent`), `ResetAll` |
| DevTools | Console | One `unlock` command: `unlock list`, `unlock <id>`, `unlock all`, `unlock reset` |

Same split as `IBattleContext`: interface in Data, implementation above it.

Defaults (Claude's picks, accepted by Yesse November 30 when he said to build it):

1. Relics and events only for v1. Enemies later, since a locked boss or empty enemy pool can break map generation.
2. Readable ids typed by hand (`relic.lucky_metronome`), checked by a **RhythmRogue > Validate Unlock Ids** menu that flags empty and duplicate ids and fills empty ones from the asset name.
3. Every relic and event gets an id now, locked or not.
4. Pools take a required `IUnlockState`, so a missed call site is a compile error.
5. `HashSet` in memory, `List` in the JSON (JsonUtility can't serialize a HashSet).
6. Static instance reset on `SubsystemRegistration`, like the Singleton base.
7. Locked relics only come from the pool. The validator warns if an event outcome grants a locked relic directly.

### Built (November 30)

- New: `Data/IUnlockable.cs`, `Data/IUnlockState.cs`, `Data/ProfileData.cs`, `Core/ProfileStore.cs`, `Core/UnlockService.cs`, `Editor/UnlockIdValidator.cs`.
- Changed: `RelicData` and `EventData` (unlock fields), `RelicDataEditor` (Unlock section), `RelicPool.PickOptions` and `EventPool.PickOne` (take `IUnlockState`), `EventOutcomeApplier.Apply`, `RewardPickScreen`, `ShopScreen`, `EventScreen`, `DevConsoleContext` (EventPool), `GameConsoleCommands` (`UnlockCommand`), `GameEvents` (`UnlockAcquiredEvent.UnlockId` is now a string).
- Save file: `profile.json` (plus `.bak`) in `Application.persistentDataPath`.
- Not built yet: unlock popup, collection screen, enemy locking, achievements.

Test plan: compile, run the validator, tick Starts Locked on one relic, check it never shows in rewards or the shop, `unlock <id>`, check it shows, restart play mode, check it's still unlocked, `unlock reset`.

Ship the next playtest build with nothing locked if you want results comparable with June.

## Example achievements (placeholders, not decided)

- Beat the High Priest: unlocks a new relic.
- Full combo any fight: unlocks a rare relic.
- Lose to the Cultist's counter-attack 3 times: unlocks a guard-focused relic (a pity unlock that also teaches the guard).
- See all 8 events across runs: unlocks a new event.

## Open decisions

1. Isaac model (no currency) replaces the Score currency? Claude's pick: yes.
2. The first version saves the profile only, and Continue Run is a separate task? Claude's pick: yes.
3. ~~Stays in Update 2, after the December 13 playtest? Claude's pick: yes.~~ Settled November 30: pulled forward and built, and the December 13 date was dropped (see [[04 System/(C) Decision Log]]).

## Player panel (2026-11-30)

Topic: Isaac-style achievements where every unlockable is an achievement, plus challenges (Yesse's example: "defeat the boss in x seconds"), viewable in Steam and an in-game Unlockables menu.

| Persona | Reaction | Notices it? | Buying / playing on |
|---|---|---|---|
| Mika, FNF fan | Like | Yes | No change, unless unlocks include songs or characters |
| Sam, Spire veteran | Love | Yes | More likely |
| Jordan, rhythm purist | Like, if challenges are skill-based | Yes | No change |
| Lee, casual Steam buyer | Like | Yes | More likely, if early ones are reachable |
| Rae, streamer | Love | Yes | More likely |

- **Real testers:** Wendy retried for 17 minutes without beating enemy 2, and her best moment was understanding the game, so early achievements would turn those runs into progress. Both testers didn't understand relics, so relic unlocks aren't a reward yet.
- **Biggest risk:** thin content. Roughly 10 entries with 9 relics and 8 events, and relics aren't understood yet.
- **Smallest version:** 10 to 15 local achievements: early milestones (first win, first event, first shop), unlocks for the locked relics and events, and 3 to 5 challenges, which reuse existing content. An Unlockables screen with a hint per locked item. Steam later (needs a Steamworks app and the SDK).
- **Timed challenges:** a rhythm game can't be played faster than the song, so phrase them in song terms ("before the final chorus") or use accuracy. Example from the systems: Last Stand skips its revive under 15% player HP, so "beat the High Priest without letting it rise" works.
- **Verdict:** Tweak first: keep it small, make challenges skill- or song-based, add Steam later. Yesse chose to build it now, since no playtest is scheduled.
- **Ask real testers:** what made you start another run after losing; can you say what one of your relics does; which of 10 listed achievements would you try first, and which feel impossible.

## Achievements built (November 30)

14 achievements, approved by Yesse from the draft list. Every unlockable has an achievement; challenges unlock nothing.

| Achievement | How | Unlocks |
|---|---|---|
| First Blood | Win your first fight | |
| Window Shopper | Buy something in the shop | Golden Touch |
| Hold the Line | Block 25 enemy notes with your guard up | Sound Barrier |
| On a Roll | Reach a 50 combo | Fever Pitch |
| Wanderer | Finish 5 different events | The Gambler's Skull |
| Sanctum Cleared | Beat the High Priest | Hard difficulty |
| Flawless | Win an elite fight with no misses | Gold Record |
| Not Today | Beat the High Priest without letting it rise | |
| Before the Final Chorus | Beat the High Priest before the last chorus | |
| Empty Pockets | Win a run without buying anything | |
| Unarmed | Beat the High Priest holding no relics | |
| Iron Ears | Win a run on Hard | |
| Perfectionist | Hit only Perfects through a whole chorus (at least 8 notes) | |
| Counter-Culture | Get through a counter-attack without taking damage | |

**How it works**

- `AchievementData` assets (in `SCO/Achievements`) hold an id, title, hint, condition and reward. `AchievementList` in `Resources` sets the order the game loads.
- A condition is either a lifetime stat reaching an amount (wins, shop buys, guard blocks, best combo, distinct events) or one fight meeting every ticked requirement.
- `AchievementFightTracker` (Battle) watches each fight: judgments per chorus, guard blocks, player damage during counter-attack bursts, and whether the boss revived. It reports a `FightFacts` when the fight ends. The shop and event screens report purchases and events.
- `AchievementService` (Core) keeps lifetime stats, checks every achievement after each report, and unlocks rewards through `UnlockService`. `ProfileService` holds the one shared profile both services save.
- Hard difficulty is an `UnlockFlag` asset at `Resources/Unlocks/HardDifficulty`. The main menu dims Hard until it's unlocked and shows the hint when clicked.
- UI: `AchievementToast` pops a banner on any screen. The main menu's **Unlockables** button opens `UnlockablesPanel` (two columns of 7; more achievements will need paging).
- Steam achievements are not built. The ids are ready to mirror later.

**Setup and test**

1. In Unity: **RhythmRogue > Create Starter Achievements**, then **RhythmRogue > Validate Unlock Ids** (expect 0 problems).
2. Console: `achievement list`, `achievement <id>`, `achievement all`, `achievement reset` (a fresh profile: also clears unlocks and stats).
3. Play: win a fight (First Blood toast), buy in a shop (Golden Touch unlocks), open Unlockables from the menu, click Hard (locked hint).

## Open after the build

- ~~**Flawless may be too easy.**~~ Changed November 30: it now needs an elite fight (`RequireElite`).
- **Check the rest in full runs.** Only the menu, First Blood and Flawless have been seen working.
- **Steam achievements** are not built. The ids are ready to mirror.
- **Paging** for the Unlockables screen once there are more than 14.
