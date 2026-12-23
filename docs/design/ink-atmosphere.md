# WORLD03 — ink-painted atmospheres

A coherent, deliberately graphic sky pass to complement the massive original vista landmarks. No new light, texture, particles, fog volume, world geometry, or paid assets. No changed combat illumination, exposure, existing clock, weather curve, ground shader or authored skyline texture.

- **Karakura:** moving clouds gain a dark cool painted crease and warm silver edge; dusk has a stronger horizon band, rain/night attenuate the added detail. Preserves real city silhouettes and day/night/rain transitions.
- **Soul Society:** over the existing valley art, indigo shadow depth contrasts with broad gold brush-cloud rims, protected around the original sun disk.
- **Hueco Mundo:** near-black violet/indigo lower sky and a thin cold halo around the existing crescent, low flowing spirit-mist highlights using existing drift noise. Existing skyline texture, UV/mask, missing-asset fallback and moon disk stay intact.

Overworld default on. Duel default off. For real PC A/B launch the executable with Godot user arguments `-- sky-ink-off`; exact prior shader image path runs when the uniform is zero. The live internal fallback setter changes only the sky material uniform. No extra texture or cloud-noise calls. The small sky ALU addition has not been measured on a GPU; test hardware frame pacing during review.

Native `InkAtmosphereCheck`: actual WorldArt.Built realms, default + clamped native fallback/restore, native sampler identities, actual light/fog/petal values + descendant identity, five live town clock samples in both modes, original duel sky. Headless verifies real material parameters, not pixels. On PC capture comparable views of the Karakura relay at daylight/dusk/night/rain, Soul Society bell facing valley/sun, Hueco Glasswood toward crescent; compare same camera before/after and a nearby fight's attack-warning readability. Judge actual screenshot contrast, sky clipping/overexposure, weather continuity and real frame pacing; revert with the flag if the atmosphere distracts from combat.
