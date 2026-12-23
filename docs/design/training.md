# Adventure training and builds

The first trial should teach a move the player will use in the next fight. The first build should change what the player wants to do after a hit. These are design goals for this slice. Player preference still needs playtesting.

## What informed the design

| Reference | Mechanic worth testing | Adventure implementation |
| --- | --- | --- |
| [God of War Ragnarök — Santa Monica Studio’s Skill Labors guide](https://blog.playstation.com/2022/11/08/10-gameplay-tips-for-god-of-war-ragnarok-power-levels-skill-labors-armor-set-bonuses-and-more/) | Using a skill advances a visible counter and eventually opens a customization slot. | Show progress on each successful action. Award the first rank immediately. Use broad disciplines so changing form or sword style keeps the benefit. |
| [Cyberpunk 2077 — Update 2.0, Perks & Skills](https://www.cyberpunk.net/en/news/49060/update-2-0) | Skill milestones give passive benefits. Players can refund individual perks and choose abilities that change how they play. | Keep earned mastery separate from spendable focus. Put a technique at two points so players can try it early, even in a discipline they seldom use. |
| [Diablo IV — The Armory](https://news.blizzard.com/en-us/article/24167111/master-the-occult-in-season-of-witchcraft) | Players save and swap builds in town. | Two free builds make it easy to compare a familiar setup with an experiment. Allow changes between encounters and at Nao. Keep one shared mastery history. |

## Pacing and tradeoffs

- **First trial.** Three distinct drills give 45 XP in total. Three victories give 60 XP. Awakening adds 35 XP. With no other rewards, those 140 XP reach level 3 exactly. A player can skip the air strike or block. The practice Hollow gives the first rank once per discipline and never advances the kill count.
- **First technique.** A path grants one focus point. Level 2 opens the first two-point technique. At level 4 a player can pair two techniques. At level 6 all six points are available alongside the final art. Level-based HP and power continue through level 100.
- **Specialist or hybrid.** Two disciplines at three points each give 18% extra damage in both categories. Three disciplines at two each give 12% in each and a third technique. Mastery adds 2% per rank on top. A single hit belongs to one damage category, with counters taking priority over aerial and grounded basics.
- **Sustained growth.** Mastery ranks arrive at 1, 5, 12, 25 and 50 uses. A sweep gives one use on contact regardless of enemy count. Hoho cuts dodge cost by 1 SP per rank and 2 SP per point, down to 4 SP. Hakuda grants 4 max HP per rank and 12 per point, up to 56 extra HP. Swapping builds cannot refill health.
- **Scope.** Progression is local to adventure mode. LAN duels keep their existing damage, life and dodge costs. Old saves keep their trial count and receive unspent focus based on level. Prior move usage cannot be reconstructed.

## What to test with players

1. Watch a new player choose a path and complete three drills without coaching. If they repeatedly press E or miss the air attack, check whether the remaining objectives and F practice cue are clear.
2. Compare Zanjutsu 2 + Arts 2 with Hoho 2 + Hakuda 2 on the same guardian at the same level. Track time, damage taken, successful technique triggers and which build the player wants to repeat. The offensive build rewards timing a shot after a finisher. The defensive build rewards staying close enough to counter.
3. Check whether any discipline reaches rank 5 before another sees its first use. Count opportunities to block and dodge as well as successes. Enemies interrupted by long combos may leave few chances to practice defense. Tune the individual thresholds if that gap persists.
