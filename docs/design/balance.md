# Adventure combat balance

## School damage budgets

[SchoolTests](../../tests/BleachRpg.Core.Tests/SchoolTests.cs) compares every school's pair at 100 power before discipline, faction or enemy scaling. A successful pair must fit between 390 and 750 damage for a shot animation, or 390 and 625 for a wave animation. Both can use the [eight attack shapes](schools.md#reading-a-school-card). Healing and ward schools give up part of their damage budget for survival. The [playtest table](playtests/README.md) also measures damage in a six-foe formation.

The 12-second check starts both techniques ready, without a stored opener. It counts casts allowed by each cooldown and awards the maximum number of conditional bonuses. This optimistic estimate omits movement, recovery, missed attacks, separate basic and core attacks, and competition for spirit. The single-foe ceiling is 1,800 damage for targeted finales and 1,620 for waves. Close-range Hakuda Duel and Blitz kits also stay under 1,650 because their primary discipline already grants health.

For example, Hornet Moon can land three Pinpricks and two empowered Thunder Lances for 1,545 damage in that window. The estimate allows an extra Pinprick with Quickdraw, bringing the ceiling to 1,680 for this rotation. Gold Pride can land three pairs for 1,752 damage if its foe is already at half health or lower and stays within 4 m. The [armor comparison](ability-research.md#why-the-assassin-needs-a-tradeoff) isolates the cost of protection on Hornet Moon. These budgets help catch outliers. They cannot predict survival, player timing or real party clear speeds.

## First hunt

At level 1, a full human ground string deals 10 + 13 + 21 damage before training bonuses. A fresh Bell Thief has 42 HP, down from 45. Landing the third strike now ends the fight. A human has 1.02 seconds to read a warning, up from 0.81 seconds. Nao's practice target retains the longer warning for repeat drills.

After awakening, town hunts switch to 72 HP. Untouched enemies receive the new maximum immediately. Wounded ones keep their remaining health and defeated ones respawn at the new maximum. A default two-handed Soul Reaper used to kill a fresh thief on the second hit, making it hard to land the finisher in the release trial. At level 3 a fresh thief now survives the first two unbuffed hits of every sword style and every other path. Ordinary threats return to 0.81-second warnings.

Seireitei patrols have 155 HP and Hueco Mundo patrols have 230. Hunters close faster beyond 4 m, flankers recover faster after a swing, and sentries deal the most damage. They keep the same warning times. Story guardians have 380, 860 and 1,440 base HP respectively. Wounded contract champions and elites sprint to close long gaps.

## Dread raid damage budgets

Each half has four 4.5-second openings. A solo fighter must average 1,445, 1,612 or 1,778 damage per exposed second across the three realms. Each extra fighter adds 15% effective health. Against the Hollow Hymn, two players need about 1,023 each and three need about 771 each. Missed seals cost health. Damage beyond the halfway gate cannot carry over.

[DreadRaidTests](../../tests/BleachRpg.Core.Tests/DreadRaidTests.cs) budgets two Quincy ground strings, two Star Arrows, Arrow Rain and Starfall per opening, with Nova every other opening. The specialist uses the finisher refresh for a third Star Arrow. The generalist has 30% damage bonuses and the specialist has 58%. Neither uses a trophy or release.

| Fighters | Estimated damage per half | Hollow Hymn target |
| --- | ---: | ---: |
| One level 100 generalist | 23,742 | 32,000 |
| One level 100 specialist | 32,910 | 32,000 |
| Two level 90 generalists | 37,416 | 32,000 |
| Three level 70 generalists | 39,384 | 32,000 |

These are ideal rotations with all hits in range, enough spirit and no missed inputs. They exclude movement, defense, latency and other builds. For a live check, record each player's damage per opening, seal failures, and time lost reaching the boss after a warning. Check melee builds in particular after the rotating shelters.

## Comparing grounded attacks

These calculations use 20 power at level 3, one uninterrupted three-hit ground chain and the sum of the three recovery times in `CombatFlow`. The Soul Reaper uses two-handed Kendo. The comparison excludes bonuses, release, arts, cancels, closing distance and missed hits. The rates describe potential damage per second against a durable target. Actual fights depend on movement, timing and build choices.

| Path | Previous damage/s | New strikes | New damage/s |
| --- | ---: | --- | ---: |
| Soul Reaper | 93.25 | 25 + 31 + 51 | 77.35 |
| Quincy | 62.61 | 18 + 22 + 37 | 66.04 |
| Hollow | 70.67 | 17 + 21 + 35 | 70.67 |
| Fullbringer | 74.19 | 17 + 21 + 35 | 74.19 |
| Arrancar | 64.43 | 19 + 23 + 39 | 71.49 |

The previous sword bonus added half the character's power on every hit before Kendo multipliers. Ground attacks now apply a percentage of each strike's damage, with one final rounding step. The bow trades some close-range output for 18 m of reach. Air strikes and counters use their own coefficients across all paths. LAN duels use separate damage rules.

Run `dotnet test tests/BleachRpg.Core.Tests --filter FullyQualifiedName~BalanceTests` to check the opening hunts, ground attack rates from level 3 to 100, air strikes and counters. For playtesting, compare each route's first three hunts and first guardian. Record how often a player gets to finish a chain, whether they recognize the warning and which art or defensive move they try next.
