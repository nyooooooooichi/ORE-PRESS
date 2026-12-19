# ORE PRESS | First-session review

2026-12-19 JST · reviewed main 653ec561 (v0.7), then the v0.8 candidate. [Test details](IMPROVEMENT_LOG.md) · [Evidence](GAME_RESEARCH.md)

The first purchase gives a clear physical object. The main weakness is what happens next. Every hit pays automatically, the player sees prices but cannot tell why two productive ores should become one, and a line can stop paying while the machine continues moving. The best early improvement is to restore trust in every physical purchase and show its benefit.

| Area | Diagnosis of v0.7 | Decision and remaining risk |
|---|---|---|
| First impression, tutorial and controls | The working room is uncluttered. FREE is clear, permanence and automatic pressing are implicit. The inactive button has poor price contrast. | Contextual hints stop after the opening, price remains legible, a small fill shows cash toward the next buy. Actual touch accuracy remains untested. |
| Fun, growth and pacing | A first hit pays 10 against a 35 purchase. Saving through four hits is a real decision only when the next use of cash is understood. Waiting on one ore alone took about 25 simulated minutes. | Show the small goal and net merge gain, keep the player in control. No gift revenue, permanent speed boost or price cut. |
| Physics and bugs | Restoring 20 ores masked arching at the belt exit. An 18th slowly purchased body blocked the descending face outside the paid region, suppressing all other earnings. | Widen the exit without extending the belt. Apply a clearance-gated impulse to a wedged ore. Dense arrivals still need Unity QA. |
| Art, animation, impact | Original palette and silhouette are strong. On a narrow viewport a compressed ore can be only a few pixels tall. Transparent edges add a gap. The old reward stayed horizontally centered, even for left impacts. | Trim atlas sampling bounds, place a short matching highlight inside the ore, protect a flat frame, follow the earning group and keep one readable total. |
| Audio and feedback | Exclusive impact and subdued coin tail already fit the design. Peak amplitude cannot predict fatigue or mobile latency. | No extra sound voices. Verify with speaker, headphones and mute at maximum density. |
| Economy and satisfaction | Timing floors and the solver step make level 12–20 effectively identical on a single ore. Speed writes can fail after spending. | Distinct late motion budgets and transactional spending. Existing valid levels, prices and save format survive. No retroactive grants. |
| Long-term engagement and content | Only stage 1 is playable. SHOP and EVOLUTION are preview notices. Targets alone do not deliver 1,000 interesting stages. An exponential lifetime add cost eventually grows faster than feasible income. | Keep the one-time stage reward visible and save promptly. Resolve carry-over and progression before expanding content. |
| Originality | A persistent productive ore is distinctive. Unexplained auto-pressing risks becoming passive wallpaper. | The visible result of a merge and the next earning hit should connect. Test whether players can explain this before adding more systems. |
| Performance and stability | Per-frame sprite-name construction, repeated component lookups, inlet scans and frequently constructed suffix arrays add avoidable work. Synchronous save writes may create hitches. | Cache sprites, label suffixes and ram image, share inlet state. Profile allocations, canvas rebuilds, save latency, thermals and dropped frames in Unity. No device performance claim. |

## Balance interpretation

At the first matching pair, two tier-1 bodies pay 20 in a full stroke and one tier-2 pays 30. The 100 merge costs ten full strokes of incremental value. Another 43 purchase adds the same 10 for less cash, but takes another slot. This is worth showing. It does not establish an optimal strategy. In the fixed scripts the first speed purchases did not beat merge-first. These scripts are not estimates of human retention. Stage resets, talents, gacha effects and monetization remain outside the measured loop.


## v0.9 owner feedback and code diagnosis

The owner reports stationary ores and unsatisfying press proportions. v0.8 targeted ordered bed slots with a strong horizontal velocity controller, while the upstroke kick was only 1.45–1.75 world units/s vertically and .46 horizontally. In isolation at 2.2x gravity that vertical kick yields about 1–1.4 design pixels of lift. The new release aims for a visible hop and actual rotation, with reduced centering in the middle and reduced launch height as speed/density increases. Taller framing and a thicker head make the travel more legible. This is a code diagnosis, not a new user study. The $1 income change also makes the first $35 purchase require 35 hits instead of four; all older pacing comparisons used the old $10 baseline. Prices remain at the owner-approved working values and need a later balance pass.

## v0.10 owner feedback

The owner reports that the force of the crush is still weak, ores are too small, rebound is barely noticeable and the rectangular interface feels rigid. In v0.9 a sprite occupied roughly 22 viewport pixels at 540×960; at the fastest grade ideal lift was only ~0.4 design pixels. Enlarging sprites alone would mismatch collision geometry, so resize the actual bodies and clearances together. Use brief progressive deformation instead of a single snap, preserve the grounded base, and bound a higher physical hop with temporary gravity. Round the interface chrome but preserve the original pixel factory. Earlier v0.9 speed tuning is traded against a longer visible impact/flight window; all 21 nominal grades must still be distinct. This diagnosis is based on owner feedback and source, not a player cohort or real Unity run.

## v0.11 owner feedback

The owner wants individual local cash labels instead of the previous aggregate popup, so players can identify the income of each ore. The supplied reference screenshot illustrates the readability of an outlined, bright income number near its origin; use that general principle with our own typography, colors, assets and factory layout. Source inspection also shows the old $35/100/400 costs after the $1 income reduction result in long first waits and expensive merges. A local numeric model compares changing only ADD to $15 against three trial curves. Select a first $30 merge and $120 speed grade, with a softened ADD tail: early permanent-ore growth remains affordable, merge adds one starter-worth of income and a free slot, speed remains a premium choice as aggregate production increases. The actual stage 2 reset/carry-over policy remains unresolved.
