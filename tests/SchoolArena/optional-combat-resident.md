# Optional combat and resident checks

Base commit `687c196e92ec7b354972af8a6810fd7c51404a14`. The three options below default to off. Pass user arguments after the Godot argument separator. No additional assets are required.

| Check | User arguments | Expected terminal marker |
| --- | --- | --- |
| crossfire-off | none | COMBAT-12 COMPLETE candidate=False cases=18 |
| crossfire-on | `--quincy-crossfire` | COMBAT-12 COMPLETE candidate=True cases=18 |
| sting-off | none | COMBAT-13 COMPLETE candidate=False cases=18 |
| sting-on | `--escorpion-sting-chase` | COMBAT-13 COMPLETE candidate=True cases=18 |
| borrowed-off | none | BORROWED SECOND DEFAULT OFF PASS |
| borrowed-on | `borrowed-second` | BORROWED SECOND PASS receipt=Recognized |
| borrowed-unmastered | `borrowed-second --unmastered` | BORROWED SECOND UNMASTERED PASS |

## Reproduce in a disposable source copy

Use a clean temporary copy containing these changes. Keep the six fixture files outside the shipping project. For QA only, copy QuincyCrossfireCheck.cs, EscorpionStingCheck.cs and BorrowedSecondCheck.cs from tests/SchoolArena into game/scripts/adventure. Copy quincy_crossfire_check.tscn, escorpion_sting_check.tscn and borrowed_second_check.tscn from the same test folder into game/scenes/main. Stop if a target already exists. Build the C# project and import with the matching Godot Mono toolchain in that disposable copy. From its root on Linux, set GODOT_MONO to the absolute engine path and use a fresh profile per row.

```bash
set -eu
run_fixture() {
    local id="$1" profile="$2" scene="$3"
    shift 3
    local work="$PWD/game/.godot/$profile/$id"
    test ! -e "$work"
    mkdir -p -m 700 "$work/data" "$work/cache" "$work/config" "$work/run"
    XDG_DATA_HOME="$work/data" XDG_CONFIG_HOME="$work/config" \
    XDG_CACHE_HOME="$work/cache" XDG_RUNTIME_DIR="$work/run" \
      "$GODOT_MONO" --headless --fixed-fps 60 --path "$PWD/game" \
      "res://scenes/main/$scene.tscn" -- "$@"
}
run_fixture crossfire-off quincy-crossfire-test quincy_crossfire_check
run_fixture crossfire-on quincy-crossfire-test quincy_crossfire_check --quincy-crossfire
run_fixture sting-off escorpion-sting-test escorpion_sting_check
run_fixture sting-on escorpion-sting-test escorpion_sting_check --escorpion-sting-chase
run_fixture borrowed-off borrowed-second-test borrowed_second_check
run_fixture borrowed-on borrowed-second-test borrowed_second_check borrowed-second
run_fixture borrowed-unmastered borrowed-second-test borrowed_second_check borrowed-second --unmastered
```

Require a clean exit and the matching terminal marker in each row. Compare the rewind cooldown and HP observations for borrowed-off and borrowed-on. The unmastered check must finish without a rewind. Verify the core suite and clean production export independently from the disposable test copy.
