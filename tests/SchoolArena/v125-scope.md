# v125 modular adventure candidate

The v124 base is retained. The v125 candidate includes 18 optional component groups from Wave 4. The original frozen integration passed 56/65 native rows and 37/37 new domain tests, including all 16 earlier regression rows. After fixture-only corrections, 13/14 reruns passed, giving 64/65 effective native cases. The only remaining failure is the blade-lock winning-contact quality gate, which is excluded. The reduced cut and recovered components require independent combined native replay and export.

## Exact optional arguments
Pass after the Godot user argument separator:
- hymn-refrain, --toll-countercurrent, --twin-rivers-draw, --dune-pack, mastered-rivals mirror-relay
- oath-roles, backward-arrow, hueco-aquifer, art-mastery-overview, first-hunt-recovery
- flood-shark-reveal, travel-look-ahead, --karakura-road-filtering, defense-readout
- --protect-aerial-counter, --magistrate-writ-route, return-routes, hotbar-pair-guide

Existing eligibility and paid action rules still apply. Direct launch stays unchanged.

## Reproduction and holds
All QA fixture source is stored outside the shipping runtime. When reproducing in a disposable source copy, copy fixture C# from tests/SchoolArena into game/scripts/adventure; corresponding .tscn files into game/scenes/main, except the defense_readout_check, flood_shark_reveal_check, hotbar_pair_guide_check, and travel_look_ahead_check scenes which use game root as their exact run path. Build/import Godot Mono and use fresh isolated test user directories required by the fixture code. Do not invoke fixtures against real saves.

The original W4 run held aerial counter, return-route positive cases, hotbar pairing and Magistrate route because of fixture initialization, position, viewport and same-location movement assumptions. All of their exact native reruns passed with fixture-only changes retaining every original assertion; no runtime change was needed. Blade-lock remains excluded (99/124 genuine winning blade contacts, 79.84%, below the original 80% requirement). Its later acting-only candidate remains unverified. QA-only economy/character archive checks are not production features. No new character assets, audio or provider-derived art included.
