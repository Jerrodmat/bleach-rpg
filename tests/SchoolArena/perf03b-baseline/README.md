# Native exact-geometry/performance baseline

These three test-only source copies freeze v35's unoptimized SurfaceTool and Orchid builders. Their class names alone were changed, and the standalone Orchid class excludes the unrelated ReleaseRegalia partial.

For a disposable Godot .NET project only, copy these three `Legacy*.cs` files and `../ZanMeshBudgetCheck.cs` into `game/scripts/adventure/` and `../zan_mesh_budget_check.tscn` into `game/scenes/main/`. Compile, then run the headless fixture twice in fresh engine processes using an isolated user data root beneath `game/.godot/zan-mesh-budget-test/`, at a fixed 60 simulation frames per second. Never put the baseline files in a production export. Look for both exact parity markers and `ZAN MESH BUDGET PASS.`

Expected coverage: 77 cases, 102,987 ordered vertices, 231 paired casts per path; plus 2 real Orchid release dispatches and 2 stream meshes (2,208 vertices). Each run independently demands at least 15% median CPU cast-construction improvement, no p95 regression, and strict managed allocation limits. This does not measure rendered FPS.
