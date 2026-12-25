# (C) Run Structure and Area Alternatives

> Worked out in chat on December 20, 2026. No code changed. "Agreed" means Yesse picked it, "Idea" means suggested but not picked. Decisions are also in [[04 System/(C) Decision Log]]. What each area needs to build: [[04 System/(C) Area Checklist]].

## In short

A run is a few steps, and each step has a story role. Like Isaac's alt floors (Basement, Cellar, Burning Basement are all "stage 1"), several areas can fill the same role. Which one a run gets is random or the player's choice, and alternatives unlock over time. The story works whichever areas a run gets, because the story beats live in the roles, not in one specific area.

## Agreed

- **Many areas, more than one run can visit,** so players want another run (Yesse).
- **Runs branch between areas** once there are enough of them. Fixed order (village, then Sanctum) until then.
- **A run takes 30 to 60 minutes;** one area can take a long time.
- **Isaac-style alternatives:** a run should not always start in the village and end in the same area. Every role gets alternatives (Yesse).

## The roles (idea)

| Step | Story role | Areas |
|---|---|---|
| Start | A calm place that hasn't noticed anything is wrong | The village. Ideas: a harbour town (sea shanties, a lighthouse keeper as boss), a mountain town (snow, bells) |
| Middle | The world starts to feel that something is wrong | The Sanctum, plus later areas (candyland and the dream area are only ideas). The player picks here |
| Last before the glitch | Where the leftovers of your runs pile up | Ideas: the Archive, a junkyard, a graveyard |
| Final | The glitch | Fights with the areas visited this run ([[00 Ideas/(C) Glitch Final Boss]]) |

The village already fits the start role: it stands on its own and doesn't lead into the Sanctum ([[01 In Progress/(C) New Area - Village]]).

## The last step: three reactions to the same leftovers (idea)

The world inside the machine doesn't know it's a game. To it, the memory leak looks like things that don't belong turning up: objects from your past runs, wrong colours, off notes. Each last-step area reacts to them differently:

- **The Archive keeps them.** A huge old library where scholars collect and study the strange objects. It's the in-world version of the machine's memory. The collection grows with your runs (needs save data), so the area stays fresh even though some version of the last step is visited every run.
- **The junkyard throws them out,** but they never leave. In programming, a memory leak is memory that never gets cleaned up (garbage collection), so trash that never gets hauled away is the same problem inside the world.
- **The graveyard buries them.** Every run you lost becomes a grave.

Ties to the glitch: its body is tile chunks from the areas you played, and the last step is where those leftovers are kept. The glitch can assemble itself from them when it breaks out.

Keep it subtle: the people in these areas are wrong about what the objects are (relics of an old civilisation, omens). Only the player knows they came from their own runs. Otherwise the area explains too much and the "something is wrong and the game hides it" feeling is lost.

Archive notes from the same chat (worked out further in [[00 Ideas/(C) New Area - Archive]]):
- Music: chamber music, harpsichord or a music box.
- Palette: dusty greens and parchment (superseded December 20: too close to DMG4EVR; see [[00 Ideas/(C) New Area - Archive]]).
- Gameplay ideas: a "Silence please" boss gimmick (the music drops out for a few bars and you play by the arrows and a soft tick), an archivist who records a bar you played and throws it back at you later.
- If the cult-worships-the-glitch idea stays: the village ignores the leftovers, the Sanctum makes them holy, the Archive studies them.

## How areas get picked (idea)

- **Start:** random among the unlocked starts. Early runs always start in the village, so new players learn in one place.
- **Middle:** the player chooses at the area transition. This is the branching. Needs a choice step between areas (new code; today the village leads straight into the Sanctum).
- **Last:** random among the unlocked ones.
- **Unlocks:** new alternatives come from achievements, like Isaac. Fits [[01 In Progress/(C) Save Files, Achievements and Unlocks]].
- Bonus: every combination gives a different glitch fight, since it uses the areas you visited.

## Scope

Every alternative is a full area ([[04 System/(C) Area Checklist]]). For v1.0: one area per role plus a single alternative somewhere is enough to show the system works. More alternatives can come in updates after launch.

## Open

- Which areas fill each role, beyond the village and the Sanctum.
- Is the last step random, or earned by how you played (Isaac's alt path needs special actions)?
- How many middle steps a run has, once one area has been timed against the 30 to 60 minute target.
- Story tone, still open from [[00 Ideas/(C) Brainstorm 2026-12-14 - Mayor, Story and Relics]].

## Related

- [[00 Ideas/(C) Glitch Final Boss]]
- [[00 Ideas/(C) Roadmap and Backlog]]
- [[01 In Progress/(C) Area Transitions]]
