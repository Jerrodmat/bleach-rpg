# Soul Reaper release playtest

## Method

A local .NET harness exercised all 69 schools using the Adventure catalog, sequence logic, counter timing, damage calculation, splash footprints and co-op technique validation. Each school was tested against an ordinary and a heavyweight target profile. The heavyweight profile ignored pulls and knockback. Both traces checked a valid setup and an expired setup. Host checks accepted both moves with the correct variant and rejected finales outside release.

The spacing traces used a 0.28-second cast recovery, unobstructed movement at 5 m/s and scripted opportunities for counters, core arts and targets at low health. Four three-neighbor formations sampled splash damage in a line, fan, surround and clump. The 12-second damage estimate starts both moves ready and credits every possible pair without counting damage from basic or core attacks. It is an upper bound for the authored cooldowns before equipment and school tricks. The harness approximates movement and enemy behavior. It does not measure animation readability, terrain collision or party latency.

## Results

- All 69 schools completed the modeled pair against both target profiles, and all expired setups lost their bonus. The catalog went from four shot/wave combinations to 69 distinct combinations of opener movement or control and the two hit footprints. The route uses all 14 optional follow-ups.
- At 100 power, successful primary-target pairs dealt 405–739 damage. The 12-second single-target estimates were 810–1,770 damage and 74–111 SP in cast costs. Passing Needle reached the top of that estimate with a modeled range change of 6 m after its opening lunge if the optional retreat was skipped. Rain Clinic reached the low end and can restore 80 HP before scaling across four casts.
- Changing Plum Spark’s finale from 305% to 280% moved its estimate from 1,761 to 1,662 damage. It still rewards keeping a marked target close to its neighbors while the fuse runs. Changing Bare Steel’s finale from 340% to 325% moved its estimate from 1,770 to 1,713 damage. It still rewards an immediate, short-range follow-up after the lunge.
- Hornet Moon retains two single-target attacks. The opener kicks the caster back, setting up Thunder Lance from farther out. A second Pinprick requires returning to close range and offers a separate choice once its cooldown is ready.
- Iron Globe and Bear Print can re-enter close range after sending ordinary targets away. Spiral Pool and the other Pursuit schools vault so the player can finish in the air.
