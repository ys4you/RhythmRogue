# (C) Rewards for Clean Play

> Ideas from December 19, after fight grades and the "relics only on a Perfect Pitch" rule were built. The heal and the Encore tokens are built since (marked below), the rest isn't. "Yesse" lines are his own direction; the rest are open options.

## Where things stand

- Every win pays Beats, with a bonus by grade (S+ to D).
- A relic pick after a fight only comes with a **Perfect Pitch** (every note Perfect). The bar is `relicRewardTag` in `Resources/Configs/DefaultGrade`.
- A **Clean Take** (no misses) or better heals 10% of max HP (built December 19).
- **Encore tokens** (built December 19): 25% drop chance on a Clean Take or better, events can give them, spent to reroll the relic pick. Still to do: sell them in the shop and let them reroll the shop stock.

## Ideas to place somewhere

**Relic upgrade**
- Upgrade one relic you own: a stronger effect, or a second effect. You choose which relic, so your build grows. Very Isaac-like: few relics that get strong.
- Yesse: a nice option for an **event** or somewhere else, not as the Clean Take reward.
- Fits the December 14 idea that rest sites could offer heal *or* upgrade a relic ([[00 Ideas/(C) Brainstorm 2026-12-14 - Mayor, Story and Relics]]).
- Cost: every relic needs an upgraded version, and that grows with every new relic.

**Encore token** (relic pick reroll built December 19, see [[03 Done/(C) Shipped Systems]])
- A token that rerolls a reward pick or the shop stock, or adds a 4th option to the next pick. Better choices without handing out more relics.
- Yesse: a nice **shop item**, also something an **event** can give, or a **chance to drop on a Clean Take**.

**Small heal** (built December 19)
- A win with a Clean Take or better heals 10% of max HP, capped at the HP you're missing. Tunable in `DefaultGrade` (`healTag`, `healPercent`).
- Yesse: a nice way to reward good play.

## Other options from the same talk

- **Relic shards:** a Clean Take gives 1 of 3 pieces ("record shards"); three open a normal relic pick. A Perfect Pitch still gives a pick straight away.
- **Streak:** three Clean Takes in a row open a relic pick; a fight with misses resets it.
- **Smaller pick:** a Clean Take offers 2 commons right away.
- **Shop coupon:** the next shop relic at half price.
- **Momentum:** a boost for the next fight only (a shield charge, a wider Perfect window).

## Related

- [[04 System/(C) Decision Log]] (December 19 rows on grades and relic rewards)
- [[00 Ideas/(C) Roadmap and Backlog]] (Grades, later steps)
