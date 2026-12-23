# Hollow and Arrancar release playtest

The pass covered all 26 Hollow and 47 Arrancar schools. Each has its own combination of opener movement or crowd control, opener coverage, and finale coverage, plus an optional action between attacks. The keys are separate from the visual motif. Closing on a marked enemy, holding an angle, and spending spirit or health create different decisions even for schools with the same finale condition.

| School | What to practice |
| --- | --- |
| Fish Spines | Lunge into claw range. Commit to the ground string to earn a ward, then land Spine Crunch before the two-second window closes. |
| Deep Angler | Cast Drop Lure from a gap you can close. Pull an ordinary target, or rush a heavyweight yourself, then bite after changing range by at least four metres. |
| Screech Nest | Open on a tight cluster and stay near the cast point. Wait for the mark before placing Burst Cry on the same foe and its closest neighbors. |
| Sand Eel | Open in melee, press the opener again to retreat, then fire back along the lane you left. |
| Sun Worm | Spend spirit on Rupture and the optional ward between casts. Close the ring at low spirit to collect the refund. |
| Echo Step | Open close and recoil. Recast to return when the opponent follows, or leave the echo behind and widen the gap to qualify for Far Echo. |
| Glass Hunger | Trade some health for spirit when already hurt, then recover health by closing the pair on the group drawn in by Soul Taste. |
| Wolf Arsenal | Split the first volley between nearby targets, then line up the pack along the narrower salvo. |
| Rain Shark | Hold a single lead target with Rain Teeth. Retreat past eight metres and spread Cloud Break across the line approaching you. |

The deterministic console harness used the game's school sequence, damage, coverage and co-op acceptance rules. At 100 power it scanned legal opener ranges in quarter-metre increments with up to one six-metre step. It included shot range checks, optional recasts, spirit regeneration, core-art costs, and the finale's five-second expiration. It ran the same scenarios against a heavyweight immune to displacement and binding. Both target types allowed the relevant counter, core hit, wound or low foe health when the kit required it. The pack run used 120 seeded placements of six secondary enemies per attack and the shared splash limits.

| Result | Hollow | Arrancar |
| --- | ---: | ---: |
| Legal qualifying pairs against both target types | 26 of 26 | 47 of 47 |
| Qualified pair damage at 100 power | 430–699 | 474–700 |
| Highest 12-second single-target damage ceiling | 1,677 | 1,767 |
| Highest mean pair damage including splash in the sampled packs | 1,139 | 1,204 |

Fish Spines and Split Jaw use a ward and a defense reward because a one-second cooldown reduction would allow four uses of their four-second openers in a single release. Wolf Arsenal and Rain Shark give up broad coverage on one cast to retain distinct targeting decisions and lower pack damage. The modeled ceilings omit time lost to movement, separately damaging core attacks, terrain, stagger and boss phase changes. They measure attainable sequences and damage budgets. Live controls and encounter pacing need Godot playthroughs.
