# Godot release playtest

## Opening, path and live combo

Use the combat check procedure below with `PathCheck.cs`, `path_check.tscn` and a separate `game/.godot/path-test` profile. Run at 60 fixed frames per second. For the visual pass, omit `--headless` and use `--resolution 1440x900`. Look for `PATH CHECK COMPLETE`. The visual pass also writes PNG captures to the disposable profile.

This script exercises key events and menu callbacks, allocates focus, searches and pins a locked blade, tries a boosted pair at Mirror Lake and returns to the original student. It places the player near encounter targets, interrupts the hunter, completes the timing model for the first lesson, demonstrates Shikai, graduates, equips a blade and verifies the live pair reward. It also opens practice and activates a release with the other four origins. The full catalog test below checks casts with synthetic characters that already have the special Quincy and Arrancar prerequisites.

## Geometry and gallery

Use a disposable copy with imported assets, .NET 10 and Godot 4.8 .NET. Copy `SchoolStudio.cs` to `game/scripts/adventure/` and `school_studio.tscn` to `game/scenes/main/` in that copy. Build with `dotnet build game`. From the repository root run these commands with your Godot console executable in `$engine`.

```powershell
& $engine --path game --headless --fixed-fps 30 res://scenes/main/school_studio.tscn -- early
& $engine --path game --headless --fixed-fps 30 res://scenes/main/school_studio.tscn
& $engine --path game --headless --fixed-fps 30 res://scenes/main/school_studio.tscn -- owned
```

The early catalog pass expects 206 unique authored body profiles, exactly three explicitly weapon-only ordinary Shikai (Spine Whip, Wild Cleaver, Iron Regent), and 208 unique weapon profiles plus the one explicit shared Murciélago base pair (209 total school weapon profiles). Dark Pinion and Black Antlers are the same character's first Resurrección: their ordered raw local weapon triangle geometry must match exactly only in this stage. Their existing authored Segunda weapons must differ (Black Antlers grows lightning-lance barbs), and their body profiles remain distinct at both stages. Every other weapon pair remains strictly unique. The three Shikai retain ordinary costume: the first two have one sword mesh, and Iron Regent's Tenken giant arm and sword are mounted to the weapon, not the body. The late pass expects 209 unique body and 209 unique weapon profiles with no body exceptions. The early weapon-only keys must match this exact set; no fabricated empty-body hash or missing-mesh bypass. Both passes use the same synthetic earned-progression profile and the ordinary Journey.Study gates, including Final Form for Broken Glove and Segunda for Black Antlers. Early starts the base release without advancing it; the ordinary pass uses existing ReleaseState.Advance gates to preview Bankai, Vollständig and Segunda rather than relying on animation age. Hollow and Fullbringer have one catalog release stage here. The comparison uses ordered local triangle coordinates rounded to 2 mm, excluding color, transformations, motion, particle field and names. Root-owned descendants and explicit direct joint cosmetics are inventoried once, including the second blade and nested Benihime arms, without including the persistent body rig. This flags repeated generated meshes; it cannot judge whether similar silhouettes are easy to tell apart.

The separate owned pass expects `STUDIO OWNED COMPLETE 29` and exercises authored iconic joint/weapon hierarchies, optional forms, stable live mesh identities through 24 pose steps, replacement and fold disposal. The ordinary True Twin variant is intentionally weapon-only and must have its two distinct live blade owners. The explicit Demi variant additionally requires its two genuine head-mounted horn/ink meshes; the other True Twin case still forbids body filler. The three ordinary Shikai exceptions are checked in both early and Bankai stages, with a body required in Bankai. Empty body remains a failure for all unlisted forms. No new gallery filenames or player save edits.

To generate the [gallery](../../docs/release-gallery.html), replace `--headless` with `--resolution 800x480 --audio-driver Dummy --disable-vsync` for both passes. After both print `STUDIO COMPLETE`, run `node tests/SchoolArena/gallery.mjs`. The gallery includes both stages for evolving schools and one render for schools that keep the same model. Use `-- dragon` in place of `-- early` for a 30 fps orbit of Hyōrinmaru. Synthetic saves and captures stay under `game/.godot/school-studio/`.

## Transformation checks

For a separate activation and cleanup run, use the PowerShell procedure below with `ReleaseCheck.cs` in place of `SchoolArena.cs` and `release_check.tscn` in place of `school_arena.tscn`. Expect `PRESSURE CHECK COMPLETE` and `RELEASE CHECK COMPLETE 209`. The first pass checks all five origins across all wardrobe effects, including burst strength, second surge timing, weapon replacement, bow alignment and restoration. The second exercises every school's 12-second window at quarter-second intervals and checks for leftover release nodes. The test uses the real character rig, skips audio playback and stores a synthetic save in `game/.godot/release-check`. Review the [reiatsu styles](../../docs/reiatsu.mp4) and [release strength comparison](../../docs/release-bursts.mp4) for appearance.

## Combat checks

Use a disposable working copy on Windows with assets already imported, .NET 10 on PATH and the Godot 4.8 .NET console executable in `$engine`. Close the editor. Run from that copy's repository root in PowerShell. These two test-only files extend the game assembly and should stay out of the shipped project.

```powershell
Copy-Item tests/SchoolArena/SchoolArena.cs game/scripts/adventure/SchoolArena.cs
Copy-Item tests/SchoolArena/school_arena.tscn game/scenes/main/school_arena.tscn
dotnet build game
if ($LASTEXITCODE) { throw "Game build failed" }
$oldData = $env:APPDATA
try {
    $env:APPDATA = Join-Path $PWD 'game\.godot\ability-test'
    New-Item -ItemType Directory -Force -Path $env:APPDATA | Out-Null
    & $engine --headless --path game --audio-driver Dummy --fixed-fps 60 --resolution 1320x810 --disable-vsync --quit-after 1600 res://scenes/main/school_arena.tscn
    if ($LASTEXITCODE) { throw "Arena failed" }
} finally {
    $env:APPDATA = $oldData
}
```

Look for `ARENA COMPLETE 209` and `ENCOUNTERS COMPLETE`. The fixture checks for failed casts and missed recasts. Compare the seven printed LIVE lines with the [recorded bonuses and ranges](../../docs/design/playtests/README.md). The raw measurements appear in `game/.godot/ability-test/arena.csv`. The published CSV adds school traits, race labels and combined damage. The fixture refuses to run if the Godot save directory is outside the test folder.
