# Art direction for Bleach RPG

[Compare the original, concept and game](index.html) · [Watch the in-engine preview](live/academy.mp4) · [See the opening with the HUD](live/start.png)

**The new Soul Society is playable.** Start a Soul Reaper journey to enter Shin’ō Academy. The old cherry tree frames the courtyard and casts a moving shadow across the practice ring. The sunlight between its branches picks out the player and Instructor Nao. Look through the gate for the mountain pass.

![The updated Academy, captured in Godot at the opening position with the HUD hidden](live/yard.png)

[Implementation and verification notes](live/README.md) · [Combat](live/slash.png) · [Rooftops](live/roof.png) · [Healing Spring](live/garden.png) · [Rukongai](live/village.png)

## What the initial experiment showed

I built a separate scene from the project's Godot 4.8 C# code. The four captures below use the same 1280 × 800 camera, characters and poses, with gameplay UI and airborne particles off. All four come from Godot Forward+ on Vulkan. The test leaves the character shaders and geometry unchanged. The four [concept paintovers](prompts.md) are separate AI illustrations.

| Godot capture | Cumulative change | What to inspect |
| --- | --- | --- |
| [Baseline](study/baseline.png) | Existing Academy environment with a staged opening cast | The pale floor, distant wall and white shirt all compete for attention. |
| [Light](study/lighting.png) | Lower warm sun, cooler ambient light and fog, Filmic tone curve, reduced glow, contrast adjustment | The roof casts a long shadow. The crowns still look like spheres. |
| [Canopy](study/canopy.png) | Two new courtyard trees, a foreground tree and bough, smaller planting at the bases | Negative space breaks up the outline. Shadows across the ground connect the player to the trees. |
| [Stone, sky and crests](study/materials.png) | Slab variation, patches of lower roughness, a finer ring, fallen petals, plum standards and three mountain layers | The eye can follow the path beyond the gate. The flat roof edges and bright shirt in shadow are the next weak spots. |

**What changed in the floor.** In two fixed foreground patches the middle 80% of pixel brightness went from 217–229 in the baseline to 96–197 in the final render. The lighting pass alone reached 111–212. That explains why the first light change matters. Opening up the canopy then controls *where* the shadows land. Increasing texture noise would miss that distinction.

The figures are rounded 10th and 90th percentiles of 0.2126R + 0.7152G + 0.0722B on the captured 8-bit RGB values. The samples combine x = 12–36% and 64–88% at y = 61–77%, measured from the upper left. This describes the sampled frame only. Each realm needs its own lighting targets.

**Where to save detail.** The [denser grove](study/fine.png) used 136,122 triangles. The selected version uses 51,216 for the combined test mesh, including the bushes and bough. It holds the outline at this distance. The alternate also changes the scatter pattern. The count excludes other scenery, actors and shadow passes. Neither frame time nor performance during travel was measured.

## Lessons from Wuthering Waves

- **Keep the character legible in changing light.** In [Epic's interview with producer Solon Li](https://www.unrealengine.com/developer-interviews/exploring-the-post-apocalyptic-charm-of-asg-open-worlds-in-wuthering-waves), Kuro describes separate control of character lighting, brightness tied to time of day, painted color gradients, masks and grading for each scene. The applicable idea is control over what changes. Give the robe and the hair a sense of the weather while keeping the eyes easy to read.
- **Budget for the player's viewing distance.** In the same interview Kuro describes switching from dimensional trees near the player to cheaper distant representations. For this game I would model the first few branching silhouettes, then replace small flower clusters with textured cutouts and eventually one distant tree shape. Godot supports [visibility ranges](https://docs.godotengine.org/en/stable/tutorials/3d/visibility_ranges.html) and [alpha scissor foliage that can cast shadows](https://docs.godotengine.org/en/stable/tutorials/3d/standard_material_3d.html).
- **Review the hero and setting together.** [Chen Zhou's GDC presentation from NetEase](https://www.gdcvault.com/play/1027995/Technical-Artist-Summit-Finding-Harmony) and its [illustrated slides](https://media.gdcvault.com/GDC%2B2022/Speaker%2BSlides/Finding%2BHarmony%2Bin_Chen_Zhou.pdf#page=13) cover stylized lighting, facial shadows, outlines and in-game look development. Use a portrait, the normal field camera and a moving combat shot for every material review. A beautiful portrait can still look pasted onto a street.

## Original art brief

These are the observations and proposals that preceded the playable pass. References to the original meshes and shaders describe the earlier build. The [implementation notes](live/README.md) explain which techniques made it into Soul Society.

### 1. Make the Academy hold up from every angle

The two central trees each use **43 overlapping spheres**. [Tree and Crown](../../../game/scripts/adventure/KarakuraArt.cs) supply twelve shapes, [Sakura and CourtOfSouls](../../../game/scripts/adventure/SocietyArt.cs) add thirteen and eighteen, and [Flush](../../../game/scripts/adventure/WorldArt.cs) turns each type-2 instance into a sphere. [TownFoliage](../../../game/scripts/adventure/KarakuraRail.cs) already supplies motion, tint and backlight. None of those can carve gaps in the silhouette.

Build two reusable trunks with tapering forks, an open side and a low spreading side. Attach the foreground bough to a real tree outside the fighting lane. Use the project's [Blender workflow](../../../art/README.md) for the trunks or generate them once offline. Group flower sprays by branch, with a darker underside and pale outer edge. Let a single gust move the tips, the standards and a few loose petals with a slight delay. Keep roots still. Batch by district so distant blocks can disappear independently. Godot [culls each MultiMesh as a unit](https://docs.godotengine.org/en/stable/classes/class_multimesh.html).

Use [StartSpiritRealm](../../../game/scripts/adventure/OuterDistricts.cs) for the Academy lighting override. It runs after the shared setup in [WorldArt](../../../game/scripts/adventure/WorldArt.cs). Ambient occlusion, fog and glow already exist. The study uses a sun rotation of (−31°, −67°, 0°), ambient energy 0.46 and fog density 0.0026. Treat those as starting values for this view. Check looking back into the sun. Tune exposure before adding a [color grading lookup table](https://docs.godotengine.org/en/stable/tutorials/3d/environment_and_post_processing.html).

### 2. Make the player belong in the shade

[Actor.Dye](../../../game/scripts/adventure/Actor.cs) uses [portrait.gdshader](../../../game/shaders/portrait.gdshader). It is [unshaded](https://docs.godotengine.org/en/stable/tutorials/shaders/shader_reference/spatial_shader.html) and computes a painted key in camera space. [The outline shader](../../../game/shaders/portrait_ink.gdshader) uses the same fixed direction. Brightness on the player's back barely responds when the ground falls into shadow.

Keep the face key and [fringe shadow](../../../game/scripts/adventure/ActorInk.cs) stable. First add world light direction, sky tint and a smooth per-actor sun exposure factor to the field materials. Convert direction into view space before mixing it with the existing key. Darken cloth and hair more than skin. Make the edge light and ink agree. For a prototype, sample shade at the torso and head using a small authored canopy mask plus geometry checks for roofs. A physics ray alone misses decorative leaves. Keep the studio and HUD portrait on their own neutral values. [Godot global uniforms](https://docs.godotengine.org/en/stable/tutorials/shaders/shader_reference/shading_language.html#global-uniforms) apply project-wide, so isolate previews explicitly.

For the [Dusk and Dawn target](portraits.png), correct the shoulder slope and hair clumps first. Use the existing face masks, expressive shapes and line width controls. Paint a cool root gradient into the hair, reserve a few tapered highlights for the tips, and separate matte cotton from satin trim. Check [all faces](../../face-lineup.png), pale hair against sky, dark skin in shade and cloth during the [combat poses](../../combat-poses.png).

### 3. Finish one architectural set

[TileRoof](../../../game/scripts/adventure/SocietyLandmarks.cs) already has upturned tips and walkable collision. Keep the hull. Add a narrow row of visible tile ends, projecting brackets, a shadowed soffit and a stone footing where plaster meets the road. Put a worn edge on painted timber and reserve sharp highlights for metal. The player's eye should distinguish wood, stone and brass without reading a sign. Repeat the existing five-petal plum crest in [AcademyYard](../../../game/scripts/adventure/OpeningArt.cs). Keep the location name available through the HUD.

### 4. Give each other realm its own light

| Scene | First production change | Check |
| --- | --- | --- |
| [Karakura High](karakura.png) | Recess the [school entrance](../../../game/scripts/adventure/KarakuraArtLandmarks.cs). Add curtain depth behind selected windows. [TownLight](../../../game/scripts/adventure/KarakuraLight.cs) feeds current rain straight into road wetness. Let wetness decay slowly after rain so sunlight can return while puddles remain. | The archer should read against the dark entry. Keep large blue reflections away from the combat lane. Test dry noon and night too. |
| [Hueco Mundo](hueco.png) | Keep the [dune mesh and collision](../../../game/scripts/adventure/HuecoMundo.cs). Lower brightness on the broad flats and use the surface normal to pick out moon-facing ridges. Fade the foot of the [fortress](../../../game/scripts/adventure/HuecoFortress.cs) behind the ribs. | Separate both silhouettes with a pale strip of sand. Check the enemy directly ahead because the concept moves it to the right. Reserve the strongest red for danger. |

## How to judge the next playable pass

1. Capture the same walk with the HUD on and off. Hide color and reduce to thumbnail size. The player, instructor and gate should still separate. Check the reverse angle, a rooftop view and a midair dash for floating branches or sudden tree swaps.
2. Walk from sun into shade while orbiting the camera. Watch the face, outline and contact shadow. No light should flip abruptly or follow a camera turn across the whole coat.
3. Replay the [drain attack](../../path-drain.png). Keep the countdown, interrupt cue and danger ring readable. Reduce competing tips in [AdventureHud](../../../game/scripts/adventure/AdventureHud.cs) before adding ambient effects.
4. Compare CPU and GPU frame times, draw calls and shadow cost on the same machine, route and resolution after shader warm-up. Record a busy fight and district transition as well as the idle shot. Only then expand the tree set to other streets.

## Archived lighting study

The [C# study](study/AcademyStudy.cs) and [study scene](study/study.tscn) depend on the original Academy geometry and inline shaders. The commands below are for that earlier source snapshot only. The current game uses dedicated shader files and builds complete cherry trees, including the foreground tree, when the district loads.

Use a fresh scratch directory with copies of `game/` and `src/BleachRpg.Core/`, omitting build caches. Place the two study files at the root of the copied `game/` folder. In the copy, give the project a distinct name and set its main scene to `res://study.tscn`. With the project's .NET 10 SDK and Godot 4.8 Mono on the path, run these commands from the scratch directory.

```powershell
dotnet build game/BleachRpg.csproj
godot --headless --path game --import
godot --path game --audio-driver Dummy --resolution 1280x800 --fixed-fps 60 --disable-vsync --quit-after 50
```

The study writes `baseline.png`, `lighting.png`, `canopy.png` and `materials.png` one level above the copied project. The fifth image, `fine.png`, records an earlier version with 137 five-sided clusters per spray instead of 72 four-sided clusters. The fixed frame step is for reproducible capture only.
