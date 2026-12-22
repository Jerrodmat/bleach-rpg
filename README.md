# Bleach Action-RPG (Godot 4.8 C# Vertical Slice)

A 3D stylized *Bleach* Action-RPG engineered for **solo play + 4–12 player co-op/PvP**, built with **Godot 4.8 (.NET 10 / C#)**, **Jolt Physics**, and a **$0 / 100% plain-text AI-authored** pipeline (zero external paid assets, zero binary blobs).

## Architecture Highlights
- **Engine:** Godot 4.8 (.NET 10 / C#), Jolt Physics, native Apple Silicon Metal / Forward+, 60 Hz fixed combat tick.
- **Pure C# 60 Hz Simulation Core (`src/BleachRpg.Core`):**
  - Hierarchical Gameplay Tags & Deterministic GAS Attribute/Modifier Pipeline (with clamped ±35% Reiatsu Crush soft scaling)
  - **9 Compositional Ability Primitives** & **Pure-Projection Layered Hotbar Stack** (`BaseRace → ReleaseTier1 → ReleaseTier2 → Overlay → Contextual`)
  - Deterministic **60 Hz Combat FSM** (130 ms input buffer, 180 ms perfect parry, actor-local hitstop, 250 ms history ring buffer)
  - Authoritative **Sword Clash Arbiter** (33–83 ms bounded RTT grace window, anti-macro 3-Beat Blade-Lock Tempo Duel, Tactical Reiatsu Surge, "Favor the Escaper" Shunpo Zanzo cancel) & **`BeamClashEntity`** tug-of-war
  - **Autonomous 3-Phase Boss AI (`Grimmjow — Espada #6`)** & **Recruitable AI Squadmates (`Uryu` & `Shinji`)** with dynamic Co-op HP scaling (`1.0x / 1.55x / 2.05x / 2.45x / +0.35x`), Cross-Faction Provisional Truce, Co-op Clash/Beam Assists, and Chain Awakening Resonance Bursts
  - Atomic **Contested Seat Ledger** + monotonic **Local JSON Persistence**
- **Automated Test Suite (`tests/BleachRpg.Core.Tests`):** 12 xUnit tests covering GAS layering, Vaizard recovery cancels, Kido chant mastery (75%/100%/130%), Blut mutual exclusion + swap ICD, Vollständig 3D flight, Sword/Beam Clashes, Boss phase gates, Squadmate assists, and save versioning.
- **3 Isolated Realms (`RealmManager`):** `Karakura Town` (`0.75x`), `Seireitei` (`1.25x`), and `Hueco Mundo` (`1.40x`) running in isolated `SubViewport(OwnWorld3D = true)` Jolt worlds centered at `(0, 0, 0)`.
- **$0 Procedural Art, VFX & Audio:** Articulated cel-shaded anime rigs animated at 60 Hz, 5 custom `.gdshader` shaders (Bleach Cel, Inverted-Hull Ink Outline, B&W Ink Impact Flash, Energy Beam, Domain Bankai Dome), and real-time 16-bit PCM synthesized anime SFX (`ProceduralAnimeAudio`).
- **Unified Authoritative Binary (`UnifiedServerBootstrap`):** Solo Loopback (`127.0.0.1`), live ENet UDP Host/Join (`:7777`), and dedicated `--headless --server` mode from the exact same codebase.

## Repository Layout
```text
docs/
  design/                # Canonical GDD baseline
  architecture/          # Locked $0 Godot 4.8 C# technical spec
src/
  BleachRpg.Core/        # Engine-independent 60Hz combat, GAS, AI, clashes, progression, persistence
tests/
  BleachRpg.Core.Tests/  # xUnit test suite
game/                    # Godot 4.8 (.NET 10) project
  data/                  # Externalized canon Bleach JSON packs (abilities, transformations, races)
  scenes/                # Plain-text .tscn entry scene
  scripts/               # Godot C# runtime adapters (combat, AI, VFX, audio synth, ENet, realms, HUD)
  shaders/               # 5 custom Tite Kubo / Bleach cel, outline, ink flash, beam & Domain shaders
scripts/
  launch_godot.sh        # One-command build + launch helper for macOS Apple Silicon
```

## Quick Start (macOS Apple Silicon)

### 1. Run Core Build & Automated Tests
```bash
export PATH="/opt/homebrew/opt/dotnet@10/bin:$PATH"
export DOTNET_ROOT="/opt/homebrew/opt/dotnet@10/libexec"
dotnet test
```

### 2. Launch in Godot 4.8 (.NET)
1. Download **Godot 4.8 — .NET (macOS Universal)** from [godotengine.org/download/macos](https://godotengine.org/download/macos/) and drag `Godot_mono.app` into `/Applications`.
2. Run:
   ```bash
   ./scripts/launch_godot.sh
   ```
3. Press **Play (`Cmd+B`)** in Godot.

## Controls (Unified 4+4 KBM + 1:1 Gamepad Parity + Clickable HUD Bar)
| Action | Keyboard / Mouse | Gamepad |
| :--- | :--- | :--- |
| Move | `W A S D` | Left Stick |
| Light Combo (`Zanjutsu`) | `LMB` | `X / Square` |
| Guard / Perfect Parry (`180 ms`) | `RMB` | `LB / L1` |
| Heavy / Guard-Break | `E` | `Y / Triangle` |
| Blink-Dash (`Shunpo` / `Sonído`) | `Left Shift` | `B / Circle` |
| Jump / 3D Flight Ascend & Descend | `Space` / `Left Ctrl` | `A` / `L3` |
| Target Lock-On | `Tab` / `Middle Click` | `R3` |
| Attack Arts (Slots 1–4, Hold `3` to Chant) | `1`, `2`, `3`, `4` | — |
| Defense / Utility Arts | `Q`, `F`, `X` | — |
| Instant Overlay / Stance Flip (`Hollow Mask` / `Blut`) | `R` | — |
| Progressive Release (`Shikai → Bankai` / `Resurrección` / `Vollständig`) | `V` | `D-Pad Up` |
| Cycle 3 Realms (`Karakura → Seireitei → Hueco Mundo`) | `G` | `Back / Select` |
| Quick Controls (also clickable on top HUD bar) | `F1` AI Squad · `F2` Switch Race · `F3` Save · `F4` Rematch · `F5/F6/F7` Host/Join/Solo · `K` Clash · `B` Cero | — |
