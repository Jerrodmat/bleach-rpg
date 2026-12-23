# Hero Atelier 02 — optional source-art study

This is an original refinement of the game's editable Blender atelier, not a downloaded character model or anime rip. It preserves the original layered hair contour and authored mesh names/rig landmarks, and introduces per-lock directional UV paint, subtle occlusion/strand marks and a neutral cloth treatment. The alternate mesh family is scoped to male Soul Reaper Dusk (hair 12, outfit 7); default and other actors retain the old assets.

Preview only: pass the literal Godot user argument `hero-atelier-v2` after the argument separator (`-- hero-atelier-v2` in the preview launcher). No save/network option or default change. The code checks the complete five used mesh family, exact shape prerequisites and two masks before enabling it. Godot import may split tangent vertices and quantize COLOR_0 to 8-bit: weight sum error is limited to one 1/255 quantum plus floating tolerance, while source weights and exact source bytes were independently verified. Both masks use linear, lossless 1024×1024 data, mipmaps, no additional paid assets.

Source artifact pins:
- `game/models/atelier-hero-v2.glb`: 1,013,868 bytes, SHA256 `1c309df6938073ce1ccdc529b48454dba49513611532de24fa9be62b55203757`.
- `game/models/ink/hero-v2-head-hair-mask.png`: 116,864 bytes, SHA256 `14b961d3f8682c59409d900a42884fa836e9b94f817137609169f3a08296701e`.
- `game/models/ink/hero-v2-cloth-mask.png`: 143,293 bytes, SHA256 `add91b058e1c64a2513204cf418b6a503852e497640917c38b2d8ec77e85c6aa`.

The editable Blender source, deterministic generator/refinement scripts and matched CPU diagnostic renders are preserved separately. The CPU images are not in-game renders, omit actual runtime facial expressions and dynamic robe, and show only a subtle early art improvement. Keep this off by default until a matched real gameplay visual review demonstrates material improvement with no animation, visibility, performance or shader regression.
