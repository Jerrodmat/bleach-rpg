# Solo Tollkeeper: one readable lateral response

Opt in with `--toll-volley-reangle`. Disabled by default.

When the player actually escapes a late post-signature Threefold Volley between
its fixed warning lanes, the solo archer may commit to one visible lateral
re-angle during the *existing* 0.6-second gap after the full exposed punish
window. No new attack, resource, chip damage, audio, reward or attack clock.
The one-shot response is canceled by accepted player damage, a close approach,
cover, guard, airborne state, priority movement or disengagement; it cannot
move through a physical blocker, bank the observation or repeat the step.

Verified in actual Godot 4.8 native encounters: five pristine baseline and five
opt-in cases, plus four real armed-then-cancel candidate cases. The positive
case traveled 1.7m after the full opening and preserved original 2.267s rest,
next Skyfall 1.06s tell and 26 damage, health, coins and XP. Outside the volley,
early phase, chase and physical side-wall produced no additional motor.
A real paid ranged hit canceled with 1.450s of the exposed window remaining;
actual jump, held guard and inserted LOS blocker also canceled, without a
second motor. The inserted wall is test fixture geometry, not the authored map.

Reproduction: copy the .cs and .tscn in this directory to the disposable
SchoolArena integration fixture locations (game/scripts/adventure and
game/scenes/main). Run the actual scene using separate ephemeral profiles
without flag, with flag, and the extended option documented in the fixture.
Never distribute temporary fixture geometry in the production export.
