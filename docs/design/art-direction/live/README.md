# Spring in Soul Society

[Compare the concept and game](../index.html) · [Watch the 13-second preview](academy.mp4) · [See the player view](start.png)

Run **Play Bleach RPG.cmd** and choose **Soul Reaper** for the Academy opening. Returning characters in Soul Society get the new scenery when the realm loads. The class, practice standards and introductory encounter are staged for the opening mission.

## In the game

- [The Academy](yard.png) uses [a modeled cherry tree](../../../../game/scripts/adventure/SocietyGrove.cs) rooted outside the practice ring. One bough frames the gate. Another casts shade along the near edge of the brass inlay. The tunic, pleats, hair and ink pick up the [sun and shadow](../../../../game/scripts/adventure/ActorFieldLight.cs). Character creation and the HUD portrait keep their own lighting.
- [The torii and halls](roof.png) use shaded eaves, ridge caps, timber frames, lattice windows and shaded stone footings. The robe and the brass threads on the [plum banners](../../../../game/shaders/society_crest.gdshader) respond differently to light. The [flagstones](../../../../game/shaders/society_stone.gdshader) use world coordinates so the paving continues across district boundaries.
- [Healing Spring](garden.png) has bamboo fans, reeds, irises and stones around the pool. [Rukongai](village.png) has weathered roads, flowering verges, timber stalls, lanterns and wave-print dye cloth. The mountains and distant castle use a painted sky panorama. The closer architecture and trees are 3D. Blossom sprays use textured cutouts with less detail at a distance.
- [The opening HUD](start.png) leaves the canopies visible. The quest title, direction, distance and journal key remain on screen. [Combat](slash.png) restores the full panel. The opening objective and reward rules are unchanged.

## Review

These are unretouched Godot 4.8 Forward+ captures on Vulkan at 1440 × 900. The comparison uses the same short haircut before and after. The courtyard still hides the HUD, instructor label and objective ring. The silent video uses scripted movement and attacks in the opening mission, skips the dialogue and cuts to two free-camera views. The world and actors come from the game project.

The game built with zero warnings and errors. All 620 core tests passed. A separate playback test triggered the relic drain and confirmed the interrupt. Four streamed positions and a return to the origin were checked against the earlier build. All previous box sizes and transforms matched. The foreground cherry trunk adds one collider at (−12.8, 1.46, 12.8), outside the fighting ring.

A local party model kept its field lighting through world rebuilds. Its shadow-casting mesh count went from 96 in Soul Society to 109 in Karakura and Hueco Mundo, then back to 96 on return. This test did not use a network connection. A warm opening frame with the HUD visible reported 2,938 draws, down from 3,195 on the same machine. Render counts include shadow passes and vary with pose and camera. These results do not predict performance on other hardware.

## Repeat the visual check

The [capture script](SpringReview.cs) and [scene](review.tscn) run in a scratch copy of the project. They use the game’s normal world builder and shaders. They create a test character in a separate Godot profile, advance the first encounter, move the camera to the landmarks and test party materials on realm changes.

Copy `game/` and `src/BleachRpg.Core/` to a fresh folder, omitting build caches. Put both review files at the root of the copied `game/` folder. In that copy of `project.godot`, change `config/name` to `"Spring Visual Review"`. With .NET 10 and Godot 4.8 Mono available, run the following in the scratch folder.

```powershell
dotnet build game/BleachRpg.csproj
godot --headless --path game --import
godot --path game res://review.tscn --audio-driver Dummy --resolution 1440x900 --fixed-fps 60 --disable-vsync
```

The script saves PNGs beside the copied game folder and prints render counts and local frame intervals. The before images came from the earlier project snapshot. The viewer retains the separate [lighting study](../study/materials.png) and [concept painting](../academy.png) for comparison.

## Texture sources

The built-in image generation tool produced two new textures from the prompts below. The game loads them through [SocietyAtmosphere.cs](../../../../game/scripts/adventure/SocietyAtmosphere.cs).

### [Mountain panorama](../../../../game/art/society/ridge.png)

> Use case: stylized-concept. Generate a production 3D game sky backdrop texture for a beautiful cel shaded fantasy Japanese spirit academy. Full bleed extra wide 3:1 landscape panoramic cylindrical strip with seamless horizontal concept, horizontal horizon, NO foreground or people. An exquisite intricately painted premium anime action RPG skybox of blue forested mountains rising above a Japanese medieval valley in spring. Top half of the canvas is open clear saturated cornflower blue sky fading to luminous powder blue with a handful of richly shaped white cumulus clouds with subtle periwinkle shade and sunlit ivory edges. No actual sun on image. Bottom half is layered mountains and forested blue-gray hills with a faint, distant traditional Japanese castle town of tiny rooftops at valley bottom. All terrain is distant, restrained atmospheric color. Medium-high varied ridges and graceful diagonals, a V shaped gap between mountain peaks in the exact horizontal center, alternating soft blue haze and crisp brushy rock faces, warmer lit patches of pine on left slopes, with at least four layers visibly receding into luminous mist and much smaller subsidiary peaks. Bottom 15% only is slightly darker desaturated blue pine hills sprinkled with tiny pale cherry trees and the faraway very small charcoal tile roofs and silhouettes of one or two pagodas. Luminous cinematic painted 2D anime landscape background art, detailed elegant and crisp, no line art. Keep colors of all mountains in the blue family with soft slate blue contrast, no snow peaks, no volcanoes. No framing element, no characters, no close buildings, no power lines, no giant tree, NO foreground plants at any edge, no text or interface, no borders, no watermark. Wide horizontal panoramic composition.

### [Blossom spray](../../../../game/art/society/blossom.png)

> Create a single transparent-background game sprite of one delicate spray of pale Japanese cherry blossoms for a gorgeous premium cel-shaded 3D action RPG foliage texture. Real alpha cutout. Square composition. In isolation on transparency, just one airy asymmetrical roughly oval cluster of about forty tiny pale shell-pink sakura flowers in several loose clumps, with gaps and a few buds, connected by a couple of very slender, barely visible reddish forked twigs inside the flowers. The outer edge is lacy, pierced, has fine petal shapes extending to the edges. The flower heads are small, delicately pointed, five petals, facing various directions, with a few peach stamen marks, little glimpses of muted crimson young leaves behind some of the flowers. Full blooming mass with many natural negative spaces, everything fully within frame with 4 percent padding. Colors ivory and peachy blush on top to warmer rose pink to dusty lilac shadow below. High quality painted anime game texture, no ink outlines, sharp graphic painterly silhouettes, tasteful detail, elegant subtle three-tone painted value grouping. No long branch, no trunk, no vases, no arrangement, no detached petals, no large hero flower, no big green leaves, no clouds, no cast shadow, no glow, no scene, no background. One flower cluster only. It will be repeated on cut-out cards on a three dimensional tree.
