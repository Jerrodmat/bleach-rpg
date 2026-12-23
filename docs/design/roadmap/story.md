# Platform Zero

## Campaign and player choice plan

**Design goal.** A player should be able to tell a friend what they did to find their sister, why they chose that approach, and what changed on their next trip through town. Start with one Fullbringer investigation that can answer all three questions.

### What exists today

Adventure has five chapters per origin. [The scenes](../../../game/scripts/adventure/StoryScenesProgress.cs) give each protagonist a personal mystery. Neri and her sibling once communicated by tugging a bracelet. Two pulls meant safety, three meant rescue, and a fourth was their private joke. That fourth pull deserves to be a player action.

The [story rules](../../../game/scripts/adventure/StoryProgress.cs) already remember two decisions. The first changes the ambush and the requirement to help Aya or prove mastery. The second sends the player to Ren or a faction rift. Both affect passive options and later dialogue. The shared realm structure is much more uniform. [The courier and relic](../../../game/scripts/adventure/Quests.cs) occupy the same positions across realms, and each guardian requires a western clue and four kills. A player can defeat a guardian before completing their personal story.

Everything below is proposed. Keep the five chapter rewards and existing branch decisions. Move one pivotal discovery out of a dialogue box and into the street.

## Playable outline for the first build

**1. Make the promise at school.** At the broken bracelet, preserve the two answers and preview their actual consequences alongside the passive descriptions. The ticket leads to a fast hunter and a favor for Aya. Listening through a keepsake draws a sentry and calls for mastering any keepsake. Allow deferral. On entering central Karakura, finish the existing release trial, counting moves already landed. Then follow the chosen lead.

| Ticket path | Keepsake path |
| --- | --- |
| Recover the paper crane on the east road and bring it back to Aya. She unfolds it against a lamp. Two holes align with the rail sign. She lends you the punched stub. | Master the bracelet, watch or wings. The bracelet takes five successful Pulse Reels. A mastered item plays a station announcement with the platform number missing. A caption shows two short pulses under a train chime. |
| Aya asks you to hold the stub under the sign marked 01. She can repeat the directions. | The item answers near the viaduct. Hold spirit sense to see the same two pulses on a service panel. Let players replay the signal with a button. |

**2. Find the platform that should be missing.** Place one interaction on the pavement under the central railway near X 48. Check clearance from traffic, piers and the existing relic prompt. Use the [01 sign and train](../../../game/scripts/adventure/KarakuraRail.cs) as landmarks. Initially give a direction and a sketch of the sign in the journal. Offer an exact pin immediately on request. Players who arrive early can inspect the blank panel and learn what is missing.

* With the ticket, turn the stub over until the punches frame the sign's zero. The wrong orientation reveals the conductor's stamp on the passenger side. Leave the stub in hand for another try.
* With the keepsake, pick the signal that matches the announcement from three captioned patterns. A wrong answer plays the passing train's ordinary announcement, then offers the original clue again.

Both solutions reveal a second platform number on the pavement. Three sets of wet footprints appear under the sign, stepping from the middle ring to the center and back to the middle. Let players walk the pattern or inspect a still diagram. This foreshadows the proposed solo Tollkeeper encounter. No train wait, timed input, hearing test or mandatory combat tutorial.

**3. Answer Neri.** The bracelet pulls three times. Offer two explicit replies and a way to leave. Preview the effect before confirming.

| Player reply | Persistent consequence |
| --- | --- |
| **Two pulls. I'm safe.** | Neri lights the way back for other passengers. Keep a paper lamp by the crossing. Inspect it to hear a passenger's account and pin the clinic stop. |
| **Four pulls. Remember this?** | A laugh breaks through the announcement. Keep a hand-drawn fourth mark on the rail sign. Inspect it to hear Neri's childhood memory and pin the school stairs. |

Save the answer on confirmation. Both destinations remain freely accessible. Neither choice grants combat power or advances the bus or stamp stories. On returning after chapter five, the lamp bears two names or the fourth stroke has a fifth beside it. Give Neri a different closing line in each case. The latter might be “I had years to think of a better joke.”

**4. Face the conductor.** Keep the cracked bell, four kills, guardian readiness, gate unlock and co-op eligibility unchanged for this pilot. Count progress in any order. If the Tollkeeper fell first, the footprints retrace the battle and the journal immediately offers chapter three after the reply and prior requirements. Otherwise resume the next unfinished hunt objective. Chapter three explains the reversed punch and asks whether to seek Ren's return ticket or intercept the train through a rift. Never make the player discover zero twice.

## Expand only after the pilot works

| Realm | Proposed dramatic question and activity |
| --- | --- |
| Karakura | **Who left this trace?** Investigate everyday objects and compare accounts. A witness or familiar object can reveal something a map cannot. |
| Seireitei | **Who can authorize a rescue?** Replace the repeated east-road fetch on new journeys with matching Ren's impression to a dispatch at the division courtyard, then presenting it at the north gate. Alternatively win the existing rift defense and extract the manifest with a patrol. The chosen ally opens the route to Shino and later staffs the crossing. |
| Hueco Mundo | **Whose voice can you still recognize?** Follow a call through the ribs to a buried platform. Separate the real voice from the Choir's imitations using the earlier answer. Ren's seal opens a shelter or the patrol secures a retreat. Preserve an accessible journal clue and unlimited retries. |

For the later two realms, prototype completed rescues as an alternate guardian trigger alongside traditional hunts. Resolve shared eligibility and guest credit before shipping that change. Leave existing optional letter and melody quests independent.

Use one location per realm with different evidence and actions for each origin. A Soul Reaper counts a missing cadet's footprints and answers roll call. A Quincy aligns a damaged survey with rooftop lights. A Hollow follows a food trail and leaves a share for an unseen cub. An Arrancar compares two signatures in a brass rubbing and gives the second soul a turn to speak. Prototype one more origin before commissioning all four.

## Delivery and verification

1. **Rules first.** Add a versioned personal reply in a proposed `PlatformProgress.cs`. Initialize the new requirement only for fresh Fullbringers in `Journey.Begin`. Treat absent data as legacy and keep the scene optional for those players. Preserve all chapter, mastery, errand and guardian flags. An unanswered legacy journey keeps its original ending. Reopening the panel or replaying a chapter grants nothing.
2. **Navigation next.** Derive one pending condition for `StoryGoal`, `SharedTask`, `GuideStep` and the journal. Append a party task value without renumbering existing ones. Update `SharedStoryMenu` and `StoryGuide`, including a return-to-Karakura hint from another realm. Keep props local to the save. Shared hunts and relics cannot answer for a guest.
3. **Build one street scene.** Budget one panel, two puzzle views, two small prop variants and two epilogues. Use captions and existing menus first. Defer custom cinematics, new interiors, new voice recordings and a moving train encounter.
4. **Verify before expansion.** Extend story, archive, guidance and shared-story tests for both leads, both replies, both chapter-three answers and guardian-first play. Reload before and after the reply. Check that two party members can leave with different answers and neither loses a reward.

Run eight first-time solo sessions, four per path. Target at least six completing the investigation without facilitator help, six explaining how they found zero, and five identifying their lasting change on a return visit. Repeat with two mixed-choice pairs. Any blocked progression, overwritten choice or duplicated reward stops expansion. If players recall the puzzle but forget Neri, revise the reply and return visit before adding another quest.
