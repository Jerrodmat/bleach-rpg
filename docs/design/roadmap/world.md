# World design plan • One more pitch

**Goal** — Give players a reason to turn away from the objective marker, a way to solve a mystery by reading the scenery, and a reason to come back after the reward. Start with one corner of Karakura. Expand only when players can describe what changed there.

## What the build already gives us

The stamp rally lets players make a wish at the West shrine, answer the taiko at Lantern market and throw the first pitch at Riverside ballpark in any order. The three actions pay 25 XP and 10 coins once per character. The shrine tablet mentions a little brother. The market has an unexplained rhythm. The ball club talks about a signed ball that returned months after it vanished. These moments currently stand alone.

Route 7 already demonstrates the payoff we want. Helping a spirit changes commuter conversations and restores a useful service. The following proposal applies that principle to an optional family story, separate from Neri, open to every origin after the opening. Keep the main campaign, existing stamp rewards and travel options intact.

## First playable proof • One location

At Riverside ballpark, let the player throw the existing pitch. The signed ball stops in midair above the mound. Two quick claps and one long clap come from an empty bench. Three widening chalk rings show the rhythm even with sound off. A loose thread trails from the ball toward the bench.

Walking to the bench reveals a glove pressed into the wood. Holding Q shows the outline of a hand. Pressing E lets the player set the ball down. It rolls back toward the mound, leaving two sets of chalk prints, one much smaller. The ball club now asks who caught the pitch. A player who misses the cue can repeat the pitch at any time.

Reuse the existing ball animation, pulse effect, bench and two conversational NPCs. Stage this first in a disposable test scene with one session flag. No new rig, inventory item, tutorial window or save change. Test with five players who know only the movement and interaction controls. Advance when four follow the thread unaided and three can explain why they went to the bench. If they miss it, adjust the ball's pause, the camera sightline and the chalk trail before adding a marker.

## Karakura pilot • One mystery across three landmarks

Seed curiosity near the crossing. While the player is out of combat, a scuffed ball rolls uphill along the east sidewalk, bumps the curb three times and fades. The café pair offers a rumor about a pitcher who still saves a seat for his late sister. Either cue can be missed. The three sites work independently and in any order.

| Place | What the player can discover | Lead to another site |
|---|---|---|
| West shrine | Turn the tablet over. A stitched number seven matches the jersey wrapped around a glove at the park. | Petals drift east. The player can pin the field. |
| Lantern market | Answer the taiko. One lantern flashes in time with a family cheer. Its paper carries a sketch of the shrine stairs. | The vendor recognizes the cheer from a riverside game. |
| Riverside ballpark | Throw the pitch and inspect the bench. The younger brother has kept the scorecard from the last game his sister attended. | A festival ticket under the seat bears the same three marks as the cheer. |

Use the existing stamp actions as evidence. Each menu can replay its discovery and offer a pin for an unvisited place. After all three stamps, the bench offers **Call her from the stands**. If the field came first, the final stamp offers a direct pin back. Players who already own all stamps can go straight to the bench, review all three memories there and finish without repeating the rally.

For the finale, let players choose which of three bench positions faces the number seven on the scoreboard. Q draws a sightline from the mound to the empty seat. A wrong position gives a directional hint and a free retry. From the right seat the player starts the cheer. The brother looks up just long enough to catch his sister waving. The scoreboard keeps her number lit. Later, the ball club says, “He still saves that seat. Now he waves first.”

## Everyday life and repeat visits

Tie short scenes to the existing town clock. In the afternoon the team practices the cheer. At dusk a petal lands on the glove. In rain a dry patch the size of a seated person appears on the wet bench. All clues and the finale remain available at every hour. Time changes the presentation only.

After the finale, each visit can offer **Play catch**. A chalk arc predicts which base a spectral ball will reach. Move into its landing circle to send it back. Alternate a ground roll with a high lob that rewards aerial interception and still lands within walking reach. Misses reset the throw. The club responds to a three-catch streak. Keep scores local to the visit, with no repeat currency or daily obligation. Cut this activity first if the story needs more iteration.

## Give the next two realms different rules

| Realm | Proposed authored encounter | Repeatable local use |
|---|---|---|
| Soul Society | **The wrong seal**. After the existing watch letter, compare dispatch marks at the Division courtyard with dye patterns from Rukongai Dye Wharf. Expose a forged order at the north gate or quietly warn the watch. The choice changes who staffs the gate and which route they recommend. | A guard offers two dispatches. Inspect seals to identify which can pass safely. A mistake prompts a correction and a longer delivery route. |
| Hueco Mundo | **Shelter in the ribs**. At Quartz Hollow, read how drifting sand responds to a predator's call. Cross between shadows at Leviathan Ribs. Draw the hunter away from a stranded pack or confront it. Reunited scouts mark safe ground near Moonwell. | A passing squall shifts the safe line between three existing landmarks. Follow the scouts' signs for shelter or cross exposed ground under spirit drain. |

Prototype each realm separately after the pilot. Keep the existing letter and rain-song sequences playable. These follow-ups need their own content and co-op review before production.

## Implementation and release checks

Paths below are relative to `game/scripts/adventure/`.

1. Extend `TownStamps.cs` and `TownLifeGroups.cs` for the pitch, bench and dialogue. Reuse `TownMap.cs` pins only on request. Place the bench interaction outside the stamp and street conversation radii. Recheck range and activity state when accepting an action in `Quests.cs`. Suppress ambient distractions during fights and timed events.
2. In `TownPlanProgress.cs`, derive eligibility from `TownVisits`. Add one optional completion flag to `Journey`, default false. Save through the existing progress path after a successful cheer. Keep the bench, number and chalk effects cosmetic, with no collision. Rebuild the lit number from character state when `KarakuraPlacesPark.cs` streams back in. Retire effects with their district.
3. Friends can explore together. Each player inspects clues and resolves the personal memory locally. A guest cannot advance the host's story. Share no physical ball, currency or encounter timer. Use `TownClock` for ambient variants. Leave host-owned waylights and their reward ledger untouched.
4. Test all six stamp orders, every legacy stamp count, all origins, repeated inputs, save and reload, character switching, reconnects with mixed completion, rapid flight through the district and a muted-audio run. Verify one rally payout, no extra payout, no displaced story pin and no duplicate props.

**Pilot gate** — In ten fresh sessions, give players fifteen minutes of free exploration after the opening. Aim for six voluntary detours and four unprompted visits to a second linked landmark. Among five players who finish, at least four should recognize a lasting change on a return visit. Record observed counts and where people lost the thread. These are proposed design targets, not measured results.
