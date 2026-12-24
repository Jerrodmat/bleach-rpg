# Optional Bracelet Reel check

Base commit `e11f0ef5183388790d0456d37e142bd03579611a`. The `bracelet-reel` option defaults to off. It requires the Bracelet Reel runtime changes in `BraceletReel.cs`, `Expedition.cs` and `Fullbring.cs`. Keep the check script and scene outside the shipping project.

## Install in a disposable source copy

From the root of a fresh Linux QA copy containing those runtime changes, copy the two files below before building and importing the test project with the matching Godot Mono toolchain. Both destinations must be absent. The check already includes the late-dispatch timing diagnostic. Do not apply a second diagnostic patch.

```bash
set -eu
script=game/scripts/adventure/BraceletReelCheck.cs
scene=game/scenes/main/bracelet_reel_check.tscn
for target in "$script" "$scene"; do
    test ! -e "$target" && test ! -L "$target" || exit 1
done
cp --no-clobber tests/SchoolArena/BraceletReelCheck.cs "$script"
cp --no-clobber tests/SchoolArena/bracelet_reel_check.tscn "$scene"
sha256sum -c - <<'CHECKSUMS'
aa3a3b20f700633f2dc83043732a9082ae88691e2e00c9a598545df352aa0017  game/scripts/adventure/BraceletReelCheck.cs
ef5af78fb71a2dc21058fd0b9d8300ac23a97e677df5f2f4dfaa6433da49fac0  game/scenes/main/bracelet_reel_check.tscn
CHECKSUMS
```

## Reproduce

Run `res://scenes/main/bracelet_reel_check.tscn` headless at fixed 60 Hz. Follow the Linux profile setup in [Optional combat and resident checks](optional-combat-resident.md). Use `bracelet-reel-test` as the profile and `bracelet_reel_check` as the scene. Use a fresh `game/.godot/bracelet-reel-test/<check>/` for each row. Pass the exact user arguments after the Godot argument separator.

| Check | User arguments | Expected terminal marker |
| --- | --- | --- |
| bracelet-off | none | COMBAT-11 COMPLETE enabled=False pairs=8 |
| bracelet-on | `bracelet-reel` | COMBAT-11 COMPLETE enabled=True pairs=8 |
| bracelet-both | `bracelet-reel borrowed-second` | COMBAT-11 COMPLETE enabled=True pairs=8 |

Require a clean exit and matching outcomes in both foe orders for all eight cases. Direct, buffered and fifth-use casts transfer the bind only when enabled. Short pull, released lock, late input, insufficient spirit and the Watch keep the original recipient or reject the cast. Check the late traces in both orders. The recovery countdown can reach zero while the absolute link deadline is still ahead. The ready line records both clocks. Dispatch must show `canLink=False`, then the ward must match the ordinary unlinked expectation within the fixture's original tolerance.

Use the companion Borrowed Second checks to test quest progression. The mixed Bracelet row checks combat with both options enabled. Discard the QA copy after the run. Build the shipping project from a clean source tree without the two temporary game files.
