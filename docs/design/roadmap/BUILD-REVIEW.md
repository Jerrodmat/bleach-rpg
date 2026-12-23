# Adventure play review

**9.0/10 for the current solo Adventure build.** This is a designer’s assessment of the playable slice using the [approved rubric](README.md). The initial review was 7.2. The plan earned 9 before development. First-time player ratings and multiplayer quality remain open.

The biggest improvement is what happens if you wander off. A letter found in a courtyard can bring a guardian to the road. Following the same thread exposes a forgery. Tell everyone and the relief watch will take you to the north gate. Keep it quiet and a courier will take you up the hill. The consequences last beyond the investigation.

## Build decisions

| Pass | Review | What changed next |
| --- | --- | --- |
| Initial integration | Held below 9 | A wounded patrol behind a city block could prevent a reply at the railway. Changed the nearby danger check and replayed the campaign. |
| Wider play review | 8.6 | The Silver Loom stall hid the panel from the street. Some decisions left only a visible mark. Moved the panel, made the next lead recoverable in Journey and gave allies a way to repay the player. |
| Revised build | **9.0** | Verified the new sightline, all five shortcut destinations and a fresh campaign through chapter five. |

| Dimension | Weight | Score | Evidence and remaining friction |
| --- | ---: | ---: | --- |
| Combat decisions | 20% | 9 | A sentry exposes an opening on a miss. The Tollkeeper rewards movement and guarding differently. A strong build can still burst through the short opening. |
| Discovery | 20% | 9.5 | Three stamps work in any order. A letter and a melody can each replace four hunts. Trails remain useful after a clear. Journal pins can reveal the destination early. |
| Story consequences | 20% | 9 | Both replies to Neri change the street and return in the story. Each other origin has a personal discovery with two outcomes. Those four scenes are shorter. |
| Progression | 15% | 9 | The first guardian win settles skipped hunt XP and coins. No invented kills or bounty credit. Local allies open return routes. The optimized run still finished without spending stat points. |
| Readability and presentation | 15% | 9 | The bell diagram previews the actual danger zones. Guardian warnings clear competing tips. The journal can restore a lost pin. Dense menus still need a small-screen review. |
| Reliability | 10% | 8 | Clean build, 597 tests and repeated solo runs. Live parties, reconnects and long sessions remain unverified. |

## What the checks showed

**Campaign.** In the [fresh Fullbringer run](evidence/release.txt), the player recovered Aya’s crane, turned the ticket toward the panel, answered with four pulls, followed the courier and hunt route and finished at level 9. The next prompt named Last train out. A steering script chose targets and clicked dialogue immediately. Its 159 seconds of simulation cannot estimate a human playthrough.

**Combat.** The [five-origin comparison](evidence/probe.txt) placed unmodified level 4 characters at controlled positions for each beat in Godot. The same values held across all five origins. The [stationary attack trace](evidence/passive.txt) and the moving campaign run also show the difference during normal encounter timing.

| Response to the three tolls | HP lost | Opening |
| --- | ---: | ---: |
| Stay at the center without defending | 42 | 0.8 s |
| Guard at the center | 12.6 | 2.2 s |
| Step out, in and out | 0 | 2.2 s |

**World.** [One route](evidence/ride.txt) posted the forgery and stood with the pack. [A second route](evidence/rideB.txt) kept the evidence quiet and used a decoy. Both summoned Shino and the Choir with zero hunt kills. The tests used actual interaction buttons, staged positions and simulated guardian wins to check return travel. They verified the ballpark, north gate, Sōkyoku approach, Leviathan Ribs and Moonwell in both directions. [Four more origin scenes](evidence/echo3.txt) exercised a roll call, a survey, a scent trail and a rubbing. The two Fullbringer solutions were exercised separately.

**Build.** [Compiler and test output](evidence/checks.txt) covers the working project. Run `dotnet build game` and `dotnet test tests/BleachRpg.Core.Tests` with the project SDK. The scenario scripts ran in an isolated Godot copy using temporary profiles. The automated suite includes legacy saves, rewards, mixed story progress and the unlock conditions for each shortcut.

## Captures from Godot

[The cracked bell diagram](evidence/bell.png) · [The third toll](evidence/ring.png) · [Neri’s reply](evidence/reply.png) · [The lamp on the east road](evidence/lamp.png) · [The wave at left field](evidence/wave.png)

## Release checks still open

The new Tollkeeper pattern and free rides are solo features. Online parties keep the original third toll. Run two- and four-player sessions with mixed routes, a late join and a reconnect before extending the pattern online. Verify each member’s reward and saved choices.

Run the first-time sessions in the [combat](combat.md), [world](world.md) and [story](story.md) plans. Ask players to explain the toll, find a detour unaided, then return to a place they changed. Collect their rating before describing the design goals. Reopen the score if players miss these consequences or encounter a repeatable block.
