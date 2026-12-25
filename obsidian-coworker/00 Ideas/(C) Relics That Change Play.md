# (C) Relics That Change Play

> Worked out with Yesse on December 19, 2026. Goal: relics as strong as Isaac's. Each one gives the player something new to do during the song and pays off with something you can see. Scratch and Ghost Notes are built.

**What works (the Cherry Bomb pattern):** you **earn** it, you **choose when**, and the payoff is **loud and visible**.

**Rejected:** Broken Drumstick (removes a lane: playing less is boring), Conductor's Baton (slow mode: too easy), Amp Stack (stored damage that a miss empties: not satisfying), Delay Pedal (an echo on every hit: just x2).

## Built

### Scratch (passive, December 19)
- **Rule:** while holding a note, tap an empty lane on the beat to scratch the record. Each scratch deals damage, more for every scratch in a row during that hold. An off-beat scratch misses the held note.
- **Choice:** how greedy to get during each hold.
- **Fair to the player (Yesse):** hitting other notes during a hold is never punished. An off-beat tap within 250 ms of a note on its own lane does nothing. An on-beat tap always counts as a scratch.
- **Numbers:** 3 damage, +2 per scratch in a row (streak up to 8), times the combo multiplier. Eighth-note grid from the held note's beat, 70 ms either way. All on the relic asset.
- **Test it:** `relic add scratch` and `dummy` in the dev console.
- **Still to do:** sound clips, and the small spinning record at the held receptor.

### Ghost Notes (passive, December 25)
- **Rule:** note heads dither away before the receptor, like osu!'s Hidden. You deal x2 damage.
- **Numbers:** fade from 3 to 1.5 units above the receptor. All on the relic asset.
- **Fair to the player:** hold bodies and forbidden notes stay visible.
- **Test it:** `relic add ghost` in the dev console.
- **Still to do:** icon, playtest the fade distance and damage, maybe a ghost tail and eyes later.

## Picked, not built

### Cherry Bomb (active)
- **Rule:** every 25 hits charge a bomb, shown next to the lanes. Press all four lanes at once to throw it: every note on screen blows up and counts as a Perfect, and the enemy takes a big hit.
- **Choice:** save it for a hard burst or spend it now.
- **Tech:** don't fire when a real 4-note chord is at the receptors. Blown-up notes count as Perfects, so a Perfect Pitch stays possible.

### Tape Rewind (active)
- **Rule:** within 2 beats after a miss, press all four lanes: the tape rewinds 2 bars and you replay them. The miss is erased.
- **Choice:** spend it on this miss or keep it for a worse one. Can save a Perfect Pitch.
- **Feedback:** rewind lines on the CRT, a tape squeal, the music jumps back.
- **Tech:** keep a small snapshot per bar (HP, guard, combo, enemy HP, judgments, song time) and restore the one from 2 bars back.

### Sampler (active)
- **Rule:** press all four lanes to record the next bar you play. Press again later to play it back: the recorded hits replay as ghost hits and deal their damage again.
- **Choice:** record a dense, clean bar for a big payback.
- **Proposal:** the playback runs on top of the chart, so the player keeps tapping.

### Ricochet (passive, high risk, high reward)
- **Rule:** a Perfect flies back up the highway and comes down a bar later as a gold bonus note in a random lane. Hit it for bonus damage; missing it counts as a miss.
- **Yesse's worry:** players shouldn't stop having to tap themselves. So every bonus note still has to be tapped.
- **Proposed limits:** a bonus note can't bounce again, only lands in a free spot, and there are at most 2 on the highway.

## Not decided

- **Active relic slot (proposal):** Cherry Bomb, Tape Rewind and Sampler as active relics, like Isaac's spacebar item. Hold one at a time, hits charge it, the four-lane press fires it. A new one replaces the current one.
- **Loose ideas:** Mic Drop (finish an enemy under 20% HP), Fuse Notes, Encore Curtain (an earned revive), Heckler, Freestyle, Feedback, Glass Baton, Hype Man, Pay the Piper, Backstage Pass, Skip Track.

## Related

- [[00 Ideas/(C) Rewards for Clean Play]] (relic upgrades, Encore tokens)
- [[00 Ideas/(C) Brainstorm 2026-12-14 - Mayor, Story and Relics]] (the first rule-changing relic ideas)
