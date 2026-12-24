# Kyoka Water Mirror visual experiment

Opt-in after the Godot argument separator: `kyoka-water-mirror-vfx` (no leading dashes).
This replaces only the generic two body-level Shikai activation panes of the
Still Mirror path with a low water-ring and small fractured mirror surfaces.
The existing sword-side mirror pieces, all attacks, cues and fan-original
Bankai presentation stay unchanged. Missing resources fall back to the old
visual without blocking the release.

Native Godot 4.8 Mono verification: all seven activation/canon/hypnosis
tests passed with the feature on and off, including missing-resource fallback.
Fourteen exact gameplay snapshots, four damage/cost/cooldown/audio traces
and seven non-target FX geometry/shader hashes were equal. Both repeated
activated meshes reuse the same immutable 480-triangle native mesh with a
unique material instance. Same maximum original opacity lease (approximately
0.92 fixed-process seconds) and no extra physics node. The actual asset's
CPU-evaluated bounds were radius 1.475m and height 0.024–2.077m.

This is not a GPU real-time visual approval; keep the option off by default.
Geometry and shader are original procedural work. No new audio or externally
sourced assets are used.

For testing, use a disposable copy of the game: copy the two C# files into
game/scripts/adventure and the .tscn into game/scenes/main, retaining the
existing immutable pre-baked bank. Build and run the scene three times in
isolated user directories (default, flag, flag with the optional resource
temporarily unavailable in that copy). Existing SchoolArena canon/hypnosis
fixtures provide their additional actual release tests. Don't copy QA files
into the public runtime export.
