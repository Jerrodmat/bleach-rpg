# Canon coverage audit — 2026-12-23 sprint baseline

**Baseline:** `dd8ee09d9aa09e12caa809413907666c0c4a8f43`. This is a source/data coverage audit, not a gameplay, rendering, or asset acceptance result. The 123-row exploratory character list is a candidate map, not a request to create 123 new schools. The five paths already contain **209 school keys**: 69 Soul Reaper, 40 Quincy, 26 Hollow, 27 Fullbringer (16 Fullbring; 11 TV-only Bount equipment), 47 Arrancar. A `new("…", Discipline.…` constructor count by route in `game/scripts/adventure/SchoolCatalogProgress.cs` matches the school rows in [schools.md](schools.md). Preserve current key spelling, order, route/party indices, and saves. [Blade](../../game/scripts/adventure/BladeTitlesProgress.cs), [bow and Fullbring](../../game/scripts/adventure/BowTitlesProgress.cs), and [mask/Arrancar](../../game/scripts/adventure/MaskTitlesProgress.cs) title tables are the display source, not new school definitions.

## Lore provenance rubric (required before any new form)

| Rank | Meaning | Production rule |
|---|---|---|
| M | Original manga or manga power corroborated by the official anime | Prefer these for recognizable core releases. Cite chapter, published volume, or official synopsis/glossary. |
| T | Original TV/TYBW anime-exclusive power, form, or explicit expansion | Label when anime-only; TYBW additions are not necessarily depicted in the original manga. |
| N | Licensed novel continuity | Optional/labeled; not silently treated as shown in manga/TV. |
| L | Official licensed game-exclusive form | Reference only; do not promote to manga/TV canon or copy assets. |
| G | Original adaptation/mechanic, generic power progression, or explicit fan concept | Always label game-original in UI/docs when it could appear to be a canonical release. |
| U | Unnamed, unrevealed, uncertain, or not yet source-verified | Do not invent an official name, full ability, or form. A neutral descriptor and source-inspired kit are acceptable. |

Ranks are provenance, not strength or production readiness. A verified name does not prove the game has its correct silhouette, techniques, pose timing, or cinematic sequence. Current schools compress abilities into original setup/payoff pairs; keep damage/controls/telegraphs deterministic while changing presentation.

## 1. Shinigami: map before adding

Every named school in the proposed primary roster except the character with an unrevealed blade maps to an existing save key or existing fighting-style school. Read `BladeRegalia.cs` (stage-aware geometry), `SchoolSignatureProgress.cs` (selected stage-specific techniques), and `BladeTitlesProgress.cs` before authoring a new release.

| Character / source ability | Existing key(s), title coverage | Actual gap / priority |
|---|---|---|
| Ichigo | `Night Arc` Zangetsu/Tensa Zangetsu; `Black Zenith` Final Getsuga/Mugetsu; `Broken Horn` (Hollow route) | **P1** late dual true Zangetsu/true Bankai and horn-of-salvation hybrid presentation distinct from early cleaver/katana and full Hollowfication, with source-specific flags. No second Zangetsu school needed for early forms. |
| Rukia | `Winter Veil` Sode no Shirayuki/Hakka no Togame | P0 polish white, still-body freeze and gradual thaw, not generic blue ice. |
| Renji | `Spine Whip` Zabimaru/Sōō Zabimaru | **P1** earlier Hihiō Zabimaru bone serpent vs true articulated gauntlet/large blade. Existing true form currently uses expanded chain geometry: make the silhouette faithful rather than add a duplicate core school. |
| Byakuya | `Orchid Rain` Senbonzakura/Kageyoshi | P0 polish controlled pink blade swarms, columns, Senkei; separate Gōkei and Shūkei compositions as optional techniques, not duplicate schools. |
| Urahara | `Red Loom` Benihime/Kannonbiraki Benihime Aratame | P0 crimson glyph/mesh then reconstruction figure and stitches. |
| Aizen | `Still Mirror` Kyōka Suigetsu/"Still Mirror (fan-concept Bankai)" | Do not invent a canon Bankai. Current explicit G tag is correct; Hōgyoku stages are a separate transformation if added. |
| Gin | `Viper Reed` Shinsō/Kamishini no Yari | P0 polish blade root-to-tip extension, ultrafast retract and bounded lethal-mark adaptation. |
| Yamamoto | `Ember Compass` Ryūjin Jakka/Zanka no Tachi | P0 polish early flame volume vs late charred blade and reduced outward flames; later directions are separate techniques. |
| Toshiro | `Rime Crown` Hyōrinmaru/Daiguren Hyōrinmaru | **P1** mature complete Bankai after flowers fade; [blade-references.md](blade-references.md) expressly confirms this omitted. |
| Kenpachi | `Wild Cleaver` Nozarashi; AdvancedTitle=null | **P1** depicted but unnamed Bankai (red skin, horns, broken-looking cleaver/self-strain), distinct from Shikai. Use `Unnamed Bankai` markup, not invented title. |
| Soi Fon | `Hornet Moon` Suzumebachi/Jakuhō Raikōben | Existing two stings and missile; P0 preserve assassin tradeoffs/visibility, recoil. |
| Shunsui | `Shadow Play` Katen Kyōkotsu/Karamatsu Shinjū | Existing setup/payoff; P0 distinct multiple-act choreography, finite cost/avoidance. |
| Mayuri | `Gold Miasma` Ashisogi Jizō/Konjiki Ashisogi Jizō | Existing named release; **P2** distinguish modified Konjiki Ashisogi Jizō: Matai Fukuin Shōtai as version of same blade; don't relabel all generic attacks. |
| Shinji | `Backwards Sun` Sakanade/Sakashima Yokoshima Happōfusagari (T/N) | Existing both; single-target boss fallback should be visibly original, not literal crowd conversion on lone foe. |
| Unohana | `Scarlet Bath` Minazuki/Minazuki | Existing two same-sounding names represent different visible forms; exact blood-stage mechanism U, visibly distinguish Shikai manta vs Bankai blood blade. |
| Komamura | `Iron Regent` Tenken/Kokujō Tengen Myō'ō | **P1** Dangai Jōe + humanification; separate high-cost armorless manifestation. Tenken is the actual Shikai name (not Tengen). |
| Ikkaku | `War Drum` Hōzukimaru/Ryūmon Hōzukimaru | Existing; improve chained axe silhouette, gauge. |
| Ukitake | `Twin Rivers` Sōgyo no Kotowari | Unrevealed Bankai U; concentrate on paired-weapon absorption/reflection. |
| Rose / Kensei / Tōsen | `Gilt Strings` Kinshara/Butōdan; `Blast Cuffs` Tachikaze/Tekken; `Mute Bell` Suzumushi/Enma Kōrogi + `Cricket Wings` Grillar Grillo (Arrancar) | Existing distinct styles; Tōsen's hybrid is not a Bankai alias. |
| Sasakibe / Isshin / Kira / Rangiku / Momo | `Thunder Veil`, `Scorched Moon`, `Bent Scales`, `Ash Drift`, `Plum Spark` | Existing Gonryōmaru/Kōkō Gonryō Rikyū; Engetsu, Wabisuke, Haineko, Tobiume. Latter four Bankai U. |
| Hisagi / Yumichika / Omaeda / Isane / Hanataro | `Twin Harvest`, `Violet Plume`, `Iron Globe`, `Three Peaks`, `Red Salve` | Existing Kazeshini/Fushi no Kōjō (N), Ruri’iro Kujaku, Gegetsuburi, Itegumo, Hisagomaru/Akeiro Hisagomaru. *Akeiro is Shikai not Bankai; Itegumo ice is G*. Do not invent other Bankai. |
| Yachiru / Nanao / Kaien | `Triple Shadow`, `Sacred Mirror`, `Spiral Pool` | Sanpo Kenjū, inherited Shinken Hakkyōken and Nejibana covered; no conventional confirmed Bankai for these slots. |
| Hiyori / Love / Lisa | `Sawtooth`, `Ember Mace`, `Black Darter` | Kubikiri Orochi, Tengumaru, Haguro Tonbo; unknown Bankai, ordinary Visored mask `Split Visor`. |
| Yoruichi | `Static Palm`, `Storm Cat` and `Cicada Shell` motifs | Shunkō and lightning beast covered; Zanpakutō/Bankai U. |
| Ichibe / Senjumaru / Tenjiro / Oetsu / Kirio | `Black Script`, `Fate Shuttle`, `Golden Baths`, `Bare Steel`, `Spirit Orchard` | Covered: Ichimonji/Shirafude (Shin’uchi, not a conventional Bankai), Shigarami/Shatatsu Karagara Shigarami no Tsuji (TYBW T), Kinpika, Sayafushi, Tree of Life. No invented Bankai for the last three. |
| Iba | Generic sword / Zanjutsu only | **P3/U:** unique name and ability not verified; deliberately omit until evidence. |

## 2. Other paths: exact coverage of the exploratory candidates

### Hollow & Arrancar movement/lineage

All six requested evolutionary tiers are implemented in `HollowEvolutionProgress.cs` (Small, Medium, Large, Menos Grande/Gillian, Adjuchas, Vasto Lorde), with distinct scaling, quest gates and save migration: **do not add these again**. Small/medium/large labels are G size progression; Menos Grande is Gillian in the game. `Choir Maw`, `Lone Hunter`, `Ivory Hunter` are school motifs, not evolution duplicates. `HollowEvolution.cs` handles body design. Arrancar is an independent route with an aspect system (Halcón/Escorpión/Toro), Resurrección and Segunda in `ArrancarProgress.cs`, `ArrancarQuestProgress.cs`, and `ReleaseState.cs`. Transition from a Hollow save to Arrancar is not established by this audit; **P2** investigate whether story/route conversion is wanted before designing it (no destructive migration).

| Arrancar | Existing key(s) | Gap |
|---|---|---|
| Grimmjow / Harribel / Ulquiorra | `Blue Prowler` Pantera, `Sky Panther` darts; `Flood Shark` Tiburón, `Rain Shark` La Gota/Cascada; `Dark Pinion` Murciélago, `Black Antlers` Segunda Etapa | All requested initial four releases present; improve silhouette and actual skill identity, distinct Oscuras vs Lanza. |
| Remaining Espada incl former Nelliel | `Wolf Arsenal` Los Lobos; `Grey Breath` Arrogante; `Jade Lancer` Gamuza + `Twin Flare` Cero Doble; `Mantid Guard` Santa Teresa; `Many Eyes` Brujería; `Pink Marionette` Fornicarás; `Glass Hunger` Glotonería; `Anger Engine` Ira | Every listed core release already has a school. P0/1 presentation for wolves, decay, centaur, scythes, eye marks, replica, assimilation, rage scale. |
| Luppi / Dordoni / Cirucci / Gantenbainne | `Eight Ribbons` Trepadora; `Windmill` Giralda; `Wing Sickle` Golondrina; `Sun Fists` Dragra | Existing schools. |
| Wonderweiss / Tesla / Loly | `Fire Eater` Extinguir; `Beast Tusks` Verruga; `Poison Legs` Escolopendra | Existing. |
| Apache / Mila Rose / Sun-Sun | `White Stag` Cierva; `Gold Pride` Leona; `River Coil` Anaconda; `Chimera Heart` Quimera Parca/Ayon | Existing trio and collective motif. |
| Findorr / Abirama / Poww / Charlotte / Ggio | `Red Claw` Pinza Aguda; `Gold Eagle` Águila; `Leaping Whale` Calderón; `Briar Queen` Reina de Rosas; `Saber Cat` Tigre Estoque/El Sable | Existing. |
| Nirgge Parduoc / Rudbornn | `Tusk Wall` Mamut; `Skull Orchard` Árbol | Existing. Exploratory design mistakenly listed Nirgge's release as Ninguna; do not add a new key from that list. |
| Tōsen / Grand Fisher | `Cricket Wings` Grillar Grillo; `Deep Angler` Grand Fisher (Hollow route) | Tōsen release covered; Grand Fisher Arrancar has visible form, but named Resurrección not verified (U). No duplicate. |

**P1 status/provenance issue:** `ReleaseState.Advance` allows generic Segunda after quest; no per-school condition in that method. Canon-specific second form known here is Ulquiorra. Preserve player power progression and network encoding, but label other school's higher tier a game-original heightened release, not a documented canon Segunda. Likewise `ReleaseTitles.StageTitle` selects title based on generic stage. Verify actual UI for `Black Antlers` before changing labels; it intentionally uses Murciélago until second form. See official [anime glossary](https://bleach-anime.com/keyword/) for Resurrección and uncertainty of its second tier.

### Fullbring (already covers every original-series main candidate)

| Source ability | Key(s) |
|---|---|
| Ginjo Cross of Scaffold / merged Fullbring | `Cross Pendant`, `Empty Pendant` |
| Tsukishima Book of the End | `Folded Page` |
| Chad right/left arm | `Giant Cuff`, `Skull Glove` |
| Orihime Shun Shun Rikka / Shiten Kōshun | `Flower Pins`, `Four Petals` |
| Riruka Dollhouse | `Pocket Room` |
| Yukio Invaders Must Die | `Arcade Pad` |
| Jackie Dirty Boots | `Storm Boots` |
| Giriko Time Tells No Lies | `Brass Watch` |
| Shishigawara Jackpot Knuckle | `Lucky Charm` |
| Ichigo partial badge / completed Fullbring | `Worn Badge`, `Black Badge` |
| Generic object soul manipulation and Bringer Light | `Rubber Band`, `Loose Laces` |

**Genuine P2 gaps:** distinct late Ginjo hybrid/Bankai-looking manifestation (current `Empty Pendant` is merged Fullbring, no named Bankai in title); use canon shown but title U. Aura Michibane is novel N if novel scope is intentionally added, not needed for the requested manga/anime core. Existing Bounts (Messer, Goethe, Dalk, Fried, Guhl/Günther, Nieder, Ritz, Baura, Gesell, Waineton, Bitto) are TV-only and are mapped as Fullbring game adaptations, **not** canon Fullbringers. Distinct object-soul rule, props, and visual maturation are larger gains than another Fullbring school; keepsake system and attunement already in `FullbringProgress.cs`.

### Quincy (all letters already keyed)

| Schrift / source | Existing key |
|---|---|
| A Antithesis (Uryū) | `Polar Shift` |
| A Almighty (Yhwach) | `Forked Future`, advanced explicitly game-original royal manifestation |
| B, C, D, E, F | `Broken Scales`, `Nerve Tree`, `Dose Measure`, `Blast Seed`, `Dread Briar` |
| G, H, I, J | `Gorge`, `Cinder Finger`, `Iron Letter`, `Closed Cell` |
| K unknown, L, M, N unknown | `Clockwork Eye`, `Heart Halo`, `Giant Heart`, `Wind Pistol` |
| O, P, Q, R, S | `Kill Tally`, `Heavy Arms`, `Unsaid Word`, `Great Voice`, `Ring Hero` |
| T, U, V | `Sky Circuit`, `Blind Seam`, `Meteor Sketch` |
| V (Vanishing Point, Gremmy-created entity) | `Absent Star` |
| W, X, Y (Loyd/power), Y (Royd/memory), Z | `Bent Arrow`, `White Barrel`, `Stolen Face`, `Stolen Memory`, `Blood Marionette` |
| Ryūken/Masaki basic Quincy ability | `Silver Kite`, `Blue Veins`, `Red Artery`; no unique Schrift located for either (U) |
| Core Quincy techniques / forms | `Silver Circuit`, `Glass Capsule`, `Sky Runner`, `Puppet Frame`, `Halo Engine`, `Broken Glove`, `Hollow Medal`, `White Choir` |

**P1** per-character Vollständig silhouettes, source-verified labels (several titles are null), Uryū progression and The Almighty’s non-canonical winged/royal visual treatment. No new letter schools. K/N names are unknown U; existing labels correctly preserve their letters. `SchriftProgress.cs` Anchor/Horizon/Tithe/Echo are four original G aptitude passives and use separate counters; explicitly label those as game originals rather than confusing with canonical A/H/T/E. Letzt Stil and Vollständig are distinct source transformations though sequentialized in gameplay. Existing `ReleaseState.Advance` is route based, not lore based. Improve labels and composition without changing cooldown authority or making Yhwach a canonical Vollständig bearer. Do not assign named Vollständig based solely on a silhouette or fan translation.

## 3. Real production queue (no new duplicate schools)

| Priority | Scope | Verification before completion |
|---|---|---|
| P0 | Finish distinct VFX and choreography on existing nine Shinigami, four requested Arrancar forms, six Hollow stages, two Quincy and ten core Fullbringer keys. Use source-inspired authored assets; no asset ripping. | Actual fixed-camera captured casts and release stages; distinct silhouette, color hierarchy, windup/contact/recovery, audiovisual sync; don't move/break actual hitboxes/AI. |
| P1 | Source-faithful stage gaps: unnamed Nozarashi Bankai; Hihiō vs true Sōō Zabimaru; complete mature Daiguren; early/true/horn Ichigo; Kokujō/Dangai Jōe, Espada and Sternritter bespoke secondary presentation. Keep current keys; a minimum new stage variant requires save/party-bit review. | In-game unlock and display tests, screenshots before/after; same damage/legacy saves. Never add hidden generic form labels as canon. |
| P1 | Lore-label correction: stage display currently `Bankai · {AdvancedTitle ?? Title}` and `Vollständig · {AdvancedTitle ?? Title}` for generic route stages. Akeiro Hisagomaru (Shikai), Shirafude Ichimonji (Shin’uchi), Mugetsu (technique), Sōkotsu (technique), Kikōō (ceremony), unknown/unnamed releases and original G variants should say what they are. | Test unknown canon title, explicit original title, actual named form, proper title at release stage, F1 and party HUD. Preserve old string keys and progression; differentiate presentation labels from mechanics. |
| P2 | Distinct coverage for source techniques within existing schools (Kidō incantation families, Yamamoto four directions, Byakuya named variants, Ginjo late hybrid, Mayuri modification, richer physical animations). | New moves require resource/telegraph/counterplay and readme source rank; don't duplicate a core school for each move. |
| P3 | Truly obscure/novel/TV-only unrepresented powers; e.g. novel Aura, novel weapon roster. Only add after official source check and scope approval; unknown canonical abilities omitted. | Exact primary reference, not just fan wiki, and case file with move/rig/palette/test. |

This is **not** an assertion that every named release ever published has been implemented. Coverage means a catalog key and two attacks exist; quality and fidelity remain to be tested. The listed genuine core gaps are based on the inspected source and explicit docs, while obscure unrepresented candidates remain verification backlog. Do not claim 209 independent canonical transformations: the total includes abilities, equipment, anime-only motifs and original adaptations.

## 4. Primary reference index

- [Official anime glossary](https://bleach-anime.com/keyword/) (Japanese, source ranks M/T): Senbonzakura columns, Daiguren ice petals and completed form, Urahara reconstruction, Kyōka Suigetsu, Katen games, Resurrección, Letzt Stil distinction, Quincy X/M/V. [TYBW characters](https://bleach-anime.com/en/character/) and [episode 27](https://bleach-anime.com/en/story/?id=27) (Senjumaru and Ichibe); [episode 36](https://bleach-anime.com/en/story/?id=36) (Shunsui). Some official pages specify only story beats, not every spelling/technique.
- VIZ original manga [chapters](https://www.viz.com/shonenjump/chapters/bleach), [Arrancar volume 40 preview](https://www.viz.com/blog/posts/manga-bleach-vol-40-preview-715), and [Fullbring arc overview](https://www.viz.com/blog/posts/manga-bleach-vol-49-51-review-1246), [volume 51](https://www.viz.com/manga-books/manga/bleach-volume-51/product/2851). Use actual readable licensed chapters/official synopsis to confirm late releases.
- [Licensed Brave Souls roster](https://www.bleach-bravesouls.com/en/character/) differentiates primary, novel and original variants. Individual official ability pages: [Ginjo](https://www.bleach-bravesouls.com/en/character/ginjo.html), [Tsukishima](https://www.bleach-bravesouls.com/en/character/tsukishima.html), [Riruka](https://www.bleach-bravesouls.com/en/character/riruka.html), [Yukio](https://www.bleach-bravesouls.com/en/character/yukio.html), [Chad](https://www.bleach-bravesouls.com/en/character/sado.html), [Jackie](https://www.bleach-bravesouls.com/en/character/jackie.html), [Giriko](https://www.bleach-bravesouls.com/en/character/giriko.html), [Shishigawara](https://www.bleach-bravesouls.com/en/character/shishigawara.html). The licensed game includes original variants; its roster is a reference, not permission to rip assets.

- [Official TYBW interview with Renji actor Kentarō Itō](https://bleach-anime.com/special/interview03/32.html): confirms the winding segmented Hihiō form contrasted with the dual-looking true Sōō form, recalls Ichigo's forged dual blades, and describes Kubo/director asking for restrained, grounded delivery for true Bankai. [VIZ early-arc overview](https://www.viz.com/blog/posts/manga-bleach-3-in-1-1795) also places the initial Bankai in the fight with Byakuya.

## CANON-02 release display implementation status
The production change was applied to `game/scripts/adventure/ReleaseTitlesProgress.cs` with a focused new `tests/BleachRpg.Core.Tests/ReleaseProvenanceTests.cs` and no other shared edits. Isolated test restore succeeded; MSBuild crashed in ProjectRootElement loading before compilation. Cloud executor then disappeared/reconnected with empty scratch root at Dec 22 23:46 CT. Cannot claim any new tests passed. Code is retained in separate recovery note for root to reapply before testing.
