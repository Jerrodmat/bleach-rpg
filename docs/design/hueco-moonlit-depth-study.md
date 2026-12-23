# Hueco Moonlit Depth — optional scene-wide art direction
Default field lighting, sand and fog are unchanged. The explicit Godot user
argument `-- hueco-moonlit-depth` opts into the bone-palette Hueco field
only. Normal/classic palette and every other realm and duel remain unchanged.
The proposal introduces no geometry, draw pass, light, texture, camera,
actor shader or shadow budget change.

The study uses quieter narrow sand-ripple contrast, a neutral side key,
and gradual distant-depth fog (24–185m, density .70, curve1.28), preserving
the close combat area. A matched CPU source-parameter study measured
foreground luma standard deviation .06918→.03649 (−47.3%) and mean
.5471→.5554 (+1.5%). This is not a rendered game comparison. Strict
moon-aligned and rear lighting proxy alternatives were discarded for
over-darkening the architecture. Actual gameplay lighting, real graphical
readability, frame pacing, and visual polish must be judged in an identical
Windows graphical capture before this is considered for default.

Native headless Dummy does not expose all per-instance MultiMesh buffers.
The isolated QA-only overlay records exact submitted transform/color data
after the actual setters, compares native available buffer data, and retains
real geometry, collision and capsule/actor parity. The overlay and recorder
are not included in production or export. Dummy readback is not a GPU claim.
