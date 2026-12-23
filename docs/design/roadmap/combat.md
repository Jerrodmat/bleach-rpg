# Combat and progression plan

**Design goal** — A first-time player should be able to explain how they beat the Tollkeeper. A returning player should be able to beat it a different way. Start with one fight and its approach, then test whether the lesson carries into the next realm.

## What the current game teaches

In scripted solo runs, four origins beat the Tollkeeper by steering into range and holding basic attack. The Soul Reaper reached the academy spar and needed Wind Cut. A separate Fullbringer run finished chapter five at level 9 using basic attacks, two arts and release, without deliberate defense or build investment. These are efficient scripted routes with automatic aim and near-instant menu choices. They establish what players can skip. Human difficulty and playtime remain unmeasured.

The [current signature](../../../game/scripts/adventure/SignatureProgress.cs) explains part of the result. At 55% health the Tollkeeper shields itself for three expanding attacks. A player who stays beside it risks only the first hit for 21 base damage. Even after taking that hit, they receive a 2.2-second opening with 25% bonus damage. At 245 maximum HP the guardian has at most 134 HP left. The [level 3 damage estimates](../balance.md) suggest an uninterrupted basic chain rotation can often finish the fight inside that window.

## First prototype — The returning toll

Keep the shield, HP, attack damage and total warning time. Change where the last toll lands and how the guardian recovers. Reuse the existing radial floor art, add inward and outward chevrons, and let a distinct chime mark each impact. The safe route for a grounded melee fighter is **out, in, out**.

| Beat | Warning | Dangerous distance from the guardian | One safe position |
|---|---|---|---|
| First | 2 s | 0–4 m | 5.5 m |
| Second | 1.25 s | 4–8 m | 2.5 m |
| Third, proposed | 1.25 s | 0–4 m and 8–11 m | 5.5 m |

Only the final footprint changes. Mark the safe middle with a broken white outline and show “Stand between the rings” when threatened. Each suggested move after the first covers 3 m. Verify walking with acceleration, ordinary camera angles and a 300 ms reaction delay. Keep ranged spacing beyond 11 m, vertical escape, cover, guarding, parrying and dodging viable. A player who reads the danger and retreats that far gives up immediate melee contact.

**Reward the last decision.** Avoid the last hit or actively guard it and keep the full opening. An undefended final hit gives 0.8 seconds of stagger at the same bonus, then a clearly signaled Threefold Volley with the existing 1.35-second warning. The guardian stays vulnerable throughout the follow-up. Suppress its ground echo until the volley resolves. Cancel the queued shot on defeat, disengagement or lost line of sight. Never fire it through a wall or stack it with another attack. Try the new footprint alone before adding this recovery rule, so testing can isolate which change matters.

**Teach it before the fight.** At the cracked bell, show three harmless pulses and a trail of footprints moving out, in, out. The Fullbringer viaduct investigation can foreshadow the rhythm with footsteps. All origins get the same readable boss warning even if they arrived before the story. After a knockout, offer a replay of the last unsafe zone at Nao. Keep the existing clue, four kills and early guardian credit. No additional tutorial completion checks.

## Give ordinary enemies a purpose

For the next pass, use one existing central sentry to rehearse stepping away and returning. When the player closes, the sentry plants its feet and commits to its current wide strike. If it misses, let it visibly kneel during recovery. If it connects, let it withdraw a short distance before the next decision. Preserve its usual HP and full warning. Skilled players can still interrupt or finish it first.

Pair it with an existing flanker only in an optional encounter. The flanker circles toward the player's previous escape side, yields during the sentry's warning, then commits to its own readable strike. Sample the previous **completed** exchange. Never track a fresh input mid-attack. Keep a clear walking exit, check wall clearance, and fall back to the existing spacing rules near buildings. Implement through `EnemyProgress.Decide` and `EnemyTactics.TickEnemy`. Restrict the experiment to town patrols so opening ambushes and field guards sharing those roles stay intact.

## Pace builds through decisions

Keep [fixed story difficulty and the level 8–100 contract ladder](../progression.md). Level 9 is a reasonable handoff if players understand their kit and have reasons to keep exploring. Test these changes before altering the XP curve.

| Moment | Proposed choice |
|---|---|
| First town patrol | Show one useful interaction from the equipped kit. For a Fullbringer, invite a pull into Pulse Reel. Read current bindings from `KeyForArt` and show an equip action if absent. |
| First guardian defeated | Offer a safe demonstration of the newly unlocked Toll Reversal. Let the player try its ward and movement against a replayed pulse, then compare it with their usual escape. Practice grants no mastery or loot. |
| Seireitei | Let a patrol demonstrate Shino's seal. Preview the choice between finishing a ground chain to restore the sealed art and switching to another attack. |
| Hueco Mundo | Let players bait a sequence of marks away from a safe route before facing the Choir. Reward predicting the final mark with time to attack. |
| Three guardians defeated | Surface the existing level 8 *Last train out* contract beside the next story goal. Respect party readiness and unfinished chapters. Offer both saved builds for comparison before deployment. |

Use `CoachProgress`, `TrainingPlanProgress` and `ContractBoard` for these prompts. Preserve refunds, prior mastery, manual hotbar choices, contract checkpoints and rewards. Give a struggling player clearer cues and optional rehearsal. Reserve tighter timing experiments for opt-in rematches.

## Implementation and multiplayer

1. Add a development toggle and local encounter trace. Record origin, level, equipment, warning start, position at impact, mitigation, incoming damage, stagger duration, damage dealt per opening and defeat. Compare identical starting saves.
2. Pass the selected footprint through `SignatureProgress`, `SignatureArt` and `Signature` together. Test exact boundaries, height, cover and visual agreement. Store the follow-up on the encounter only. Clear it with tactics on reset. Keep the signed stagger deadline used by snapshots.
3. Test solo first. Online guardians currently use different tactics. Leave existing party behavior intact during prototyping. Before rollout, version the shared pattern, let the host select the variant and resolve hits, and replicate the chosen recovery deadline. Give the party full recovery if any engaged nearby participant actively guards or evades the threatened last beat. Avoid rewarding an idle distant spectator. Implement synchronized volley geometry and timing before enabling the follow-up online.

## Proposed playtest gates

- Extend `SignatureTests` and `GuardianTacticsTests`. Preserve legacy and other-realm cases. Check the three walking positions, stationary center, shield overshoot, interruption, knockout and reconnect. Run `BalanceTests` and `EnemyTests` after patrol changes.
- Replay all five origins at matched level and gear. Compare holding attack at close range with the walking route and timed defense. Target a median saving of at least one 21-damage hit for deliberate play. Preserve at least one viable basic-attack victory through positioning for each origin.
- Recruit ten new players, two per origin. Aim for eight to describe a safe response without coaching and eight to win within three attempts. Ask each to demonstrate a newly learned tactic in the next encounter. If fewer than six can, revise the teaching sequence before raising difficulty.
- Test two- and four-player parties with a late join and simulated latency. Reject any mismatched danger zone, duplicate reward or lost guardian credit. If scope tightens, cut the optional enemy pair and rehearsal menu first. Keep clear warnings and synchronized outcomes.
