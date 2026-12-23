# Movement in adventure mode

## Reference and design choices

[Kubo’s Klub Outside answer 685, translated by Anime Explained](https://www.animeexplained.com/explained/zanpakuto-and-schrifts-work-the-same-way-bleach-klub-outside-qa-600-700/), distinguishes Shunpo’s physical training, Hirenkyaku’s control of reishi and Sonído’s change to the user’s own reishi. [Neoseeker’s Hohō overview](https://bleach.neoseeker.com/wiki/Shunpo) describes creating footholds underfoot and covering distance in as few steps as possible.

The game translates those ideas into a fast approach, a steerable glide and a decoy. The [project design](gdd_master.md) assigns Sonído afterimages to Arrancar. Adventure mode currently gives this technique to the awakened Hollow path. Distances, timings and costs are tuning choices for this game.

## Movement builds

Open **N** for the movement sheet. Movement XP belongs to the active journey and both combat builds use the same movement choices. Awakening grants one point. Each new rank grants another. Each branch accepts three points, so a Grandmaster can maximize two of the three branches. Refunds are free out of combat. The preview shows the effect of each change before equipping.

| Rank | Total XP | Sprint | Travel | Travel step | Chain | Style unlocked |
| --- | ---: | ---: | ---: | ---: | ---: | --- |
| Untrained | — | 9 m/s | — | 4.37 m | 1 | — |
| Novice | 0 | 12 m/s | 18 m/s | 8 m | 1 | Elegant |
| Apprentice | 20 | 15 m/s | 28 m/s | 12 m | 2 | Predatory |
| Adept | 60 | 18 m/s | 40 m/s | 18 m | 3 | Acrobatic |
| Expert | 140 | 22 m/s | 55 m/s | 25 m | 4 | Disciplined |
| Master | 260 | 26 m/s | 75 m/s | 35 m | 5 | Effortless |
| Grandmaster | 450 | 30 m/s | 100 m/s | 50 m | 7 | All available |

These are individual ceilings. Velocity raises sprint and travel speed, improves acceleration and reduces exertion per meter. Control grants wall running and rebounds, stronger braking and ascent, then sustained air walking. Footwork increases step range and chain length, enables pursuit, reduces chain costs and finally shortens the delay between steps. Fullbringers start with a two-step minimum and wall movement.

Each Hohō rank contributes 10 XP. Fast travel gives 1 XP per 100 m of actual horizontal movement above 7 m/s. Chained steps, pursuit against live opponents and 8 m of wall running award 3 XP with a shared four-second cooldown. The solo circuit gives 15 XP for finishing, or 30 XP for finishing within 36 seconds. The timer starts at the first ring. Personal bests are saved separately for each realm. Press **Backspace** to cancel.

## Traversal

Hold **Shift** for 180 ms to sprint. Running for another 280 ms outside combat enables high-speed travel. Exertion pays for bursts, wall runs and aerial footing. A depleted reserve recovers to 35 before bursts resume. Ordinary sprinting stays available. Taking a hit briefly restricts travel, but an enemy starting a windup as you pass does not stop your run.

The playable bounds extend 1,024 m in each horizontal direction. The central quest district stays loaded. Surrounding blocks stream as you travel. The flight ceiling is 100 m above the world origin. The HUD shows clearance above the surface below you, including rooftops. In co-op, both players should use the updated build to see flight poses above the old 40 m limit.

## Flight

After awakening, press **F** to take off or catch a fall. A short lift clears the ground before settling into a [hover](../flight-hover.png). Press **F** again to drop. Outside combat, you can catch yourself again after a quarter second. Nao keeps F for the practice attack. Double Space still gives a separate short foothold for aerial footwork.

| Input | In the air |
| --- | --- |
| WASD | Cruise at sprint speed. Look around without changing altitude. Release to hover. |
| Space / Ctrl | Rise or descend. Hold Ctrl through the landing to slow near the surface and touch down. |
| Hold Shift + W | [Boost](../flight-boost.png) along the camera direction. A small range near the horizon keeps you level. Space and Ctrl override camera pitch. |
| Tap Shift outside combat | Step along your sightline. Add Space or Ctrl for a diagonal step, or use either alone with Shift for a vertical one. Each step shares one distance budget across all three axes. |
| Tab, then W | Approach a locked enemy and ease toward their height. Strafe to circle without changing height. |

Takeoff costs 10 exertion. Hovering and cruising are free outside combat. Boost uses exertion for speed above cruise in any direction. A depleted reserve brings you back to cruise until it reaches 35. Velocity raises cruise and boost speed. Control makes turns tighter and boosts cheaper. The **N** menu previews climb speed and spirit cost. Footwork extends aerial travel steps and chains.

In combat, takeoff costs 10 SP. Flight replaces regeneration with a drain of 10, 8, 6 or 4 SP per second at Control 0–3. The first two aerial basics hold you up. A finisher, an unguarded hit or running out of SP ends flight. During combat the foothold renews on landing. Duels keep their existing rules.

## Aerial boss fights

Realm and contract guardians respond to a climb above 1.75 m. Once engaged, they can pursue up to the flight ceiling. A burst reaches 52 m/s for 0.24 seconds, with 0.82 seconds between starts. They slow down at striking distance. Break pursuit by getting 48 m away horizontally or leaving the 72 m area around their spawn. Regular enemies, patrols and contract elites can still be launched by a hit.

In solo fights, realm guardians commit to a marked point in space. Their airborne attacks recover 24% faster, with the original warning time. Skyfall can start from the ground or intercept a descent. The boss hangs over the mark, then dives in the final 38% of the 1.06-second warning. Step outside the 3.15 m circle or change altitude by more than 2.25 m. A miss gives 1.15 seconds to punish for 20% extra damage.

With Footwork, a perfect dodge or parry against a flying boss opens a **W + Shift** pursuit for 0.96 seconds. The 9–15 m range depends on your investment. Follow with **LMB**. Your finishing swing reaches the boss before you start falling.

Co-op realm bosses use their existing circle and ring attacks in the air. The Bell Eater follows the nearest participant vertically during the exposed phase and locks the next wave at that height. Return to the ground to activate the seals. Party members need matching builds for the raid height update.

### Launch, pursuit and slam

An unguarded close-range launcher sends the victim up to 7.5 m above the higher fighter. The attacker flash steps into range from 0.16 to 0.33 seconds. Two hits at 0.49 and 0.76 seconds briefly lift the victim. At 1.08 seconds the overhead blow drives them toward the surface below, including rooftops. The attacker follows down. **Shift** spends a normal step to escape from the start of the chase until the overhead blow. **RMB** can break the chain by guarding a follow-up.

Players can buffer **Space** during a basic attack against a staggered boss. The attack must connect. Perfect parries of solo guardian launchers, signature shield breaks and exposed contract or raid bosses qualify. A missed attack alone leaves a damage opening. Both directions require a clear path, a gap of at most 5.5 m and at least 4 m below the flight ceiling. Boss launchers have a six-second cooldown and player launches have a five-second cooldown per boss.

In co-op the host authorizes a single exchange after a confirmed hit. Other players can keep fighting. A shield phase, knockout or blocked path interrupts the sequence. [Watch both directions in a scripted Godot fight](../launch-combo.mp4).

## What a step does

- **Shunpo** covers most of its distance early. A forward step toward a locked target reaches 8 m. Against a stationary target it stops 1.6 m away when in range.
- **Hirenkyaku** accelerates and brakes smoothly. Without a lock, WASD turns the glide at up to 8 radians per second. A reishi ring marks the rider’s footing.
- **Sonído** leaves a translucent copy of the departing pose for 320 ms. Engaged regular foes face and pursue that spot. Damage still checks the player's actual position. The final 130 ms of the feint grant no dodge protection.
- **Lock-on** sets the path at takeoff. Side steps arc up to 90 degrees around that point. Forward steps already within 1.95 m flank right. Diagonals and retreats travel straight. At less than 0.75 m the camera provides a stable direction to escape an overlap.
- **Air step** catches the current height on the second Space press. Hold to rise, release to hover and hold Ctrl to descend. The initial catch costs 10 exertion outside combat or 10 SP during combat. Control reduces upkeep. The combat window lasts 650–1,100 ms. Attacking ends support. Only a real landing resets aerial combos. Enemy warning planes follow the elevation of the attack.
- **Pursuit** opens after a launch or finisher against a surviving ordinary foe. Press W + Shift within 0.7–0.9 seconds to intercept. Footwork determines the 9–15 m reach. Ordinary locked approaches share one distance budget across all three axes. In combat, hold Space or airborne Ctrl before pressing Shift to step 5 m up or down.

All steps use the existing 190 ms dodge window. Chain steps have a 320 ms delay, 240 ms for an opening Bringer Light or 220 ms at Footwork 3. A full chain has a 680 ms recovery. A travel step costs 8 exertion. Combat uses the Hohō-adjusted SP cost. Each follow-up adds 2 to the cost, reduced to 1 at Footwork 2. Duels retain the 1 s cooldown, 15 SP cost and 4.37 m displacement. Movement goes through the character controller in 60 Hz increments. A blocked step loses the blocked distance.

## Playtest

1. At Nao’s practice Hollow, lock on and alternate **A + Shift** and **D + Shift**. Check that a sword strike still reaches after circling. Press **F**, step just before impact and follow with **LMB** to check the counter.
2. Back up along a clear lane. Try **W + Shift** from 9 m as a Soul Reaper. Repeat toward a wall and check that collision stops the step.
3. As a Quincy, unlock and switch from **W** to **D** during a step. Repeat while locked to compare the committed approach.
4. As a Hollow, draw a regular enemy away from Nao, then step sideways. Check where the enemy turns while the silhouette fades. Repeat near a boss.
5. Jump, release Space, then hold it again near the apex. Test an early release, a dash, an air attack and a second attempt before landing. Confirm that support returns on the next jump.
6. Select **N → Start course**. Follow the rings, rise for the third timed gate, then dive back to street level. Reopen the sheet after reloading to confirm the best time and XP.
7. Compare a Grandmaster with Velocity 3 and Footwork 3 to the same character with Control 3 in place of Footwork. Try a long road, a rooftop approach and a wall rebound. Check that the combat build still has its original focus points.
