# WORLD10: the actual Karakura story river crossing

The `River bridge` map pin is (256,0,6), also an actual Wind Chime/Origin Echo destination. Before this work every streamed row had identical 52 m flat slab, three straight railing bars, 27 pickets, rectangular pier, and six square light fixtures. The central story crossing lacked a specific readable identity.

## Original art, not canon architecture

The new red/cream civic bridge is original architecture for the game's Karakura: layered steel side fascia with repeated curved rib chords, real open X lattice railing, small three-wave enamel river plates, octagonal lamp housings, tapered chamfered concrete foundations, and pale walkway edge/dashed road paint. The steel follows the existing physical railing/underdeck footprint, rather than adding implausible climbable arches. The actual landmark is more recognizable from street-level and water/crossing approaches. This is not a claim that Bleach uses this exact real-world bridge design.

Two static cached vertex-colored opaque single-surface meshes (5,472 and 40 triangles) replace 76 old non-unique decorative primitive instances in `Block_2_0`. The actual slab render, original collider count/order/transforms, existing bridge light glow instances and world lamp pool, original water shader and day/weather, all bank/towpath pieces and every other river row remain literal. No new shader, texture, light, per-frame update, collision, asset license, save or game cost. Geometry colored from the original civic palette, no supernatural clutter in the human world. New road marks sit 13 mm above the old deck and have no shadows; structural mesh retains shadows.

## Verification

- Literal legacy A/B: append `-- classic-karakura-bridge` after engine separator; default adds the central story art only.
- Native `river_bridge_art_check.tscn`: actual source meshes, counts/groups, face normals and envelopes, exact selected block/core/bank/neighbor collider signatures, original water shader and light pool at night, 22 physics rays and 8 physical capsule routes including three street lanes, air, below deck, blocked rails and landing. Actual stream retirement/reuse cached arrays; audio drain before realm retirement.
- Preserve existing world/quest navigation tests, CourseWayfinding and Origin Echo checks.
- Actual target Windows graphical review (not native Dummy proof): same map pin/character/FOV and weather/zoom in separate classic/default runs. From (238,0,0) face east and from (256,0,6) face toward the nearest river rail. Then match aerial views at (231,8,17) aimed toward (256,0,0) and a riverbed view from (256,-3.28,-20), plus an actual night screenshot at `TownPlan.Hour=1` with lamps active. Judge lattice readability, walkway/road distinction, water/shore palette, same crossing silhouette boundaries, no flicker, no shadows from deck paint, no visual collision lies, no new stutters. F9 same settings and routes; do not claim performance before measured. Native gate verifies physical equivalence, not rendered appearance.
