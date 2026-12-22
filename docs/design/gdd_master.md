# Bleach Action-RPG — Master Game Design Document (GDD)

*(Archived canonical design baseline — technical engine/networking/controls upgraded in `docs/architecture/locked_tech_spec.md` for Godot 4.8 C#, $0 budget, and 100% AI-driven dev.)*

## 1. Vision
A 3D stylized Action-RPG set across the **Human World (Karakura Town)**, **Soul Society (Seireitei)**, and **Hueco Mundo (Las Noches)** blending real-time sword clashing with tactical Attack/Defense hotbars, earned transformations, contested faction ranks, and seamless Solo + 4–12 Friend Co-op/PvP.

## 2. Playable Races
1. **Shinigami (Soul Reaper):** Versatile spellblade (Zanjutsu, Shunpo, Chant-Mastery Kido, Bakudo, Shikai → Bankai).
2. **Quincy:** High-mobility marksman & Reishi manipulator (Heilig Pfeil, Seele Schneider melee clash, Blut Vene ↔ Blut Arterie toggle, Ginto/Sprenger, Schrift → Vollständig 3D flight + Sklaverei).
3. **Hollow:** Feral physical predator evolving through milestones (Base → Gillian → Adjuchas → Vasto Lorde, or branch to Arrancar).
4. **Vaizard (Visored):** Shinigami/Hollow hybrid with Mask Stability Gauge, 1-frame Hollow Mask recovery-cancel, dynamic hotbar overrides, and Shikai/Bankai + Mask dual-drain stacking.
5. **Arrancar:** Armored high-speed duelist (Hierro passive guard/reflect, Sonído afterimages, Bala, Cero, Gran Rey Cero, Caja Negación banish, Resurrección → Segunda Etapa).

## 3. Core Solo + Co-op Loop
- **Solo (20–35+ hrs):** 6–8 Story Chapters, Reiatsu Bounties (named mini-boss hunts), Inner World Spirit Mastery duels, Living AI Contested Seat Ladder (13 Captains + 10 Espada), and Solo Raids with up to 3 AI Squadmates (including your own created alt characters).
- **Co-op (2–12 Friends):** Cross-faction partying from Hour 1 (Urahara's Underground neutral hub, Provisional Truce pact, Reiatsu Concealment Cloak, universal cross-race mastery tokens), sub-linear HP scaling (`1.0x / 1.55x / 2.05x / 2.45x / +0.35x`), Co-op Clash Posture Shatters, Chain Awakening Resonance Bursts, Garganta Tear World Invasions, and opt-in Sokyoku Hill 1v1 Spectator Duels.
- **4 Core Pillars (Use-to-Level):** `Zanjutsu`, `Hoho`, `Hakuda`, `Arts` + `Reiatsu Grade (1–100)` with clamped `±35%` Reiatsu Crush soft scaling.
