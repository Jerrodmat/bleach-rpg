# Ability research and adaptation map

This is a reference for the five Adventure origins. Older school names are stable keys in [the catalog](../../game/scripts/adventure/SchoolCatalogProgress.cs). The [gallery](../release-gallery.html) accepts both old keys and current release names. Each school adapts a combat idea to a player rig, with game-specific attack pairings, movement and progression.

Scope includes the [manga](https://www.viz.com/shonenjump/chapters/bleach), the original TV series and [Thousand-Year Blood War](https://bleach-anime.com/en/character/). TV additions are labeled where they change the inventory. Film, novel and mobile game exclusives are outside this pass. There are spoilers for late releases.

## What the game already supplied

The original [release paths](releases.md) and [movement disciplines](movement.md) establish the race before a school changes the player's two personal attacks. Human is the shared prologue. The five selectable paths correspond to [Journey](../../game/scripts/adventure/Journey.cs) routes 1 through 5.

| Route | Existing movement and core arts | Original release choices | Design opportunity |
| --- | --- | --- | --- |
| Soul Reaper | Shunpo, Wind Cut, Bell Sweep, Spirit Ward, Dawnfall | Bellflower bond with Draw, Cadence, Guard or Riposte | A blade's special rule can change how a player approaches the same sword combo. |
| Quincy | Hirenkyaku, Star Arrow, Arrow Rain, Silver Veil, Nova | Anchor, Horizon, Tithe, Echo | Give a bow user a reason to close, reposition or wait for an opening. |
| Hollow | Sonído, Fang Shot, Rend, Devour, Rupture | Hollow, Gillian, Adjuchas, Vasto Lorde | Distinguish predation, ambush and sustained hunting from a sword release. |
| Fullbringer | Bringer Light, Chain Snare, Pulse Reel, Iron Promise, Chain Break | Bracelet, Watch, Wings | Let the object dictate timing, displacement or protection. |
| Arrancar | Sonído, Bala, Crescent, Hierro, Cero | Halcón, Escorpión, Toro and their Segunda forms | Contrast a fast projectile with a committed beam and a close sword attack. |

The six roost techniques and Toll Reversal remain shared. They supply a spare dodge, ward, projectile, wave, life trade, drain and guardian reward. Keeping them separate from personal attacks lets a player change utility without changing the release.

## Soul Reaper

### Why the assassin needs a tradeoff

Suzumebachi rewards hitting the **same place twice**. Jakuhō Raikōben trades the user's usual mobility and concealment for a conspicuous artillery strike with severe recoil. These are distinct tactical ideas. The source does not require the first weapon's mark to prime the second. Linking the two is the game's adaptation. See [Soi Fon's weapons and techniques](https://en.wikipedia.org/wiki/List_of_Soul_Reapers_in_Bleach#Suì-Fēng) and the [VIZ volume 41 battle preview](https://www.viz.com/blog/posts/manga-bleach-vol-41-preview-723).

**Hornet Moon** uses a short Pinprick to identify one target. A repeat sting rewards staying close. Thunder Lance gives a longer payoff during release. A time limit, a target check, a damage ceiling and a defense tradeoff replace the lethal source rule. A normal damage event retains shield and guardian phase checks. The player should see the marked foe, time remaining and lost bonus when protected.

[Training](../../game/scripts/adventure/Training.cs) permits three Hoho and three Hakuda focus. Scaling only with Hoho would let a character keep maximum mobility damage and buy maximum health at the same time. Compare builds at equal Hoho and level. Count chosen defensive focus, long-term defensive allocation and temporary wards. Exclude permanent mastery ranks so practicing a parry never ruins an assassin save. See [school conditions](../../game/scripts/adventure/SchoolProgress.cs).

**Worked comparison.** Use 100 power, the same marked foe inside five seconds and no Hakuda training allocation. These are calculated Thunder Lance values before discipline, faction and target modifiers. They exclude the setup hit. The 380 base receives the 50% bonus only below 30 armor and without a ward.

| Hakuda focus | Ward | Armor | Mark bonus | Thunder Lance |
| ---: | --- | ---: | ---: | ---: |
| 0 | Off | 0 | 50% | 570 |
| 1 | Off | 15 | 50% | 485 |
| 2 | Off | 30 | 0% | 266 |
| 3 | Off | 45 | 0% | 209 |
| 0 | On | 0 | 0% | 247 |
| 3 | On | 45 | 0% | 114 |

The largest change comes when the second point enables counter healing and removes the mark bonus. This is the threshold to evaluate with players. The table concerns the two school moves only. A defensive build still has its ordinary attacks.

### Weapon families and evidence limits

The [school index](schools.md#soul-reaper) maps individual weapons to techniques. The [squad inventory](https://en.wikipedia.org/wiki/List_of_Soul_Reapers_in_Bleach), [blade release guide](https://bleach.fandohub.com/en/articles/zanpakto-chto-eto-shikay-bankay-i-vse-izvestnye-mechi-shinigami) and [substitute's evolving weapon](https://en.wikipedia.org/wiki/Ichigo_Kurosaki) suggest four cases to distinguish during design review.

| Case | Examples | How to read the adaptation |
| --- | --- | --- |
| Two distinct releases | Senbonzakura and Kageyoshi, Sode no Shirayuki and Hakka no Togame, Zabimaru and Sōō Zabimaru | A setup and finale compress a much larger set of variants. Senkei, Gōkei and Shūkei are separate expressions of one blade. |
| A rule that governs a fight | Katen Kyōkotsu's games and Karamatsu Shinjū, Ichimonji and Shirafude Ichimonji | A delayed act or repeat inscription rewards playing by the rule. Literal shared injuries or power erasure could bypass boss phases. See [TYBW episode 36](https://bleach-anime.com/en/story/?id=36). |
| A shape, a partial explanation or a single reveal | Itegumo, Minazuki, Nozarashi, Sōgyo no Kotowari | The forked blade is visible. Its ice effect is a game invention. Minazuki's exact Bankai properties are open to interpretation. Keep Nozarashi's Bankai unnamed and avoid attributing a new Bankai to a blade with only its Shikai shown. |
| Other transformations, equipment or techniques | Final Getsuga Tenshō, the Sōkyoku, Sayafushi, Kirinji's springs, Hikifune's living barrier | These can each suggest a player kit without implying they are equivalent stages of a Zanpakutō. |

The [Visored](https://en.wikipedia.org/wiki/List_of_Bleach_characters#Vizards) supply a hybrid motif. **Split Visor** represents the mask, **Backwards Sun** adapts Sakanade's inversion through counterplay and **Blast Cuffs** uses Tachikaze's repeating impact. A universal mask transformation would be a separate system.

The [TV episode 27 synopsis](https://bleach-anime.com/en/story/?id=27) explicitly names Senjumaru's woven Bankai. Original-series TV additions include Raika, Reppū, Benishidare, Daichimaru, Nijigasumi, Muramasa, Arazome Shigure, Raikū and Sumitsukigasa. Reigai and Bakkōtō are separate concepts. The [anime inventory](https://renote.net/en/articles/32290) is useful for silhouettes, with inconsistent translated names. Cross-check the [Invading Army arc](https://en.wikipedia.org/wiki/Bleach_season_15) before labeling a release.

### Shared disciplines

The four training stats are practical groupings. [Shunpo and close combat](https://en.wikipedia.org/wiki/Yoruichi_Shih%C5%8Din), [Senka and Utsusemi](https://en.wikipedia.org/wiki/Byakuya_Kuchiki) suggest **Static Palm** for Shunkō and **Cicada Shell** for evasion. Grounded sword styles already cover conventional Zanjutsu. Hakuda also includes kicks, throws and the Ikkotsu and Sōkotsu impact family. Their individual animations are separate work.

Use [Kidō classes and casting methods](https://www.animeexplained.com/explained/what-is-kido-in-bleach/) and the [numbered spell index](https://bleachmx.fr/liste-des-sorts-de-kido/) to distinguish effects. A spell number indicates a source technique, not a damage multiplier. Missing numbers are not invitations to invent canon.

| Family | Reference groups | Adaptation boundary |
| --- | --- | --- |
| Hadō | 1 push, 4 bolt, 11 conduction, 31–33 fire and arcs, 54 flare, 58 wind, 63 thunder, 73 twin blast, 78 cutting arc, 88 beam, 90 coffin, 91 converging spears, 96 sacrifice, 99 dragons | **Storm Verse** represents projectile escalation. Confinement, sacrifices and dragons require different costs or areas. |
| Bakudō | 1 restraint, 4 rope, 8 repel, 9 Geki and Hōrin, 21 smoke, 26 concealment, 30 pins, 37 net, 39 shield, 58 search, 61–63 light bars, rods and chains, 73 pyramid, 75 pillars, 77 broadcast, 79 nine points, 81 wall, 99 Kin and Bankin | **Sixfold Seal** represents binding. Sensing and communication belong with exploration or party actions. |
| Kaidō | Restore spiritual energy and heal wounds | **Rain Clinic** ties recovery to a combat action. A dedicated ally-targeted healing spell would need targeting support. |
| Other spells | Fushibi traps, four-beast barriers, forbidden time and space arts, short chants and double casting | Use delayed setups, counters and linked attacks. Avoid freezing the multiplayer simulation. |

## Quincy

The [Quincy equipment overview](https://es.wikipedia.org/wiki/Quincy_%28Bleach%29) separates the bow, reishi collection, tools and techniques. The [official invasion synopsis](https://bleach-anime.com/en/story/?id=17) distinguishes stolen Bankai from Quincy Voll Stern Dich. The [Blut explanation](https://www.oneesports.gg/anime/what-is-blut-vene-blut-arterie-in-bleach/) supplies a useful combat constraint. Attack and protection occupy mutually exclusive states.

| Layer | Source actions | Design reading |
| --- | --- | --- |
| Gathering and shooting | Heilig Bogen, Heilig Pfeil, Licht Regen, Hirenkyaku | Aimed arrow, volley and glide provide three distinct silhouettes. |
| Survival | Blut Vene, Blut Arterie, Ransōtengai | Choose protection or offense. Puppet threads suggest a recovery opportunity after taking damage. |
| Tools | Seele Schneider, Gintō, Heizen, Gritz, Wolke, Sprenger | Dual-purpose blade and arrow, cut, cage, cushion and pentagonal trap. A strong trap needs preparation. |
| Forms | Sanrei glove and Letzt Stil, Vollständig and Sklaverei | A costly last stand and a sustained gathering form are different ideas. Neither needs permanent skill loss. |
| Strategic powers | Shadow travel, medallions, Sankt Zwinger, Sankt Altar, Auswählen | Movement, a bounded ward and spending one's own resources can stand in for world travel or stealing another player's progress. See [episode 26](https://bleach-anime.com/en/story/?id=26). |

The [Wandenreich inventory](https://en.wikipedia.org/wiki/List_of_Bleach_characters#Wandenreich) and [official profiles](https://bleach-anime.com/en/character/) support the following grouping. A Schrift is a rule for a character. It does not identify the character's winged form. The game's Anchor, Horizon, Tithe and Echo are original options.

| Reference letters | Gameplay translation to test |
| --- | --- |
| A Almighty and A Antithesis, B Balance | Forecast a hit, reverse a bounded loss, or counter after a block. Keep the two A powers distinct. |
| C Compulsory, D Deathdealing, E Explode, F Fear | Reward repeated contact, exposure to one threat, planting an explosive, or setting a delayed trap. |
| G Glutton, H Heat, I Iron, J Jail | Recover on close contact, escalate a volley, brace, or bind an ordinary foe. |
| K and N | BG9's machinery and Robert's pistol movement are visible. The reviewed story references do not establish their full Schrift names. Treat school names and mechanics as inventions. |
| L Love, M Miracle, O Overkill, P Power | A marked foe, low-health comeback, capped momentum and short-range force. |
| Q Question, R Roar, S Superstar, T Thunderbolt | Read an opening, burst outward, build a streak, or aim lightning. Q has limited on-screen evidence. |
| U Underbelly, V Visionary, W Wind, X X-Axis | Study a weak spot, prepare a large field, divert an attack or commit to a precise line. |
| Y Yourself and Z Zombie | The twins distinguish physical imitation from copying memories. Blood control suggests a temporary tether. Preserve the other player's agency. |

Vanishing Point is a manifestation associated with the Visionary. It merits a disappearance motif without adding another official letter. Shaz Domino's expanded power explanation comes from supplementary material. Avoid using it to certify manga coverage.

## Hollow and Arrancar

[Hollow evolution and powers](https://en.wikipedia.org/wiki/List_of_Hollows_in_Bleach#Powers_and_abilities_of_hollows) distinguish an evolving predator from an Arrancar who releases sealed power. A Hollow becomes a Menos at Gillian. Adjuchas and Vasto Lorde follow. Cero belongs to the Menos family. The game's [hunt and mutation choices](../../game/scripts/adventure/HollowEvolutionProgress.cs) make progress permanent and offer Talons, Glands, Marrow and Siphon.

| Source family | Mechanics worth separating |
| --- | --- |
| Acidwire, Shrieker, Grand Fisher | Corrosive contact, planted minions with a later detonation, bait and ambush. |
| Numb Chandelier, Metastacia, White | Threads, interference and a hybrid blade rush. Use finite binds and damage windows for control. |
| Fishbone D, Hexapodus, Demi-Hollow, Bulbous G | Claw, pounce, chain and bulk are silhouette cues. Their complete player releases are original inventions. |
| Bawabawa, Runuganga, Hooleer | Burrowing pursuit, sand control and reinforcements. |
| Forest of Menos and other TV creatures | Teres Holcan, Aromazon, Becunes, Parateraul, Zonzain, Battikaroa and Michel supply animal or terrain motifs. The [Hollow roster](https://en.wikipedia.org/wiki/List_of_Hollows_in_Bleach#Known_Hollows) gives limited evidence of unique abilities for some of these. |

The [Arrancar overview](https://es.wikipedia.org/wiki/Arrancar) distinguishes an attack from movement, sensing and travel. Sonído and its decoy variant suggest a flank. Pesquisa locates pressure. Hierro resists hits. Garganta opens passage. Negación and its portable box suggest extraction or isolation. Bala is the fast shot. Cero is the committed beam. Gran Rey trades blood for force, Oscuras deepens the released beam, Doble returns one, Metralleta repeats it and Sincrético combines attacks. A shared damage shape does not implement these extra rules on its own.

| Release group | Distinctive source mechanic |
| --- | --- |
| Ira, Los Lobos, Arrogante, Tiburón | Anger and size, divided wolf volleys, accelerated decay and pressurized water. [VIZ's preview](https://www.viz.com/blog/posts/manga-bleach-vol-41-preview-723) pairs the last two against mobility and ice. |
| Murciélago, Santa Teresa, Pantera, Brujería | Aerial lances and a second release, dense armor and scythes, relentless claws and gaze marks. |
| Fornicarás, Glotonería, Gamuza, Trepadora | Replication, assimilation, a lance and beam counter, sweeping tentacles. |
| Giralda, Golondrina, Dragra | The former Espada contrast wind pressure, detached cutting edges and fighting gauntlets. |
| Tijereta, Volcánica, Del Toro, Reina de Rosas, Águila, Pinza Aguda | Pincers, explosive fists, horn charge, thorn enclosure, feather volleys and cutting water. |
| Calderón, Tigre Estoque, Mamut, Verruga | Enlarged impact, changing speed for strength, trunk reach and armored tusks. |
| Cierva, Leona, Anaconda, Ayon | Three animal releases and a combined creature. Ayon is a summoned threat. |
| Escolopendra, Árbol, Extinguir, Grillar Grillo | Corrosion, spawned fighters, a flame seal and a hybrid insect form. |
| TV-only Patros, Erizo, Jabalí and Dientes | Arm cannon, segmented tails, rolling armor and remote copies. |

See the [Espada, Fracción and other Arrancar inventory](https://en.wikipedia.org/wiki/List_of_Hollows_in_Bleach#Arrancar) and [Tōsen's hybrid form](https://en.wikipedia.org/wiki/List_of_Soul_Reapers_in_Bleach#Kaname_Tōsen). Ulquiorra demonstrates Segunda Etapa. Applying the progression to all three of the game's original aspects is a design choice. Source claims about an unrevealed second release are unnecessary.

## Fullbringer and TV-only human powers

[VIZ volume 51](https://www.viz.com/manga-books/manga/bleach-volume-51/product/2851) places Fullbring training in the Lost Agent story. The [Xcution inventory](https://en.wikipedia.org/wiki/List_of_Bleach_characters#Xcution) and [TV episode guide](https://en.wikipedia.org/wiki/Bleach_season_16) distinguish drawing on an object's soul, moving with Bringer Light and manifesting a personal attachment.

| Focus | Adaptation question |
| --- | --- |
| Cross of Scaffold and the substitute badge | Can a pendant or badge visibly progress from a projected attack to armor and a weapon? |
| Book of the End | Can a second contact exploit a prior mark without rewriting quests or save state? |
| Dollhouse, Love Gun, Addiction Shot and Invaders Must Die | Can confinement, a toy projectile and a game space each have a readable boundary? |
| Dirty Boots, Time Tells No Lies and Jackpot Knuckle | Can movement, a deadline and a single committed punch provide different reasons to delay a finisher? |
| [Right-arm shield and left-arm attack](https://en.wikipedia.org/wiki/Yasutora_Sado) | Can a player tell El Directo from La Muerte by which arm leads? |
| [Shun Shun Rikka](https://en.wikipedia.org/wiki/Orihime_Inoue) | Distinguish barrier, recovery, cutting and countering through three, two, one and four elements. Grouping this human power with keepsakes is a gameplay decision. |

The [Bount](https://en.wikipedia.org/wiki/List_of_Bleach_characters#Bounts) are a **TV-only lineage**. Doll analogues in the keepsake menu are a convenient home for animated objects. They do not make the two lineages synonymous or add a sixth character origin.

| Doll reference | Useful action cue |
| --- | --- |
| Messer, Goethe | Wind becoming lightning, regenerating fire. |
| Dalk, Waineton | Metallic spider changing into an axe, a dangerous mantis. |
| Guhl and Günther | Water controlled by a pair of vessels. |
| Fried, Nieder | Serpentine transformations, blade and folding fan with separate attack and defense uses. |
| Ritz, Baura, Gesell | Possession, swallowing into a pocket space, card-directed shadow weapons. Limit these to brief contact effects. |

The [TV arc's Bitto](https://en.wikipedia.org/wiki/Bleach_season_4) inspire **Blood Vial**. They gather spirit and are separate from the individual Dolls.

## Acceptance checks for adaptation

1. Compare the same 12-second release against a durable single foe and a pack. Count setup time, missed attacks, travel, spirit spent, damage, healing and ward uptime. Affordability alone says little about the burst a player can actually deliver.
2. Compare an unwarded assassin, an equally fast defender, and an assassin standing inside a temporary ward. Then repeat after permanent Hakuda mastery. Verify the same-foe bonus fails on a target switch and an expired mark.
3. Check a heavy foe, a protected raid target and the [guardian phase transition](../../game/scripts/adventure/SignatureProgress.cs). A substitute for an instant kill must still respect the 55% phase gate. A control effect must never delete a mandatory warning.
4. Check the same moves at low and high mastery with the player's color held constant. A line, a wave and a self effect should still be identifiable in monochrome. Keep a large finale's brightest burst behind the impact and clear of the next enemy warning.
5. Trace a passive from the actual story answer, delivered item, companion or mastery flag through save and reload. A practice target should never grant free health, spirit or story progress. LAN duels have separate standardized rules.

These are playtest criteria. The reference tables describe families and design interpretations. For implemented values, unlocks and conditions, inspect [discipline arts](../../game/scripts/adventure/DisciplineProgress.cs), [schools](../../game/scripts/adventure/SchoolCatalogProgress.cs), [passives](../../game/scripts/adventure/PassiveProgress.cs) and [base techniques](../../game/scripts/adventure/TechniqueProgress.cs). A frame-by-frame inventory of every variation, named attack and unnamed background power remains unverified.
