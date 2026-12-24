# Streamed primitive-resource cache (experimental)

Opt in after the normal Godot command-line separator `--` with `--district-primitive-cache`.
Existing primitive and static shape-cache options remain independent. The optimization preserves each
streamed block's actual MultiMesh instance, transform/tint submissions, visibility, AABB, shadow
state, node ownership and physics shape. Only immutable per-world primitive mesh resources are
reused, keyed by primitive kind and the two material-branch conditions. Cache references are
bounded to that world's lifetime. Future per-batch mesh or material edits must use a duplicate
or bypass the cache.

Reference test, Godot 4.8 Mono, three seeded fresh worlds per mode:

| Realm | Initial distinct primitive mesh RIDs, off → on | Reduction |
| --- | --- | --- |
| Karakura | 113 → 7 | 93.8% |
| Soul Society | 112 → 5 | 95.5% |
| Hueco Mundo | 51 → 5 | 90.2% |

The native fixture verifies exact instance data, geometry arrays, material settings, collisions,
72 raycasts, 18 capsule routes, distant streaming/revisit and independent resource ownership.
This is a resource-handle reduction, NOT a measured GPU frame-time or VRAM improvement.
Do not enable by default without a matched graphical check.

For reproduction, create a disposable copy of the project and copy this directory's
`PrimitiveCacheCheck.cs` and `primitive_cache_check.tscn` into its `game/qa/` directory
before importing/building; the private fixture supplies the native partial hooks that are
otherwise compiled away in the shipped game. Run the scene in headless mode with a separate
temporary user-data environment for each realm; inspect the source for the realm flags.
Never copy the fixture into the production export.
