# Adventure • Design review and build order

[Read the build review, see the game captures and inspect the test results](BUILD-REVIEW.md)

**Goal** — A player can tell a story about a discovery, an irreversible personal decision and a fight they won by changing tactics. Another player can reach the same ending with a different account. Judge the whole game separately from the quality of this plan.

## Review before development

Each proposal earns up to two points each for an original player action, a meaningful consequence, integration with existing systems, feasibility including old saves and parties, and falsifiable tests. Scores are a design judgment. They do not predict customer ratings.

| Plan | Initial | Revision required for approval | Revised |
| --- | ---: | --- | ---: |
| [Platform Zero](story.md) | 9 | Retain the two distinct solutions. Add a visible invitation to each realm's alternate route for every origin. Let players return to Karakura for a missed answer. | 9 |
| [One more pitch](world.md) | 8.5 | Give exploration mechanical value beyond the optional family story. Reuse the letter and melody to call two different guardians. | 9 |
| [The returning toll](combat.md) | 8.5 | Make successful and missed responses legible during recovery. Remove competing hints. Teach risk to every origin at the cracked bell. | 9 |

**Combined plan approved at 9/10.** Half a point remains for broader origin-specific scenes and half for longer-term social consequences. The amendments below govern implementation where the proposals overlap. Human trials remain a release check. Develop the candidate locally and use automated checks to find failures ahead of those trials.

## Order and ownership

1. **Narrative** owns the viaduct, ticket and keepsake puzzles, both replies, journal routing, persistent street changes and ending callbacks. A wrong answer teaches something. A player can always leave. Existing saves never gain a new mandatory condition.
2. **World** owns the three stamp clues, one unsolicited lead, bench puzzle, visual payoff and return dialogue. One optional pin at a time. A guest sees their own outcome. Daylight, audio settings and missed cues cannot lock a player out. Cut repeatable catch before cutting the consequence.
3. **Combat** owns the solo shield, warning art, chimes, recovery, response and rehearsal at the bell. Show why the guardian recovers early. Respect defensive abilities. Preserve existing online behavior until all peers can agree on the new geometry. A solo clue must not teach an incorrect online pattern.
4. **Integration** owns the cross-realm alternatives, HUD and campaign handoff. Use the same resolved story action in the journal and field. Show one urgent instruction while under attack. Keep critical health, threat, party and ability information. Let optional story reading wait until the attack ends.

## Changes that reach every origin

After the western clue in Seireitei, players can draw Shino out by delivering the watch letter to the north gate. In Hueco Mundo the Choir answers the completed rain song. Offer the choice of the landmark trail or the four hunts at the clue. Point to the next unfinished site on request. Players can switch midway without losing evidence. A previously finished trail counts. After the first guardian clear the hunt remains the repeatable route.

Keep real kill counts intact. Only the initial victory can settle missing hunt XP and coin value. Do not grant kills, bounties, mastery or shared hunt deeds for a delivery. A party member must earn their own trail or hunt and clue credit. Keep the existing guardian proximity and host rules. Verify the route in both completion orders and with partial hunts, legacy saves and mixed parties. Direct players who finish the campaign toward a named contract and a reason to try it.

## How to score the build

Rate each dimension out of ten. Weight combat decisions 20%, discovery 20%, story consequences 20%, progression 15%, readability and presentation 15%, and reliability 10%. Show all scores and evidence. Keep a first-time player's route separate from an optimized script. Passing unit tests supports correctness only. A repeatable progression block, lost save or incorrect reward prevents approval.

1. Reproduce the fast guardian route and try the new routes. Compare active and passive defense at equal gear. Check the new cues against the actual strike area, including the height cutoff.
2. Run both investigations, defer a reply, defeat the guardian early, reload, and verify the correct landmark and ending. Finish a stamp set out of order, leave the district and return. Test a pre-existing three-stamp save.
3. Inspect rendered screens during a warning, discovery and choice. Check that muted play remains possible. Verify multiplayer independently from solo before claiming parity.
4. With new players, record unaided detours, explanation of consequences and a demonstrated change of tactic. Use the sample sizes in the individual plans. Collect an unprompted overall rating before discussing the design. Report missing observations explicitly.
5. For each review below nine, pick the weakest evidenced behavior, change the playable experience and repeat its check. Track remaining risks separately from the numerical score.
