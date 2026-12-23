# Release playtest results

[Run the Godot fixture](../../../tests/SchoolArena/README.md) to repeat the formation and moving encounters.

Three GPT-6.2 Sol teams reviewed the [69 Soul Reaper schools](blades.md), [40 Quincy and 27 Fullbringer schools](bows.md), and [26 Hollow and 47 Arrancar schools](masks.md). Their isolated rule simulations checked whether each bonus could be earned. The Godot passes below checked the integrated game. Both used scripted inputs. No human ratings or network latency measurements were collected.

## All 209 schools in Godot

[Download the school-by-school results](arena.csv). Each row includes the opener action, two attack shapes, optional follow-up and combat measurements. The [regression test](../../../tests/BleachRpg.Core.Tests/SchoolPlayTests.cs) samples actual hit positions on a grid. All 209 combinations of opener movement or control, two sampled footprints and follow-up are distinct without using names, colors, stats or damage. Individual mechanics are shared.

The headless Godot 4.8 run used a level 43 character at 100 power with a full release and six durable foes on Karakura’s north road. Each opener hit a live target. The test advanced movement and hit reactions for 20 ticks at 60 Hz and tried one extra press where available. **All 112 recasts activated.** The other 97 entries use automatic follow-ups. The gap column measures distance to the original reference foe after this step. A sweep can choose a nearer primary.

For a repeatable coverage comparison the test reset the pack positions and health before each finale. Every finale hit. The damage columns sum actual damage to all foes in that formation. The test did not force every conditional bonus, so the combined values measure that specific encounter, not maximum damage or DPS. The median is the middle sample, using the higher one for even counts.

| Race | Pairs cast | Recasts used | Median combined damage | Largest combined hit pair |
| --- | ---: | ---: | ---: | --- |
| Soul Reaper | 69 | 40 | 1,034 | 1,506 · Ember Compass |
| Quincy | 40 | 23 | 1,056 | 1,405 · Great Voice |
| Hollow | 26 | 11 | 1,083 | 1,539 · Ivory Hunter |
| Fullbringer | 27 | 16 | 1,038 | 1,238 · Skull Glove |
| Arrancar | 47 | 22 | 1,078 | 1,491 · Cannon Arm |

## Moving encounters

Seven additional sequences used the normal physics loop, active enemy movement and no repositioning between the two hits. Each started in release, with no lock-on. The final column gives primary damage at 100 power. All seven earned the intended bonus.

| School | Input and behavior | Range at finale | Finale |
| --- | --- | ---: | ---: |
| Hornet Moon | Mark at 3 m. Let the kickback carry the player out and fire at the marked target. | 5.07 m | 570 |
| Great Voice | Open at 3.75 m. Stay grounded and fire after recoil. | 7.22 m | 462 |
| Sky Runner | Open at 3.5 m. Press the opener again to retreat before firing. | 8.89 m | 412 |
| Deep Angler | Lure at 8 m. Reel in the foe, advance and bite. | 1.80 m | 452 |
| Storm Boots | Kick at 3.5 m and drop the heel while airborne. | 3.25 m | 325 |
| Pocket Room | Bind, wait for the trap and finish when a second foe enters at 1.7 m. The mark kept priority. | 3.33 m | 345 |
| Blue Prowler | Lunge, feint sideways and sweep before the two-second limit. | 3.28 m | 331 |

## Changes prompted by testing

- Restored mark priority on aimed finishers without lock-on. Explicit focus still takes precedence.
- Preserved single-target pressure on Hornet Moon, Stolen Face and Seed Earrings. Reduced Plum Spark and Bare Steel burst. Spread less damage across crowds with Wolf Arsenal and Rain Shark.
- Removed Quickdraw from short-cooldown outliers including Sawtooth, Bare Steel, Fish Spines, Lucky Charm and Split Jaw. The [12-second check](../../../tests/BleachRpg.Core.Tests/SchoolTests.cs) now includes the potential one-second refund.
- Limited secondary targets to four, or two for forks. They share a ceiling of 120% of primary power before rounding, ambush and enemy-specific modifiers. Ordinary enemies can be launched, pulled or bound. Heavyweights and contract elites resist those effects.

The tests cover reach, steering, conditions, cooldowns, hit selection and damage limits. Human play is still needed to judge how quickly similar kits can be recognized, how satisfying the inputs feel and how the timing holds up in a real network party.
