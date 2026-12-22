# Locked Technical Architecture Spec ($0 / 100% AI-Driven / Godot 4.8 C#)

## 1. Locked Decisions
- **Engine:** Godot 4.8 (.NET 10 / C#), Jolt Physics (default), native Metal on Apple Silicon, Forward+/Mobile, strict `snake_case` resource paths (prevents macOS→Windows `.pck` case-sensitivity crashes).
- **Budget & Workflow:** **$0 total cost**, **100% AI-driven engineering** (all scenes `.tscn`, shaders `.gdshader`, data packs `.json`, combat engine `.cs`, and tests `.cs` authored as plain text).
- **IP & Distribution:** Private Friends-Only Build using canon *Bleach* names stored cleanly in `game/data/*.json`. Never upload builds publicly or rip official game assets.
- **Hosting & Persistence ($0/mo Unified Binary):**
  - Single authoritative server codebase (`UnifiedServerBootstrap`).
  - Solo = embedded `127.0.0.1` loopback server (zero separate single-player codebase).
  - Friends = Direct ENet UDP (LAN/port-forward) or EOS Connect P2P Relay (`EOS_ECT_DeviceID` / OpenID — zero Epic Store or Brand Review) + Cloudflare Workers/D1 ($0, no 7-day auto-pause) for cloud saves & atomic contested seats.
  - Optional future upgrade: drop the exact same headless binary onto a ~$5.35/mo OVHcloud US VPS + SQLite WAL + Litestream → Cloudflare R2.

## 2. Core Simulation Architecture (`src/BleachRpg.Core`)
- **Tick Rate:** Fixed **60 Hz** (`16.67 ms/tick`). All windup, active, recovery, parry, and hitstop timings are integer ticks.
- **9 Compositional Ability Primitives:** `MeleeComboChain`, `DirectionalDash`, `ProjectileVolley`, `ChanneledBeam`, `HoldChargeModulated`, `BarrierAndZone`, `ToggleStance`, `SummonEntity`, `TransformationLayer`.
- **Pure-Projection Layered Hotbar Stack:** `BaseRace (0)` → `ReleaseTier1 (10)` → `ReleaseTier2 (20)` → `Overlay (30)` → `Contextual (40)`. Expiring layers in any order never corrupts hotbar slots.
- **Sword Clash Netcode:** Server `PendingHit` grace window `clamp(ceil(RTT/2 / 16.67) + 2, 2, 5)` ticks (`33–83 ms`) + 15-tick (`250 ms`) history buffer + 3-Beat Blade-Lock Tempo Duel (anti-macro) + 5-tick (`83 ms`) actor-local hitstop + "Favor the Escaper" Shunpo Zanzo cancel.
- **Multi-Realm Isolation:** 3 `SubViewport(own_world_3d = true)` worlds (`karakura_town`, `seireitei`, `hueco_mundo`) all centered at `(0, 0, 0)` with diegetic Garganta / Senkaimon async transitions.

## 3. $0 Art, Animation & Audio Pipeline
- **Master Bleach Cel-Shader (`game/shaders/bleach_cel.gdshader`):** Stepped NdotL cel ramp, crushed cool ink shadows (`#0A0D14`), Fresnel HDR Reiatsu rim light, variable-width inverted-hull outlines, and full-screen B&W ink impact flash (`bleach_ink_flash.gdshader`).
- **Characters:** Gate 0 starts with procedural stylized humanoid rigs + modular sockets (Zanpakuto blade/tsuba/wrap/sheath, Hollow mask, wings) so combat feel is tested immediately; Phase 1 transitions to 1 clean CC0-derived Blender anime base mesh (`SkeletonProfileHumanoid`) + 4-channel RGBA dye/emission masks + SDF face shadow map.
- **Animations & Audio:** Mixamo ($0 locomotion) + procedural combat juice (hitstop, curved slash-arc meshes, Zanzo ghost afterimages, mirrored IK clash pose) + Sonniss GDC Free SFX + DOVA-SYNDROME/PeriTune BGM ($0).
