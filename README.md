# Bleach Action-RPG (Godot 4.8 C# Vertical Slice)

## Adventure mode on Windows

Run **Play Bleach RPG.cmd**. Pick a saved character and choose **Load character**, or choose **New character**. On an empty profile you go straight to [origin selection](docs/opening-origins.png). [Name your character and choose a body](docs/opening-body.png), then select **Begin journey**. The game assigns starting clothes and saves immediately.

| Origin | First objective |
| --- | --- |
| [Soul Reaper](docs/design/art-direction/live/start.png) | Walk over to Instructor Nao in the Shin’ō Academy practice yard and press **E**. Protect the class from an escaped Hollow. [Watch the Academy preview](docs/design/art-direction/live/academy.mp4). |
| [Quincy](docs/opening-emi.png) | Start as a human student at Karakura High. Speak to Iori and recover the silver cross to awaken your bow. |
| [Hollow](docs/opening-nox.png) | Wake up small in Hueco Mundo. Kill the Stray Hollow and investigate the split mask. |
| Fullbringer | Meet Aya outside school and recover your sister’s bracelet. |
| Arrancar | Speak with Vela in Hueco Mundo and hunt the mask poacher. |

Follow the diamond and distance in the upper right. Move with **WASD**, turn with the mouse, lock on with **Tab** and hold **left mouse** to chain attacks. Use **1** for your first art. Hold **right mouse** to guard or tap **Shift** to dodge. After the first kill, approach the glowing object and press **E**. Your answer determines the next enemy, equips your first passive and changes a later story objective.

During the [ambush](docs/path-drain.png), the Hollow tries to drain the relic. You have 4.5 seconds to interrupt with **2** against the hunter or **1** against the sentry. A combo finisher or counter works against either. Break the drain and win for 15 extra coins. If it finishes, the Hollow heals and the fight continues. Win and enter the crossing to start chapter two.

### Optional v125 adventure playtest

The previous v124 preview remains available. The new opt-in test track adds:

- **Combat:** Hollow Hymn raid counterplay; Tollkeeper Countercurrent; Twin Rivers release draw; coordinated Dune Pack pressure; and the mastery-gated Mirror Relay. The latter also needs `mastered-rivals`.
- **RPG:** earned oath roles, Karakura's Backward Arrow, Hueco's Aquifer, live art mastery and keybinding hints, and first-hunt guidance responding to actual out-of-reach and obstructed attacks.
- **Presentation:** Flood Shark release, travel look-ahead camera, road-pattern filtering and clearer defense readout.
- **Recovered after exact fixture repair:** protected aerial counters, the Seal Magistrate paid-origin route, cross-realm return itinerary and live hotbar pairing.

See [v125 component validation scope](tests/SchoolArena/v125-scope.md) for exact command-line arguments, fixture reconstruction, and known exclusions. The normal launch retains existing behavior. These are optional adventure features, not new humanoid models.

### Optional v124 playtest features

The original route remains available by launching normally. To try the new adventure features together, pass these user arguments to Godot or to the standalone Windows executable (after the `--` separator):

```text
-- --field-nameplate-clarity --warden-four-gates watch-lantern --karakura-broadcast-streetfront --karakura-world01-block
```

- **Clearer field labels:** smaller, HUD-aware enemy labels retain selected-target and danger information.
- **Warden Four Gates:** a new learnable four-beat pattern with punish windows using the existing accepted dodge, parry and interrupt rules.
- **Watch Lantern Charter:** an optional Seireitei story with two meaningful roles and two lantern destinations. Speak to Suzu, then Kinu, when eligible. Check the journal for the next objective.
- **Karakura streetfront:** original authored building fronts and a neighboring three-lot block, with distance-specific meshes, the old collision/routes and missing-asset fallback preserved. The visual previews remain optional.

See [v124 validation and asset provenance](tests/SchoolArena/v124-wave3.md).

### Choose a fighting style

**G** opens [My path](docs/path-overview.png) from the first mission. Check who needs you, the next action, your reward and the guardian ahead. Use **+** and **−** to spend or refund focus on the active build outside combat. Each point adds 6% damage to that discipline. Two points unlock its perk. The highlighted discipline powers your pinned goal or current release. **B** opens both builds after the crossing.

Open [Zanpakutō](docs/path-arsenal.png) or your origin’s school list. Search by name, advanced form, attack or element. Try `Hyorinmaru` to find Hyōrinmaru without typing accents. **Pin goal** remembers a school and shows when you can equip it. You can switch schools freely outside combat with release off. Story decisions stay with your character.

**Try at Mirror Lake** starts a [solo practice fight](docs/path-lake.png) with a level 6 copy and a full gauge. Try locked schools, too. Press **V**, use the indicated opener, then meet the condition and land the finale within five seconds. **F** toggles the rival’s attacks, **R** resets the fight and **Esc** returns to the school. Practice never changes your progress. The first boosted finale for each school against a live solo enemy earns 30 XP and 10 coins, subject to the level and wallet caps.

Soul Reapers can start with Zangetsu for linking arts, Senbonzakura for ranged finishes or Zabimaru for close combat. Graduation opens 24 choices. Defeat the Tollkeeper, Warden Shino and the Bone Choir to open the rest. **F1** edits hotkeys and passives. **M** develops your origin. **J** starts advanced form quests and lets you prioritize the main story. If a pin or optional form quest is taking you off course, use **G → Follow story**.

Open **J** during the opening for the current objective, directions and a checkpoint restart. After the opening, follow the gold marker to your next objective and use **J → Story** to review your choices. If a new chapter is ready, **E** opens it when you’re away from other interactions.

**Esc → Save character**, **Load or create character** and **Save and quit** manage your [local saves](docs/opening-characters.png). The game also saves at mission milestones. Loading resumes at the current mission step or the crossing in your saved realm. Active fights restart.

For solo testing, press **F10** during gameplay, including the opening mission. Press **F10** or **Esc** to close the panel without changing anything. **Start test session** saves your current checkpoint and marks the HUD **TEST · F10**. You can refill HP and spirit, reset skill cooldowns, charge an unlocked release, gain levels or coins, or skip the opening. Skipping takes the first story answer if you haven’t chosen yet. Saving and multiplayer stay off during testing. Use **F10 → Discard test and return to characters** to reload your regular save from the character list. Quitting also discards test progress.

After the opening, press **C** outside duels to open the full editor. Drag the preview to rotate, scroll to zoom and use **Motion test** to preview running, dodging and both ground and airborne combos. **Cinematic** orbits the character and slows down at contact, then shows a parry and counter. The camera and slow motion apply only in the creator. Under **Reiatsu**, select a skill to preview its animation without unlocking it.

Choose **Portrait** to inspect the face, hair and mask up close. Select an expression to hold it while changing a hairstyle or dye. **Auto** restores natural glances, blinking and idle gestures. Switching to **Full body** or a motion preview also clears the expression. The selection stays out of your save. [Watch all six forms in motion](docs/facial-acting.mp4).

Choose **Male** or **Female** and a **Lean**, **Athletic** or **Broad** build under **Character**. All models can wear every outfit and hairstyle. Each form remembers its own build, face, hair, attire, accessories and reiatsu. **Presets** offers two looks for the selected race, River and Ivory haori looks and three slots for your own combinations. **Copy model and face to every form** also copies your build. **Save all forms** updates the current character file. Older wardrobes use Athletic by default. Both duel partners need this version to see custom builds.

The launcher uses the private .NET 10 and Godot 4.8 Mono installations under `%LOCALAPPDATA%\BleachRPG`. On another computer with the same SDK and engine available, build `dotnet build game/BleachRpg.csproj` and run Godot Mono with `--path game`.

After the opening, finish your release trial and the objective tied to your chapter one choice. Investigate the clue west of town and hunt four enemies to draw out the northern guardian. The gate opens the next region after victory. Nao still offers optional sparring and the job board offers repeatable bounties.

In Seireitei and Hueco Mundo, investigate the western clue and choose how to summon the guardian on your first clear. Hunt four enemies, deliver the watch letter in Seireitei or play the rain song in Hueco Mundo. You can switch midway. **J → Local story** lets you pin the next landmark. Follow the trail to the end to uncover **The wrong seal** or **Shelter in the ribs**. These investigations remain available after victory. Rematches still require hunts.

After you clear the local guardian and finish the local story, check the realm gate for a **Free ride**. In solo play the ball club, the watch and the scouts open shortcuts to places you helped. Your decisions in the later realms determine which route opens. Use **E** at the far end for a ride back.

After the crossing, **G → Coach** recommends your next drill, story goal, ability upgrade and focus investment. **J → Story** shows the requirements for the next chapter and lets you replay dialogue. Each origin has five chapters. Choices in chapters one and three determine whether you help a courier, prove your mastery or repel an invasion. You can defer a decision and return later. Confirmed choices stay with the journey.

**L** opens the [art mastery guide](docs/art-mastery.png). Awakening replaces Palm Bolt with two race arts. Reach levels 4 and 6 for your defensive and ultimate arts. Each art earns a perk at five successful casts and a second at 15. An offensive cast counts once even when it hits several live enemies. Cast a defensive art while an enemy is engaged. Practice and duels give no art credit. See the [balance notes](docs/design/balance.md) for the initial combat tuning.

Use **WASD**, mouse look, **Space** to jump, **Shift** to dodge, left mouse to strike and right mouse to guard. Use **1–9 and 0** for skills, **J** for the journal and **Esc** for the menu. Hold **Q** in Adventure to sense enemies, guardians, clues, roosts, Nao and the realm gate. The top of the circle faces the camera's forward direction. Distant signals stay on the rim.

### Skills and hotbar

[Compare all 209 transformations](docs/release-gallery.html) or [watch Daiguren Hyōrinmaru](docs/hyorinmaru.mp4). Press **V** with a full gauge. The [release field guide](docs/design/releases.md) covers each origin.

**Soul Reaper graduation** requires Shikai. Land a ground strike, Wind Cut and a ground finisher or counter in that order. After the ambush, Bellflower’s shadow lets you finish any missing forms. Speak to Nao, guard three strikes with **Space** in the Inner World, then leave with **Esc**. Press **V** to show Nao your Shikai and open the crossing.

**Bankai** has a separate quest. In Karakura, open **J → Begin Bankai quest** and accept *The unstruck bell*. During Shikai, land Wind Cut, Bell Sweep and a melee finisher or counter on live enemies. You can spread the hits across releases. Reach bond 2 in **M**, defeat Warden Shino in Seireitei, then guard five strikes in one exchange with Bellflower in **M**. Once earned, press **V** again during Shikai to invoke Bankai. It starts a fresh 12-second window with 25% more strike damage and an 8 m finisher.

**Quincy** can accept Iori’s surveys in **J** after the opening and bow trial. In *The broken compass*, land Star Arrow from at least 10 m and hit with Arrow Rain during Reishi Storm. Learn one Schrift beyond Anchor and defeat the Tollkeeper. Return to **J** outside combat to chart three stars with **Space** or a click. Press **V** again during Reishi Storm for Final Form.

In *The missing star*, fight in Final Form. Land an airborne basic shot in Seireitei and hit with Star Arrow from at least 12 m in Hueco Mundo. Learn a second Schrift beyond Anchor, defeat Warden Shino and chart five stars. Press **V** during Final Form for Vollständig. A miss costs a sweep. Leaving a chart keeps the field work and restarts the stars.

**Hollows** follow Maw in **M** after the crossing. Hunts accumulate across forms. Do each challenge in the indicated body, then return to **M** outside combat with your release off.

| Evolution | Hunts | Challenge |
| --- | ---: | --- |
| Small → Medium | 1 | Make the first kill in Hueco Mundo and complete the opening. |
| Medium → Large | 2 | Land Fang Shot. |
| Large → Menos Grande | 3 | Land a finisher or counter. |
| Menos Grande → Adjuchas | 7 | Finish the release trial, defeat the Tollkeeper and land both Rend and airborne claws during Ravenous Instinct. |
| Adjuchas → Vasto Lorde | 12 | Defeat all three guardians. Land Fang Shot and make a kill during Ravenous Instinct as Adjuchas. |

**Arrancar** can accept *The carver’s price* in **J** after the opening and origin trial. Hit with Bala from at least 8 m, then land a ground finisher or counter. Claim Resurrección from Vela in **J**. Accept *Two names in bone* and switch aspects in **M** between releases. During Resurrección, land an airborne strike with Halcón, Bala with Escorpión and Crescent with Toro. Defeat all three guardians and claim Segunda Etapa in **J**. Press **V** during Resurrección to invoke it.

[View a loadout](docs/ability-loadout.png), [compare the 21 origin styles](docs/design/releases.md), or browse the [release schools](docs/design/schools.md) and [race techniques](docs/design/discipline-techniques.md).

Open **F1** outside combat. Select a learned move, then press **1–9 or 0** or click a slot. An equipped move swaps places with the one in your chosen slot. A move from the collection replaces the old move, which stays learned. **Delete** unequips the selected move. **Reset layout** restores the default order. Your journey remembers the layout, and cooldowns follow moves when you swap them. Duels keep a separate fixed four-move kit.

Each origin has 14 move slots in the collection and ten keys on the bar. Four core arts start on keys 1–4. Awakening adds a racial attack and opens the discipline slot. Completing the origin trial adds a move for use during **V**, marked with a gold V on the bar. Defeating the Tollkeeper unlocks Toll Reversal. Six more techniques come from exploring. New skills fill empty slots automatically. If the bar is full, choose what to replace in **F1**.

Open **F1 → Schools & perks** outside combat. Choose one [school](docs/ability-schools.png), one [race technique](docs/ability-disciplines.png) and one [passive](docs/ability-passives.png). A school changes your awakened attack, release attack, scaling stat and release perk. Select **Origin path** to go back to the style you developed through **M**. Your saved key bindings carry over. [See the unlock guide](docs/design/releases.md) or [look up an anime or manga reference](docs/design/ability-research.md).

Read the gold line on the school card for the opener’s movement and follow-up. When **Again** appears, press that same hotkey during cooldown to use an optional action. For example, Senbonzakura sweeps nearby foes and sidesteps. Recast to leap away, then fire from 8 m or farther. The [playtest results for all 209 schools](docs/design/playtests/README.md) use the original save keys.

For a precision Soul Reaper, try **Suzumebachi** with Hoho focus. Hit a live enemy within 4 m with Pinprick. Let the kickback create space, activate V and land Thunder Lance on that same target within five seconds of Pinprick. Wards or 30 armor suppress the bonus. You can also close in again and repeat Pinprick for a smaller bonus.

Follow the pink roost markers with **Q** and press **E** at the pedestal. The first roost in a realm also unlocks a cosmetic companion. Click the companion button in **F1** to cycle through your spirits or send them away.

| Realm | First road | Second road | Spirit |
| --- | --- | --- | --- |
| Karakura Town | North · Skip Step | East · Raincoat | Paper Swallow |
| Seireitei | East · Ink Needle | North · Temple Drum | Gilded Butterfly |
| Hueco Mundo | West · Blood Price | South · Dune Maw | Moon Manta |

### Explore Karakura Town

At [Nao’s crossing](docs/karakura-field.png), press **Z** to open the [central district map](docs/karakura-main-map.png). Click a number or a destination, then hold **Q** to follow the green ring. Press **E** to interact. The map covers the central landmarks. You can keep exploring beyond its edges.

- **The last bus** starts at the timetable east of Nao. Hold **Q** and press **E** when you find a spirit at a stop. Restoring service unlocks free solo travel between the crossing, school and clinic outside combat and timed activities.
- **A breeze from home** starts at the [shop counter](docs/karakura-counter.png). Walk west from Nao, turn south beneath the green curtains and ring the bell. The west stairs of Karakura High lead to the roof. Follow the east road under the railway to the [red bridge](docs/karakura-river.png).
- Both stories save separately for each origin. Open **Z** and select **The last bus** or **Wind chime** to find your next stop.
- Listen for the train chime near the viaduct. With aerial movement you can land on a [moving carriage](docs/karakura-ride.png). Travel on the train does not count toward movement mastery.
- **Stamp rally** lets you visit three sites in any order. Climb the [west shrine](docs/karakura-shrine.png) stairs to make a wish, answer the taiko at the [lantern market](docs/karakura-lanterns.png) and throw the first pitch at the [riverside ballpark](docs/karakura-ballpark.png). The first full set earns 25 XP and 10 coins per origin.
- **One more pitch** continues the stamp rally at the left field bench. Inspect the glove, check the stands and listen for a familiar rhythm. Hold **Q** for a visual clue. Returning characters with three stamps can go straight to the bench.
- Open **J** for your origin’s story in Karakura. Look for wet shoes at the school, a broken pattern on the roof, a trail of crumbs in the market or a brass plate at the river. As a Fullbringer, inspect the blue service panel just before the railway. You can leave and decide how to answer later.
- An in-game day takes 24 minutes of active play. **Z → Pass the time** in solo play lets you pick a commute, afternoon, shower, sunset or evening. Light, weather and pedestrian schedules change while combat timers keep running on their usual clock. Street traffic yields to you and has no collision damage.
- At the market, look for the ramen and melon sellers from noon to 23:00. Two commuters come here after work at 19:00. Stall food and vending machine drinks share a 45-second cooldown.

The Senkaimon stands on the northwest corner of the crossing. The job board is on the northeast corner. Defeat the Tollkeeper to unlock the next realm.

### Explore Soul Society and Hueco Mundo

Each realm spans 2,048 metres per side. **Z** shows the central district with a north-up map. Select the story button to mark the next stop, then hold **Q** in the field. Each three-stop story saves separately per origin and awards 35 XP and 15 coins once.

- In [Seireitei](docs/soul-society.png), follow **The unwritten return** from the division courtyard to the foot of Sōkyoku Hill and then the north gate. Look for a butterfly over the dispatch box. The west staircase climbs to the summit. Continue beyond the city walls to [Rukongai](docs/rukongai.png).
- Defeat Warden Shino to enter [Hueco Mundo](docs/hueco-mundo.png). Start **Rain under bone** in Quartz Hollow, pass through the Leviathan Ribs and enter [the Pale Court](docs/las-noches.png) through the central arch. Hold **Q** beside the crystals and watch which ones light up. Press **E** to play the sequence. A missed note restarts that phrase.
- At either crossing, **Z → Mark realm gate** leads back to the Senkaimon or Garganta. Press **E** to travel between unlocked realms.

### Field sites and patrols

Open **Z → Field sites → Mark next stop**, hold **Q** to follow the signal and use **E** to talk. Turquoise circles restore 8 HP per second and double SP regeneration. Help the local worker to permanently halve that realm’s penalty for your current origin.

| Story | Refuge and contact | Worker | Red zone and starting penalty |
| --- | --- | --- | --- |
| The last transmission | Mio at the [Iris tea garden](docs/iris-tea-garden.png) | Daichi at [Hilltop radio station](docs/hilltop-radio.png) | [East freight yard](docs/east-freight-yard.png) slows SP regeneration by 60% |
| A sleeve of indigo | Suzu at [Fourth Division Spring](docs/fourth-division-spring.png) | Kinu at [Rukongai Dye Wharf](docs/rukongai-dye-wharf.png) | [Iron Bell Dojo](docs/iron-bell-dojo.png) increases incoming damage by 30% |
| The missing moon | Nima at the [Moonwell](docs/moonwell.png) | Vela at the [Broken Orrery](docs/broken-orrery.png) | [Maw Basin](docs/maw-basin.png) drains 4 HP per second down to 25% health |

Red-zone guards attack every race and see through suppression. Fight inside the circle. Defeat both guards before the first returns to turn the circle turquoise for 75 seconds. Press **E** in the center to complete the rescue. After helping the worker and completing the rescue in either order, return to the refuge for 60 XP and 25 coins once per origin and realm. In co-op the party shares the fight and timer. Each player completes their own interactions. Use the same game build on all clients.

**T** shows your faction rank and rival detection distance. Ordinary patrols spot unaffiliated travelers at 9 m. **Rival** patrols gain a metre per promotion, from 10 to 13 m. Suppression still works on ordinary patrols. Red-zone guards favor higher ranks when distances are similar.

**Allied patrols** ignore proximity, pressure bursts and accidental splash damage. Use **Ctrl+Tab** to deliberately select an ally, then land a direct hit to provoke them. **Tab** cancels the selection. The patrol holds only the attacker responsible and stands down 25 seconds after the last hit.

When you take a hit, a nearby ally with a clear path can run to your side. Within 4 m they block 30% of incoming damage and can stagger a nearby attacking patrol. They stay for nine seconds after the last attack. Outranking the responder increases their call range from 24 to 36 m, speeds their approach and raises protection to 50%. Hunters are Recruits, flankers are Scouts and sentries are Sentinels. Wardens outrank all three. If two players need the same patrol, higher rank gets priority. Patrols stay out of raids and red zones.

### Reading a fight

Hunters close quickly, flankers circle and disengage, and sentries have a slower, wider swing. Nearby enemies give each other space when their attacks overlap. At 55% health each guardian shields itself. Survive the pattern, then strike during the 2.2-second stagger for 25% extra damage. Each nearby awakened ally adds 45% effective guardian health, up to four players. All three counters work alone.

| Guardian | How to respond |
| --- | --- |
| [The Tollkeeper · Three tolls](docs/tollkeeper-party.png) | Step out, then in. Solo players step back out between the rings on the third toll. Taking that hit without defending shortens the opening to 0.8 seconds and invites a volley. Online players stay inside for the third toll. Review the diagram with Nao. |
| Warden Shino · Prison lattice | Move diagonally out of the cross, then sidestep the X. |
| [The Bone Choir · Silent chorus](docs/bone-choir.png) | Reach a mint circle, then move to the next safe circle when the pattern turns. |

### Five origins

You can make several characters of the same origin. Each character keeps a separate name, appearance, level, builds, quests and mastery. Camera and sword handling preferences are shared.

After awakening, open **J** and select your path. Land the three listed actions in order against live enemies. The steps can span fights and save between sessions. Finish the trial to earn 35 XP and 15 coins. Soul Reapers also need Bellflower’s lesson and Arrancar need Vela’s first commission to release. Press **V** to restore spirit and release for 12 seconds. Each earned upgrade takes another press and starts a fresh window. Earned forms persist. Refill the gauge by landing hits, especially counters and finishers. Release charge resets on defeat, travel or loading a journey. Releases and sensing are exclusive to Adventure.

**J → Combat style** explains the racial combination that works throughout a fight. **M** shows which release variant your mastery grants. During **V**, your release's discipline sets the damage bonus for strikes, arts and clashes. Inspect that discipline in **B** and train it with focus and live combat. Your release skill changes in place when your style changes.

For example, an Arrancar using Halcón trains Hoho, recovers spirit with aerial sword hits and uses Sky Hook to ready a step. Switching to Escorpión makes Arts the damage stat. Hit with Bala from at least 6 m to shorten Crescent's cooldown, then fire Venom Lance to recover spirit. Both moves use the same hotkey you chose in **F1**.

| Path | Trial sequence | Release effect |
| --- | --- | --- |
| Soul Reaper | Ground strike → Wind Cut → ground finisher or counter → Bellflower’s first lesson | Shikai gives melee finishers a 5 m radius. Earn Bankai in *The unstruck bell*. |
| Quincy | Star Arrow from 10 m or more → air strike → Arrow Rain | Reishi Storm makes arrows pierce and halves Star Arrow's cooldown. |
| Hollow | Air strike → ground strike → Rend | Ravenous Instinct steals life on contact. Kills refresh Rend and Sonído. |
| Fullbringer | Chain Snare → punch → Pulse Reel | Last Link spreads punches to enemies within 7 m of the target. Finishers refresh Chain Snare. |
| Arrancar | Bala within 5 m → Crescent → air strike or counter | Halcón turns Bala into a piercing beam and reduces incoming damage by a third. |

Fullbringers can pull ordinary foes with Chain Snare and Pulse Reel. Arrancar gain an eight-second Hierro ward at level 4 and a 30 m piercing Cero at level 6. Choose a bracelet charm or mask fragment under **C → Attire**. LAN duels use their own standard skill ranges, effects and cooldowns. Both players should use this version.

Each character has one JSON file in `user://characters/`, located on this Windows installation under `%APPDATA%\Godot\app_userdata\Bleach Action-RPG (Gate 0 PoC)\characters`. Back up the folder to keep your saves. The first time you load an older journey the game copies its progress and shared wardrobe into a character file. The original files stay intact. Older characters in training can still finish Nao’s drills and their three hunts. Choose **New character** to play the new opening.

In PvE, **Tab** or the middle mouse button toggles target lock. Hold left mouse for a three-hit chain. Shift cancels a swing. Dodge during the last 190 ms of an incoming hit or raise guard within the parry window (normally 160 ms) of impact, then strike within 1.15 seconds for a counter. In co-op, realm bosses alternate a circular blast with an outer ring that leaves the center safe. Each art has its own cooldown.

The Tollkeeper echoes your attack where you stood. A finisher or fourth art makes a larger blast. Warden Shino can seal the art that hits him for seven seconds. Land a basic finisher or counter to free it early and clear its cooldown. The Bone Choir marks three successive positions, so keep moving until the third note lands. Purple circles show the echo and choir blasts.

### Mastery and faction patrols

After awakening in Adventure, press **M** to open your path's mastery screen. Your choices and progress stay with that journey. LAN duels keep their own combat rules.

| Path | What to try |
| --- | --- |
| Soul Reaper | Enter the [Inner World](docs/inner-world.png) and press **Space** in the gold band to guard against Bellflower. Three lessons improve finishers and counters. |
| Quincy | Start with Anchor. Land three long-range Star Arrows, three Arrow Rain hits or three airborne basics to unlock Horizon, Tithe or Echo respectively. Equip one Schrift outside combat. |
| Hollow | Follow Maw’s five challenges in **M**. Choose a mutation when you evolve into Menos Grande, Adjuchas and Vasto Lorde. |
| Fullbringer | Carry the bracelet for binding and wards, the watch for shorter cooldowns or the shoelaces for aerial mobility. Activate each keepsake five times against live foes to master it. |
| Arrancar | Claim Resurrección from Vela. Use **M** to switch between Halcón, Escorpión and Toro for the three signatures in *Two names in bone*. |

**R** spends 10 SP to suppress your presence for eight seconds. Strike an unaware, full-health foe for 35% extra damage or press **R** again for a 15 SP burst. The burst staggers nearby enemies and draws others from up to 16 m away. Guardians and the rival resist these effects.

**X** contests a strike while grounded inside a direct warning. To challenge a beam, face a locked target 4–18 m away with your first core art ready and 15 SP. When a locked foe charges a ranged attack, intercept with your first core art or an Arrancar’s Cero. You can also dodge. For Arrancars, landing Bala, Crescent and an air strike during releases records three memories. With all three, Cero becomes Gran Rey Cero during **V** at level 6.

An attack needs at least 80% of the opposing impact to force a [timing contest](docs/lan-clash.png). Tap **X** in the gold bands. In Adventure, use **Shift** with a tap to boost a weapon clash or hold it to feed spirit into a beam. **Esc** concedes. If the weaker attack falls below 80%, it automatically absorbs its share of the stronger attack. A Bala worth 200 impact against a Gran Rey Cero worth 400 absorbs half its damage. At equal fighter strength Gran Rey Cero has four times Bala’s impact.

**T** opens factions. Join your home faction to strengthen basic attacks or the Lantern Pact to strengthen arts. Three patrol kills open a rift on the east road. Defeat the Herald and Ena Vale within 90 seconds to earn renown, XP and 30 coins. Ena resists the move that finished the previous fight, so plan a different attack for the rematch.

### Training and builds

Try **LMB** for a grounded hit, **1** to land Palm Bolt, then **Space** followed by **LMB** for an air hit. You can substitute a block by pressing **F** near the practice Hollow and holding **RMB** until the ring closes. Drills also count in the field. **E** near Nao ends practice early or lets you resume later.

Press **B** to edit two builds. Choose a path for your first focus point, then earn one per level through level 6. Each build gets that full budget, with a maximum of three points per discipline. **Tab** switches drafts, **Enter** saves both and equips the selected one outside combat, and **Esc** discards edits. Refunds are free. Existing saves retain their quest credit and receive their level’s budget. Duels ignore these bonuses.

| Discipline | How to train | Technique at two focus |
| --- | --- | --- |
| Zanjutsu | Land grounded basic attacks | The third grounded hit refreshes your first core art. |
| Hoho | Land air attacks or perfect dodges | A perfect dodge lets you dash again immediately after the step. |
| Hakuda | Block, parry or land counters | Counters against live enemies heal 3% of base HP, with a minimum of 12 HP. |
| Arts | Hit with offensive skills | Link a basic hit into an offensive skill to halve its cooldown on hit. |

Mastery ranks unlock at 1, 5, 12, 25 and 50 successful uses. Nao can teach the first rank in each discipline. Further ranks require live opponents. Each rank adds 2% to that attack type and each focus adds 6%. Hoho also makes dodges cheaper. Hakuda adds max HP.

Try **Zanjutsu 2 + Arts 2** at level 4. Fire your first core art, land a full chain to refresh it, then press its assigned key just after the finisher lands. For a defensive alternative, equip **Hoho 2 + Hakuda 2** and dodge into counters. See the [design notes and research](docs/design/training.md).

### Training after level 6

Open **B** to spend a training point at every even level from 8 through 100. Each build has its own allocation of up to 47 points. Points 1–10 in a discipline give 2% damage each, then 1% through 20. Hakuda also grants half its training percentage as base HP. The preview estimates ground hits against the final enemy of the current contract and shows how many Zanjutsu points you can refund without needing another hit.

Invest eight points in a discipline to select a signature. One can be active per build. Starting at level 60, land five ground finishers, air finishers, counters or linked attack arts with eight points in the corresponding discipline to unlock its alternate. Click the signature button to cycle through your choices. The [progression guide](docs/design/progression.md) and [offline planner](docs/design/progression/index.html) cover build examples and enemy stats.

### Hunt contracts

Defeat all three story guardians, then press **F2** or visit the job board. **Deploy** takes you to the first pack. Follow the distance arrow to each new wave. The board shows enemy stats and counters. Clearing a wave banks its XP and checkpoint. **F2 → Leave hunt** lets you resume later. A solo defeat resets the current pack. The first level 8 contract pays 84, 84 and 252 XP. Rematches pay 40% until the cap.

Each of the 47 contracts earns a regional token. The first clear unlocks a shoulder bell. Spend three tokens on a color in **Hunt rewards**. Finish a guardian finale unharmed to earn *Untouched*. From level 40, preview a detour before deploying. From 60–98 its optional champion pays an extra token once per tier. Start the level 100 challenge solo at wave one to record your best time.

In co-op, everyone needs the three story victories and the same game version. Ready up in **O** before the leader deploys. Stay within 32 m of the final defeat in each wave and match the leader’s checkpoint to earn credit. Select **Level sync** before deployment to temporarily reduce your own level and proportionally scale your training. Your saved builds and actual XP stay intact. Join parties between contracts.

### Speed techniques

Press **N** in Adventure to plan a movement build. Hold **Shift** while moving to sprint. After awakening, keep holding it to accelerate into high-speed travel. Release to brake. Tap **Shift** outside combat for a long step. Travel uses exertion, shown above the other controls. If you exhaust it, keep running at sprint speed until it recovers to 35.

After awakening, press **F** to [take off and hover](docs/flight-hover.png). Use **WASD** to cruise at a steady height, **Space** to rise and **Ctrl** to descend or land. Hold **Shift + W** to [boost where you look](docs/flight-boost.png). Release movement to brake into a hover. Tap **Shift** to step along your sightline, or hold Space or Ctrl as you tap to step up or down. **F** again drops you into free fall. During Nao’s practice, F still cues an incoming strike.

Takeoff costs 10 exertion outside combat. Hovering and cruising are free. Running out of boost leaves you flying at cruise speed. In combat, takeoff costs 10 SP and staying up costs 4–10 SP per second. Lock on and hold **W** to approach at the target’s height. An unguarded hit, an aerial finisher or empty SP ends flight. Land before taking off again in combat.

Awakening grants the first movement point. Train by covering distance at speed, chaining steps, wall running, pursuing foes, or completing the solo circuit under **N**. Each Hohō mastery rank adds 10 movement XP. Refunds are free outside battle. Both combat builds share the same movement choices within a journey.

| Branch | What to try |
| --- | --- |
| Velocity | Invest for faster acceleration, higher speed and less exertion per meter. Grandmasters with three points reach 100 m/s on a straight road. |
| Control | Each point reduces boost exertion and combat flight SP use. At one point, sprint into a wall and jump to run up or along it. Press Space to rebound. Two points improve braking and ascent. Three sustain air walking outside combat. |
| Footwork | At one point, press **W + Shift** after launching or knocking away a surviving regular foe to pursue. Further points reduce chain costs and shorten recovery between steps. |

In combat, **Shift** dodges immediately. Lock on with **Tab** and press **W + Shift** to close in across elevations, **A / D + Shift** to circle, or **S + Shift** to retreat. A neutral step circles right. Hold Space or airborne Ctrl before pressing Shift for a vertical step. The line under Shift shows recharge. Walls still stop you.

| Form | Technique | Try this |
| --- | --- | --- |
| Soul Reaper | Shunpo | Use **W + Shift** while locked on to cross up to 8 m, then strike. At close range you flank right. |
| Quincy | Hirenkyaku | Release target lock and change direction with **WASD** during the glide. |
| Hollow | Sonído | Leave an afterimage that draws regular enemies toward your starting position for 0.32 seconds. Bosses keep tracking you. |
| Fullbringer | Bringer Light | Chain two steps from awakening. Run up walls without Control and rebound farther. |
| Arrancar | Sonído | Use a lateral step at close range to sweep up to 135° around a locked foe. |

After awakening, jump and **press Space again** to stand on air. Hold Space to rise, release to hover, and hold **Ctrl** to descend. Attacking ends support. Outside combat the foothold costs 10 exertion plus upkeep. In combat it costs 10 spirit and lasts 0.65–1.1 seconds depending on Control. Land to renew the foothold. Humans and duelists keep the original 4.37 m dodge. See the [movement design and playtest notes](docs/design/movement.md).

### Aerial combat and cancels

[Watch a dodge, aerial counter and Skyfall in Karakura Town](docs/guardian-flight.mp4)

[Watch a boss launch and slam the player, then take the same combo after a parry](docs/launch-combo.mp4)

**Turn a launcher against a boss.** Tap **RMB** as a solo guardian's launcher connects to stagger it. While the launch prompt is visible, attack with **LMB** and tap **Space** during the swing or just as it hits. On contact, you automatically flash step up, strike twice and smash the boss down. You can also use this during a guardian's shield-break stagger or a contract or raid boss's exposed phase.

**Escape a launch.** Guard or dodge the opening hit to stay grounded. If you're caught, tap **Shift** with enough energy for a step, or guard a follow-up with **RMB** before the final strike. In co-op, use matching builds. One player at a time can trade a launch combo with the boss.

Only bosses can fly under their own power. Take off with **F** during a guardian fight and lock on with **Tab**. Watch for [the attack warning at your altitude](docs/guardian-flight.png). Once the boss commits, rise with **Space**, drop with **Ctrl** or step sideways. Solo realm guardians can also use **Skyfall**. Leave the marked circle before they dive, then close in during the opening.

With **Footwork 1** or higher, a perfect dodge or parry against a flying boss opens a chase. Press **W + Shift** within reach and strike with **LMB** before the counter expires. The Bell Eater follows your altitude during its vulnerable phase. The seals remain on the ground.

Press **Space** and hold **LMB** for a three-hit air combo. In PvE you can also tap **Space** during a grounded basic attack and keep holding **LMB**. The game waits for contact, launches a surviving regular enemy and takes you up after it. Aerial finishers drive the target down. Land before starting another full air chain.

- **Shift** dodges out of a swing. In PvE, **RMB** also cancels a basic into guard. Cancel before impact to give up the hit.
- In PvE, press a core art's assigned key just before or after impact to skip recovery into that art. A miss gives no early skill cancel. Spirit and cooldowns still apply.
- Light hits stagger ordinary enemies. Heavy blows interrupt their windups. Bosses recoil and resist launches while keeping their attack timers.
- Speak to Nao with **E** and choose **Practice combos** for a training Hollow that takes repeat hits without giving XP. Speak to Nao again or leave the crossing to finish practice.
- Duels support aerial attacks and dodges. Players retain control when struck. Launches, guard cancels and early skill links are PvE features.

Once awakened, your basic attacks change with your form. Use **C** and **Motion test** to compare the five chains.

| Form | Ground combo | Air combo | Footwork |
| --- | --- | --- | --- |
| Soul Reaper | Selected with **K** | Cloud split → Half moon → Falling star | Each kendo style changes your grounded chain. |
| Quincy | Quickshot → Slip shot → Star piercer | Updraft → Crosswind → Comet shot | Aim at a target within 18 m. The second shot creates space and the third fires from a braced stance. |
| Hollow | Hook → Back rake → Fang dive | Snatch → Tear → Crater | Alternate claws from a low stance and leap in with both hands. |
| Fullbringer | Snap jab → Body hook → Chain driver | Sky hook → Backfist → Drop hammer | Reel an enemy in before committing to a fast, close-range combo. |
| Arrancar | Scythe cut → White fang → Sever | Wing cut → Talon → Execution | Flank with Sonído and cut from 3.9 m. |

### Kendo and defensive combat

Press **K** in adventure mode. Select **1–5** or click a style, rotate the model, and use **Space** to pause or the half-speed button to study the timing. **Enter** equips the selection. **Esc** keeps your previous choice. Your style and camera preference are stored separately from quest progress in `user://combat-v1.cfg`.

| Soul Reaper style | Ground damage | Time per chain relative to base | Reach | Parry |
| --- | ---: | ---: | ---: | ---: |
| Two-handed (default) | 125% | 120% | 3.5 m | 160 ms |
| One-handed | 85% | 83% | 3.25 m | 160 ms |
| Thrust | 100% | 108% | 4.4 m | 120 ms |
| High guard | 140% | 135% | 3.3 m | 100 ms |
| Low guard | 89% | 100% | 3.5 m | 230 ms |

Ground contacts and recoveries round to the nearest 60 Hz tick. Air attacks, counters and skills keep their own damage and timing. Other forms can preview a sword style for later. Each form has its own dodge, deflection and counter. With target lock on, tapping **Shift** without movement input sidesteps. Hold a direction to steer.

At Nao's practice Hollow, press **F** for a harmless incoming strike. Stay in the ring, guard with **RMB** as it closes, then press **LMB** within 1.15 seconds to counter. A perfectly timed PvE dodge also earns the counter. The **Esc** menu offers reduced camera motion.

### District activities

Press **I** after awakening or open [**J → District**](docs/district.png). You can play each activity solo or bring up to three friends. The main story and realm gates remain available without completing these activities. Each origin saves its own repairs, banners and raid victories.

[**Settlements**](docs/silver-loom.png) — Track a local outpost in **I → Settlements**, then press **E** beside the keeper. Solve a short puzzle to relight the post. You can retry freely. All five origins can help every settlement and refill one emergency supply at any restored post. It activates at half health during combat. Your origin determines the effect.

| Origin | Settlement | Location | Supply |
|---|---|---|---|
| Soul Reaper | Reed Court | Seireitei, west | 25 HP and a four-second ward |
| Quincy | Silver Loom | Karakura Town, east | 25 HP and 45 spirit |
| Hollow | Bone Hollow | Hueco Mundo, north | 45 HP |
| Fullbringer | Sidecar Market | Karakura Town, west | 25 HP and refresh the first two arts |
| Arrancar | Pale Cistern | Hueco Mundo, east | 25 HP, refresh Sonído and gain a two-second ward |

**West watch** — Pledge in **T** before the fight. Start a capture from **I → West watch**. Defeat or push the patrol away and hold each circle for three seconds. Capture them in sequence or split up. Progress stays when you step away. The first claim per realm awards 30 XP, 20 coins and one renown up to the cap. In a mixed party, each pledged player who enters a circle claims the post for their own faction. Reclaim it under a new pledge to change the banner. Once the road is safe, the post restores 40 HP for a home faction or 25 HP and 30 spirit for the Lantern Pact every 30 seconds.

[**The Bell Eater**](docs/bell-eater-raid.png) — Defeat the local guardian, then choose **I → South raid** and enter the gold arena. In co-op, ready up in **O** before the leader starts. Touch both gold seals in succession when alone. With allies, hold both at once. A missed attempt sends out a pulse and lets one player link the seals on the retry. Follow the warning to move out or gather, then attack during the 4.5-second opening. At half health, the seals rotate north and south.

Stay inside the circle at victory with an awakened character. The first clear per realm grants 65 XP and 30 coins, changes what locals say and restores the crossing bell. Use **I → Ring the bell** outside combat to return to Nao in that realm. Encores grant 12 XP and 8 coins. The leader can end either battle from its activity page.

### Dread raids and boss trophies

After defeating all three guardians and the local Bell Eater, choose **I → South raid → Dread raid**. Bring two or three high-level fighters, or try a specialized level 100 build. Each ally in the circle adds 15% effective boss health. Use the same game version in co-op.

| Realm | Dread boss | Base HP | Damage per wave | Trophy at rank 5 |
| --- | --- | ---: | ---: | --- |
| Karakura Town | The Last Toll | 52,000 | 450 | Cracked Clapper grants +30% finisher damage |
| Seireitei | The Iron Cantor | 58,000 | 495 | Warden’s Knot grants +50% counter damage |
| Hueco Mundo | The Hollow Hymn | 64,000 | 540 | Singing Fang grants +15% art damage |

After each wave, dodge the local guardian’s pattern. Watch for two consecutive attacks below half health. Red zones hit at every height. You have **four 4.5-second openings per half** to reach the next seal or finish the fight. An empty arena ends the attempt after three seconds. Each awakened fighter who dealt damage and finishes inside earns 100 coins, plus 250 XP below the level cap.

Equip one trophy in **I → Boss trophies** outside combat. The local guardian grants rank 1 and the Bell Eater grants rank 2. Existing saves count both clears. Each Dread victory in that realm adds one rank up to 5. Bonuses apply against guardians, raid bosses and contract elites. Counters count separately from finishers.

### Online co-op

Choose a journey and meet in the same realm on the same game version. Up to four friends can play together across all five origins.

1. Press **O → Host party**. Open **Invite a friend** and share the six-digit code and a reachable IPv4 address or DNS name with your group.
2. Friends press **O**, enter the address and code, then select **Join party**. The default is UDP 7788. Add the port after the address if the host chose a different one.
3. Open **O → Shared story** to compare objectives. Once everyone has unlocked the destination, ready up in **O** and have the leader use the realm gate.

Sessions connect directly to the host. Internet play requires the host's UDP port to be reachable. There is no matchmaking service or relay. Use trusted groups because gameplay traffic is unencrypted and some combat calculations run on guests. The world keeps moving in menus. Leaving or losing the host returns you to solo play with your own save. Leave co-op before starting a duel. Slow-motion attack clashes are disabled in co-op.

**Party play** — Press **U** to mark a regroup point for 30 seconds. **Y** restores up to 35 HP to the most wounded ally within 12 m, with a 20-second cooldown. A knockout sends that player back to Nao.

Stay within 32 m of a hunt, clue or relic to share credit. Accept your own bounty or courier request first and collect the reward yourself. Complete your own clue and hunt before the guardian falls. Check the [shared story screen](docs/shared-story.png) for guardian range. Three shared hunts earn a memory for your origin in that realm. Dialogue choices, progression and mastery stay on your device.

**Street stories** — Open **J → Street stories** for directions. Press **E** near a resident and listen. Hear all three stories in a realm to earn 15 XP and 8 coins.

**Waylights** — After awakening, press **H** to track the four roadside lanterns and **E** to light one. You have 110 seconds per 150-second cycle. Split up or complete the circuit solo. Karakura Town accepts any order. Start north and south in Seireitei, east and west in Hueco Mundo. Light at least one lantern to earn the group reward. Each clear restores 30 HP and fills spirit. The first clear in each realm also grants 35 XP and 15 coins.

### LAN duels

Press **P** in the same realm on two PCs running the same build. Host on one PC, enter its LAN IPv4 address on the other and join over UDP 7777. Both players ready up before each round. The first to two wins takes the match. Each round lasts 75 seconds or until a knockout. Higher HP wins on timeout and tied rounds replay. Review your results, choose a rematch or return to Adventure.

Both fighters start with 150 HP, 100 SP and four duel arts. The host checks for two attacks of the same type launched within 140 ms and in range. Basic and art strength use your level and discipline bonuses, capped at twice the starting value for collisions. Unopposed attacks use standard duel damage. Both sides see the strength comparison. Quest progress stays on each PC.

## Original combat sandbox

The following architecture and controls describe the earlier sandbox. Open `game/scenes/main/gate0_main.tscn` directly to run that scene.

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
