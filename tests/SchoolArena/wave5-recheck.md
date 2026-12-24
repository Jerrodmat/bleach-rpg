# Combat, journey and opening guide checks

Start with a clean disposable QA copy. Use the Godot 4.8 .NET release toolchain. The companion wave5-recheck.json specifies destination-to-source copies, the native matrix and three boot argument lists. Copy only those test pairs to the listed game paths before the QA build and import. Keep every fixture outside the production game and use a separate clean export stage.

First-hunt miss cues, Art Compare, hotbar pair guidance and opening access to the existing Camera Movement setting are available by default where eligible. The camera value still comes from the saved setting. Roll back individually with `--legacy-first-hunt-cues`, `--legacy-art-overview`, `--legacy-hotbar-pair-guide` and `--legacy-opening-camera-menu`. Legacy controls take precedence over corresponding positive arguments.

The optional features accept `--quincy-crossfire`, `--escorpion-sting-chase`, `borrowed-second`, `folded-sky`, `tavi-kiln` and `reed-drum`. Additional switches used by individual fixtures are diagnostic inputs.

For each matrix row read the case ID, profile, scene, argument list and required log strings in order. A scene beginning with @ resolves below the game root after removing @. Other scenes resolve below scenes/main. Append .tscn. Run one process per row with --headless --fixed-fps 60 --path GAME res://SCENE.tscn -- followed by that row's arguments. Use a fresh HOME and XDG data, config, cache and runtime directories under GAME/.godot/PROFILE/CASE. Use a new case directory on every run. Require exit 0, all listed strings and no engine or script error.

The 35 rows cover seven combat and resident checks, eleven journey checks, fifteen default and rollback checks across five origins, and two combined Reed Drum checks. Compare both combined runs for the same cast, paid resource, cooldown, archive and movement results. Verify startup with each boot list in separate fresh profiles. Run the complete core suite including the field journey tests. The seeded cases cannot establish unscripted progression or hardware readability. Confirm those independently before release.
