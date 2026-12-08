# (C) Enemy Modifiers - Speed Trick Chaos

> **Parked December 5, 2026.** Worked out with Yesse, then put on hold. Not scheduled. Pick it up from here.

## Why

Backlog item: "More enemy types with distinct modifiers (Speed, Trick, Chaos)." Most fights still feel like the same enemy, and distinct enemies are what make map path choices matter.

Note: the December 1 player panel ranked rule-changing relics above more enemies. This still helps, it just isn't the top gap.

## Problems with the original plan

- **Speed as "a fast, dense song" repeats the Zealot problem.** The chart signatures (December 5) fixed "the Zealot is just the Acolyte faster". An enemy that is only denser gets the same complaint.
- **Trick as lane mirror is invisible.** The assembler already mirrors every fragment at random, so a mirrored chart looks like any other chart.
- **Chaos was never defined.**
- **Art and music cost more than code.** Every new enemy type needs a 32x32 sprite and ideally its own song.

## Proposal

| | What it does | Code | Art |
|---|---|---|---|
| **Speed** | Fragile and dense: low HP and a packed chart, so the fight is short and frantic. Kill it before the second chorus for bonus Beats; "Too slow!" when that window closes | Mostly config (`hpFlavor` about 0.5, `difficultyFlavor` up), plus one `IBattleContext` method to grant Beats | None if it goes on the Zealot (no modifier yet, already depth-gated) |
| **Trick** | "Vanish": during choruses, notes disappear just before the receptors, so you hit them by memory and the music. Warned a bar ahead, like Counter-Attack. Hard cut, no fade (8-colour rule) | Small: a hide zone on the player highway plus one `IBattleContext` method | New Sanctum sprite, or put it on elites |
| **Chaos** | Picks one existing effect per chorus (strikes back, vanish, speeds up) and announces which one | Small, mostly reuses the others | Fits elites or the High Priest's second phase |

**Vanish over a lane swap:** a swap moves receptors mid-song, which means changing where every note is drawn, and rhythm purists (Jordan) would hate it. Vanish is one rule, players get it right away, and it uses the Cultist's "the chorus is the danger" structure that players already learn.

## Build notes

- Modifiers only act through `IBattleContext`, which has no currency method yet, so the Speed bounty needs one.
- Speed: track the kill time in `OnEnemyWouldDie` (return false so the death stands). Deadline = start of the second chorus, from `Sections`.
- Trick: section-driven like Counter-Attack. Warn with `Announce` a bar before the chorus.
- Chaos: roll the effect per chorus with `context.Rng` so it stays deterministic per seed. Build it last, since it reuses the others.

## Order when picked up

0. The 3-run self-playtest (still the first task in Current Status). All three lean on Counter-Attack, which only Yesse has played.
1. Speed (one evening, including tuning)
2. Trick (one to two evenings)
3. Chaos (one evening)
4. External playtest round 2

## Open questions

- Trick: a new Sanctum enemy (needs a sprite) or elites?
- Chaos: elites or the High Priest's second phase?
- How many Beats the Speed bounty gives.
- Does vanish hurt readability too much? Run "player check:" on it before building.

## Mock-up

Interactive preview of all three modes (plus a "Play sloppy" toggle): `06 Attachments/(C) modifier-preview.html`. Open it in a browser. (Not in the vault: the file was never saved to the repo, December 8.)
