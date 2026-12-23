# Adventure progression • Levels 1–100

**Adventure PvE.** Spend training points in **B**. After the three guardian victories, open **F2** for contracts. [Open the hunt planner](progression/index.html) to compare builds offline. The planner starts with a level 40 Soul Reaper facing a Seal Magistrate. Changes stay in the page.

The [contract roster](../../game/scripts/adventure/ContractProgress.cs) and [training plans](../../game/scripts/adventure/TrainingPlanProgress.cs) are implemented. Mission descriptions give context for three combat waves at road intersections. All routes currently advance by defeating the pack. Story scenes, bespoke mission props and duration targets below are design goals. During a release the game uses the release’s scaling discipline. The planner models unreleased attacks.

**Keep the story world fixed. Let the player choose how dangerous a return trip should be.** A veteran should be able to clear the crossing in one swing. Taking a contract on that same road should bring out enemies with new tactics, a visible level and rewards worth the trip. Choosing a better build should never silently increase enemy HP.

## Why contracts begin at level 8

The opening already works well on paper. Three drills, three wins and awakening pay 140 XP, exactly level 3. The first ground finisher kills a fresh Bell Thief. At level 6 all four arts and six focus points are available. Keep those beats, free refunds, both saved builds and each origin’s separate journey.

The gap comes after that. [Journey](../../game/scripts/adventure/Journey.cs) grants 12 HP and 2 power per level up to 100. [Balance](../../game/scripts/adventure/Balance.cs) gives the three awakened regional mobs 72, 90 and 135 HP. At level 40 even an untrained two-handed first cut deals 117, enough to erase the first two. That is a good homecoming. It leaves very few opponents to practice against.

| Shortest guardian route | Cumulative XP | Level after clear |
| --- | ---: | ---: |
| Awaken | 140 | 3 |
| Clue, four Bell Thieves, Tollkeeper | 305 | 4 |
| Clue, four Fallen Guards, Warden Shino | 550 | 6 |
| Clue, four Dune Stalkers, Bone Choir | 875 | 8 |

This route excludes story gifts, origin completion, bounties and side activities. Level 100 costs 102,960 cumulative XP. At 300 XP per repeat of four Dune Stalkers and the Bone Choir, the remaining gap would take 341 clears. The cap needs a path of its own.

## Player roadmap

| Level | What changes for the player | What the opposition asks |
| --- | --- | --- |
| 1–2 | Choose a path, practice three actions and try the first two-point technique. | Read a 1.02 s warning. Finish a 42 HP thief in one clean string. |
| 3–5 | Awaken, complete the origin trial for release, learn art 3 at 4. | Leave the Tollkeeper’s echo and use an unsealed option against Shino. |
| 6–7 | Learn art 4. Compare two specialties against three techniques. | Bait the Choir’s three marks before spending 40 SP on a burst. |
| 8–19 | After all three guardians, open six contracts. Begin allocating training points. Try each region’s new enemy pair. | Recognize the support, isolate a threat and interrupt a dangerous cast. |
| 20–39 | Ten contracts. At 22 a specialist can invest eight points in one discipline and equip a signature. | Pick a priority when a ranged enemy covers a charging ally. Punish an elite’s recovery. |
| 40–59 | Ten contracts. At 46 the first discipline can reach 20. Try a second investment path or a hybrid. | Read a delayed follow-up, then commit to a counter or a full damage string. |
| 60–79 | Ten contracts. Unlock alternate signature effects through combat trials. Keep one equipped. | Handle two waves with a shared SP pool. Choose between a safer route and an optional named hunt. |
| 80–99 | Ten contracts. At 86 two disciplines can reach 20. Refine the remaining points for specific matchups. | Combine mechanics the player has already seen. Let good execution cancel a guardian attack. |
| 100 | 47 training points. Master all routes, earn appearance variants, challenge champion times and pursue clean clears. | Select level 100 rematches with a disclosed rule change. No further stat growth. |

The levels describe expected progress. Keep story gates tied to accomplishments. Players can tackle a newly unlocked contract early or return after earning more levels elsewhere.

## Build rules

Retain [focus and use-based mastery](training.md). Focus buys techniques at two points and contributes 6% damage per point. Ranks at 1, 5, 12, 25 and 50 uses add 2% each. Existing art perks at 5 and 15 casts, movement investment, faction choices and origin trials stay separate. A new weapon or stance keeps earned mastery.

Give **one training point every even level from 8 through 100**. Each saved build receives the full budget. A discipline takes up to 20 points. Points 1–10 give 2% each, 11–20 give 1% each. Add this to focus and mastery in the same damage calculation. The highest possible discipline bonus becomes 58% before origin and faction effects. Each attack uses just one category. A counter always counts as Hakuda.

| Discipline | Training affects | Signature at 8 invested | Alternate from a late trial |
| --- | --- | --- | --- |
| Zanjutsu | Ground basics, including bow strings | A ground finisher lets the next art interrupt an elite’s ordinary windup for 2 s. | A finisher holds a launched enemy near you instead of knocking it away. |
| Hoho | Air basics | Perfect dodge lets your next air opener close 4 extra metres within 2 s. | Perfect dodge leaves a decoy for 1 s. Committed attacks keep their aim. |
| Hakuda | Counters and half the training percentage as extra base HP | A party leader’s perfect parry protects the nearest ally within 4 m from that swing. Guests and solo players gain a 1 s ward. | A counter strips a frontal guard for 2 s, including for allies. |
| Arts | Damaging skills | Hitting with a linked art refunds 5 SP once per cast, with a 3 s cooldown. | A linked art pulls small enemies 2 m toward its target. Elites hold position. |

Equip **one** signature per build. Trials unlock alternatives permanently for that journey. Refunding below eight disables that signature. Keep refunds free between fights. Swapping cannot restore HP, spirit, charges or cooldowns. Preserve the current dodge floor of 4 SP and existing 100 SP maximum.

Counter healing uses the greater of 12 or 3% of base HP once per confirmed live counter. The ward heals the greater of 40 or 12% of base HP. Both are excluded from the planner.

### Five ways to play the same encounter

| Origin | Starting focus at 6 | What to optimize |
| --- | --- | --- |
| Soul Reaper | Zanjutsu 3, Arts 3 | Fire art 1, finish the string to reset it and link another cast. Trade heavy-cut damage for a more forgiving parry stance if the boss interrupts you. |
| Quincy | Arts 3, Hoho 3 | Bait a lane attack at range, dodge across it and fire Star Arrow down the lane. Reserve SP for an escape. |
| Hollow | Hoho 3, Hakuda 3 | Launch the support, dive away from its protector and counter the pursuit. Time the kill for a release reset. |
| Fullbringer | Zanjutsu 2, Arts 2, Hakuda 2 | Pull an enemy outside a tether, hit the group with a linked art and heal on counters. Give up peak damage for three techniques. |
| Arrancar | Arts 3, Hakuda 3 | Bait close attacks under Hierro, counter and line up a piercing Cero. Save 40 SP for the opening. |

### A breakpoint worth finding

Level 40, two-handed Soul Reaper, all four mastery ranks at 5, against a level 40 Seal Magistrate with 2,670 HP and a 118 damage primary hit. No release, faction bonuses, healing, guards or misses.

| Build | HP | Ground string | Counter | Hits to win with ground attacks | Unguarded hits survived |
| --- | ---: | ---: | ---: | ---: | ---: |
| Finisher, 17 Zanjutsu training | 608 | 778 | 331 | 11 | 5 |
| Finisher, 14 Zanjutsu and 3 Hakuda | 626 | 763 | 349 | 11 | 5 |
| Hybrid, 5 Zanjutsu and 4 in each other discipline | 656 | 662 | 391 | 13 | 5 |
| Counter, 17 Hakuda | 723 | 552 | 467 | 15 | 6 |

Moving three points into Hakuda keeps the 11-hit kill and adds 18 counter damage. Moving a fourth makes it a 12-hit kill. The counter build can survive another mistake and spends 4 SP per dodge against the finisher’s 10. A good build decision depends on how often the player can finish a string or earn a counter.

## Enemy stats and behavior

Author each contract at a fixed even level **T**. Show its enemies, suggested level, first-clear reward and any special rule at the board. Lock stats when the encounter starts. Returning to a lower contract leaves its difficulty intact. No stat reads from player equipment, damage history, mastery or party leader level.

Use the following solo reference for contracts only, with final values rounded to nearest integer.

- Base power is `P = 2T + 14`. Base HP is `H = 12T + 108`.
- The training budget is `B = floor(T / 2) − 3`. Reference string damage is `C = 4P × (1.25 + 0.01 × min(B, 20))`. This approximates a trained default string and stops adding a training premium after level 46.
- Enemy HP is `round(C × strings)`. Primary damage is `round(H × hit %)`. The warning is fixed in seconds. For opponents with multi-hit primaries, divide that damage across the sequence.
- For a contestable attack, start enemy strength at `round(P × 1.25)` for regulars, `round(P × 1.4)` for elites and `round(P × 1.5)` for guardians before the attack tier. Check the existing contest thresholds with each path. Always leave a movement answer.

The planner can place any of these twelve enemies at any contract level for testing. In the campaign, introduce each mechanic in isolation first.

| Realm and enemy | Role | Strings | Hit | Tell | Response and opening |
| --- | --- | ---: | ---: | ---: | --- |
| Karakura • Rail Skitter | Scout | 1.0 | 10% | 0.85 s | A rail sparks. Sidestep the committed rush or parry it. It skids for 1.2 s. |
| Chime Moth | Support | 1.3 | 9% | 1.15 s | A visible tether cuts ally damage taken by 25%. Strike the moth or draw its ally 8 m away. No stacking. |
| Crossing Brute | Elite | 4.5 | 22% | 1.25 s | A barrier rises for a frontal slam. Flank it or punish the 2 s recovery. |
| The Last Conductor | Guardian | 14 | 24% | 1.35 s | A second track lights up. Bait the first charge into a signal to cancel the next and expose the boss for 3 s. |
| Seireitei • Ink Sentry | Ranged | 1.2 | 12% | 1.00 s | A brush draws the shot. Move after aim locks or interrupt the stroke. |
| Gate Lancer | Frontline | 2.0 | 15% | 0.95 s | Spear lowers along a lane. Parry it or circle past the point. |
| Seal Magistrate | Elite | 5.0 | 20% | 1.10 s | A seal forms under the last caster. Leave the border or land a finisher to dispel it. |
| The Empty Standard | Guardian | 16 | 25% | 1.30 s | A banner repeats the thrust after a beat. Cut the banner or cross both lines. |
| Hueco Mundo • Salt Jackal | Scout | 1.1 | 11% | 0.80 s | A howl identifies the first attacker. Launch it or dodge toward its waiting partner. |
| Dune Cantor | Support | 1.5 | 12% | 1.20 s | A rising note marks a sand blast. Stagger the singer or leave the patch. |
| Glass Burrower | Elite | 5.5 | 23% | 1.25 s | Ridges converge. Jump or keep moving, then punish the exposed flank. |
| The Salt Crown | Guardian | 18 | 26% | 1.40 s | Three spires conduct a wave. Break one to open a lane or jump the ring. |

**Solo pack limits.** Start with two attackers, at most one ranged threat and one support. Offset damaging impacts by at least 0.65 s. Cap unavoidable overlap by scheduling at most 35% of reference life in any 1 s window. Delay the next windup if necessary. Show an off-screen cue before a ranged attack. Ordinary enemies can be launched. Elites resist repeated launches for 3 s after landing. Guardians resist displacement but have interruptible actions marked with a broken ring. Never require a particular origin or a perfect parry.

**Co-op.** Keep story credit at the existing 32 m range. Let the host run contract spawns, warning schedules, rewards and attack validation. Use the [core party profile](../../src/BleachRpg.Core/Progression/CoopAndProgression.cs) once on contract elite and guardian HP at 1 / 1.55 / 2.05 / 2.45 for one through four active players. Keep primary damage flat. On a disconnect preserve remaining HP percentage. Regular packs can add a flanker for three or four players. Leave the [Bell Eater’s damage scaling](../../game/scripts/adventure/RaidProgress.cs) and duels alone. Offer voluntary level sync when helping a friend, with a preview of the temporary budget.

## First playable contract • Last train out

At level 8, return to Karakura’s crossing after the Bone Choir. A stopped train blocks the route. Nao asks you to restore the signal before the last passenger disappears. Use existing streets and separate contract spawns from normal hunt credit.

1. **West road.** A lone Rail Skitter rushes along a painted line. It has 151 HP and hits for 20. The second line bends toward the signal box so the player learns where to stand.
2. **Platform.** A Chime Moth with 197 HP and an 18 damage pulse shields a second Skitter. Break the tether by striking the moth, pulling the Skitter away or baiting its dash. The signal turns amber.
3. **Crossing.** The Crossing Brute has 680 HP and hits for 45. Its barrier uses the same line cue, now wider. Make it miss, then burst during its recovery. The signal turns green. First clear awards the crossing bell appearance and opens level 10.

For the next five contracts use the Sentry and Lancer at 10, paired Jackals and Cantor at 12, Magistrate at 14, Burrower at 16 and Last Conductor at 18. The first guardian reuses the signal lesson. Reserve the other two guardians for later regional finales.

## Rewards and pacing

Keep `NextXP(L) = 20L + 40`. Offer 46 first clears at even levels 8–98. A complete contract pays `NextXP(T) + NextXP(T+1) = 40T + 100` on its first clear, including objective and kill credit. Starting exactly at level 8, those payouts reach 100 without repeating a contract. Extra XP from side content lets players get ahead. Keep alternate routes at the same tier under one first-clear flag.

| Contract | First clear | Repeat at 40% | What to look forward to |
| --- | ---: | ---: | --- |
| 8 | 420 XP | 168 XP | First appearance unlock and a new training point at 10 |
| 22 | 980 XP | 392 XP | First possible signature on entering the tier |
| 40 | 1,700 XP | 680 XP | Choice of two regional hunt routes |
| 98 | 4,020 XP | 1,608 XP | Cap and champion rematches |

Bank 20% for each of two checkpoints and 60% for the final objective. The first contract pays 84, 84 and 252 XP. Persist checkpoint receipts per journey and contract so abandoning or reconnecting cannot duplicate them. On death keep earned XP and retry the current encounter at full health. Do not pay story kills again for contract spawns. At cap replace XP with cosmetic progress. Give one guaranteed regional token per finish, a choice of appearance at three tokens and a title for a clean guardian clear. No random power roll gates progression.

Target 12–18 minutes per first clear, including exploration and recovery. That gives 9.2–13.8 hours of contract play. The broader 20–35 hour campaign goal still needs story, origin, raid and exploration content. If a tier only changes a number, combine it with a stronger mission and carry over the XP budget.

## Playtest priorities

1. **Check entry and recovery.** Play levels 8–12 solo and with a party. Retry a failed wave, leave and resume, then reload the save. Verify each player receives checkpoint credit exactly once, including when two players land a finishing blow together.
2. **Compare both training plans.** Switch plans at the same tier. Check the predicted ground hit count against the next guardian outside a release. Refund points up to the suggested limit and confirm the count holds. Repeat with level sync enabled.
3. **Test all five origins.** Try a new player, a hybrid, a specialist and an optimized release opener on three regional packs and the first guardian. Record time to kill, hits taken, uninterrupted finishers, SP remaining, deaths and retries.
4. **Tune the challenge.** Aim for 3–8 s per ordinary pack, 10–20 s per solo elite and 35–75 s per guardian in ordinary play. Target 70–85% first-try success on the first contract, 40–60% on a new guardian and at least 80% by the third try. If a boss dies before its tell, move the tell earlier. If players understand the mechanic but repeat it too many times, shorten the fight. Investigate if any path clears the same route over 20% faster across several encounters.

Run `node docs/design/progression/check.cjs` to check XP, legal presets, opening damage and 84,600 on-level comparisons across 47 tiers, 12 opponents, five paths, five builds and six uniform mastery settings. These checks cover deterministic damage breakpoints. They cannot establish real fight duration or win rates. The [sandbox model](progression/model.js) mirrors selected formulas and should be checked against the C# combat tests whenever the game changes.
