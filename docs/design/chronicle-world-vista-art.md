# Chronicle world vistas — art direction

The player asked for Wuthering Waves openness and FFXIV landmark readability, with exaggerated Bleach scale, not copied game assets.

## Reference conclusions
- [Wuthering Waves official Rinascita area preview](https://www.youtube.com/watch?v=3qNYdLGJjzI), [official Hongzhen world note](https://wutheringwaves.kurogames.com/m/en/main/news/detail/922), and [official v2 environment notes](https://wutheringwaves.kurogames.com/en/main/news/detail/1912) emphasize a memorable regional identity through striking distinctive architecture, palette contrasts, environmental effects and distant views. Trailer metadata and poster were consulted, not downloaded or reused.
- [FFXIV Dawntrail official world gallery](https://na.finalfantasyxiv.com/dawntrail/world/) and official public [Urqopacha image](https://lds-img.finalfantasyxiv.com/promo/h/Z/7mGeMdl2LLfzmV5ZM3zy9z3z98.jpg), [Shaaloani image](https://lds-img.finalfantasyxiv.com/promo/h/4/I4WYtiDUCU-hQCqRXKEwUfVXlE.jpg) use monumental environmental masses, regional color hierarchy, and low-to-tall foreground/midground contrast. The lesson is to make a destination read through its silhouette, just as the cities ascend toward a clear focal feature.
- The existing game already contains a 2km streamed world, detailed core places, anime lighting, native collisions and dunes. This pass replaces one existing procedural quadrant at each planned chronicle site, preserving the other lots and road intersections. Do not claim the actual retail games' production polish from geometry checks alone.

## New original environmental stories
| Realm | Site center | Focal silhouette |
| --- | --- | --- |
| Karakura | -384,-128 | Relay Spire — high red-and-white urban lattice |
| Karakura | 384,-128 | Steelwater Gantry — immense industrial steel frame and waterworks |
| Karakura | -128,384 | Echo Shrine — oversized vermilion threshold and pink grove |
| Soul Society | -384,0 | Crimson Bell — giant suspended bronze bell under ink roofs |
| Soul Society | 384,0 | Lantern Bastion — dual ivory towers and glowing lantern span |
| Soul Society | 0,-384 | Cloud Pagoda — elevated five-tier ivory and vermilion skyline |
| Hueco Mundo | -384,128 | Glasswood — towering pale quartz branches and fractured ground |
| Hueco Mundo | 384,128 | Broken Ivory Gate — asymmetrical half-buried towers |
| Hueco Mundo | 0,384 | Moon Ossuary — giant broken rib canopy with negative-space silhouettes |

These are original game environments inspired by their realms, not claimed canonical named locations. Each scene is authored in one CPU mesh with a second small luminous accent mesh, no purchased assets. Shape ownership lives within one streamed block. Big bodies and walkable tops have native matched collision; small ornament and lighting do not. Both road axes and the exact chronicle discovery center remain clear; gameplay state/quest logic is owned separately. Each shape's scene and collision must be verified by actual native geometry, rays and streaming rebuild, then graphical review on Windows.
