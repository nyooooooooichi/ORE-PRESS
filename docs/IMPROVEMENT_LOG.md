# ORE PRESS | v0.8 improvement log

2026-12-19 JST · starting commit 653ec561317fc03023c23ea8392d7760b29066ef · scope is the development preview. Revert the v0.8 merge to restore the v0.7 code. Both use schema 1. Reverting code does not reverse player purchases.

## Test boundary

Unity Editor, a connected Unity device and a Unity build runner were unavailable. A temporary Linux harness compiled the actual C# FactoryModel, FactoryPhysics, OreBody, PressFeedback and PressVisuals sources with Mono 6.12.0.199. A small compatibility layer mapped scene, collider, contact, transform and force calls to native Box2D 2.4.1. It used 120 Hz, gravity -9.81, 8 velocity and 3 position iterations, the code's material and body parameters, and stubbed audio playback. Save delegates simulated success, rejection and exceptions. This is a comparative experiment. Solver, contact ordering, frame scheduling, audio output and the Unity scene can differ. No Unity test suite, real disk recovery, iOS/Android app, PlayMode, final UI layout or listening test was run. No telemetry or paid services were used.

The disposable adapter was outside the Unity project. The repository retains regression scenarios in FactoryModelTests.cs and FactoryPhysicsTests.cs for the actual Unity runner. The numbers below describe the temporary setup, not a reproducible Unity benchmark or a measured player cohort.

## Pass A · Transport and payout trust

- Baseline restore of 20 worked, while rapid feeding could leave only 7 of 20 earning. Two circles braced between the belt lip and guard. Check distinct IDs earning within the observation window, capacity and overlap above 0.15 design pixels.
- Burst matrix used levels 0 and 20, 7/12/16/20 bodies, purchase attempts every 1/2/3/4/5/6/7/9/12/15/20/30/45/60 solver steps, with 15 seconds plus the nominal feed time. Failure counts across the same 112 conditions were **50 baseline, 40 downward assistance, 4 shifted belt with long shield, 0 shifted belt with raised guard tip**. Select the geometry fix. Both belt endpoints moved left four pixels with length unchanged. The shield ends at y=87 instead of 116, still below the raised face at 69. The renderer uses the same guard span.
- Re-ran the matrix after all changes. 0/112 failures. Additional dense feed sweep at levels 0, 6, 12, 20 and 26 intervals from 1 to 60 steps passed 104/104. The sweeps overlap, so these are not independent samples.

## Pass B · Speed, spending and first decisions

- Baseline on one settled ore took 38 solver steps per successful strike for every level 12–20. Decreasing the duration alone can round to the same frame. Retain grades 0–12, alternate removing a solver step from lift and approach after 12. The nominal tuning input reaches 0.24 s. Measured periods in steps for levels 0–20 were 119, 109, 98, 86, 79, 70, 64, 59, 52, 48, 44, 41, 38, 37, 36, 35, 34, 33, 32, 31, 30. A full restored 20-body bed measured 37 to 29 steps over grades 12–20. Height and motion vary the trigger. Prices, cap, old levels, ore payout and starter eligibility are untouched.
- Speed now rolls back balance and level if a save rejects or throws. Cash toward ADD is shown inside its existing button. MERGE displays the resulting ore and exact net gain per fully eligible press. Every merge tier was checked against the value difference. The speed button displays current grade. A short state-based hint explains that the initial ore remains productive. Stage 1 clear triggers a prompt save and a short reward notice.

## Pass C · Long sessions expose a different stall

In the incremental purchase script the 18th ore lodged near x=59, outside the payable area. Its surface limited the head before a paying contact, even after the burst fix. Buying more was impossible. Keep the eligibility test. Give a low-velocity incoming body a small upward/right impulse at a packed lip only when the head is clear. Do not inject earnings. A separate settled-bed sweep started with 15–19 restored bodies, ran 360 steps, then added through 20 every 1, 60 or 240 ticks, at levels 0, 5, 12, 16 and 20. 75/75 ended with every body earning at least twice within the limit and overlap at or below tolerance.

Times below are active simulated seconds. Start with one free ore, attempt one affordable action at a time, wait at least 0.5 seconds after each success. Merge strategy prefers merge then add. Mixed strategy prefers up to three speed buys then merge then add. Require cash = credited minus spent, exactly one clear reward, matching inventory/body counts and one playback request per accepted audible batch.

| Route to 15K | v0.7 | v0.8 | v0.8 credited / spent | Observations |
|---|---:|---:|---:|---|
| Free ore only | not timed | 1487.84 | 15000 / 0 | 1500 contacts. Leaving the app closed still earns nothing. |
| Only add | stalled at 4760 by 180 s | 100.12 | 15090 / 6806 | 19 purchases, 99 accepted strokes |
| Merge first | 49.12 | 46.83 | 15120 / 13663 | 21 buys, 19 merges |
| Speed when affordable, up to 3 | 47.44 | 48.17 | 15130 / 14111 | 20 buys, 18 merges. A regression of 0.73 s against that route's own baseline. |

First hit 1.52 → 1.33 s, first paid ore 4.49 → 4.31 s and first merge on the merge-first route 13.42 → 12.21 s. No price changes are justified from these scripted runs alone. A one-stage sprint can undervalue speed. Check longer sessions once stage carry-over is decided.

## Pass D · Contact readability and regression

- Inspected the original sprite atlas and recomposed three contact frames from solver positions. A narrow, flat ore was hard to pick out and the ram included transparent padding. Trim sampling rectangles, highlight the lower edge inside the original ore, track the batch centroid with a clamped cash label and extend its lifetime from 0.30 to 0.37 s. A new stroke replaces the label. The same edge briefly marks the surviving merge result.
- Protect the first flat frame during long updates and carry forward remaining simulation time. Checked 10, 12, 15, 20, 24, 30, 45, 60, 90 and 120 simulated frames/s for 10 seconds, with 1 and 20 restored ores at levels 0, 12, 16 and 20. 80/80 runs observed the first body's flat pose on hit frames, at least nine strikes and no measured overlap above tolerance. This is not a frame-rate or battery measurement.
- Mono + NUnit 3.14 assertions via a local reflection runner passed 18 domain cases and 13 selected adapted cases (31 total). The latter were four coroutine bodies advanced synchronously, three popup boundary cases, waveform timing, stacked visual projection and four compact layouts. Existing Unity-only tests were not counted. Sound samples were checked numerically. Audio was not auditioned. Cached sprite lookup removes a per-frame ore-name concatenation. No measured allocation or speedup claim.

## Provisional director scores / 100

These are design judgments after each pass. A score is a hypothesis for human review. Stability is intentionally conservative without Unity execution. Unchanged evidence retains its prior score.

| Dimension | v0.7 | A | B | C | D | Basis and remaining limitation |
|---|---:|---:|---:|---:|---:|---|
| Fun | 42 | 46 | 55 | 59 | 60 | Fewer dead purchases, meaningful pair choice, add-only recovery, cleaner contact. One factory still repeats. |
| Satisfaction | 49 | 54 | 58 | 62 | 68 | More ores contribute, real speed gains, uninterrupted income and visible flat pose. Listening test pending. |
| Retention potential | 28 | 30 | 34 | 36 | 36 | Less early friction, clearer next goal and fewer stalls. No playable second stage or cohort data. |
| Controls | 56 | 60 | 66 | 68 | 68 | Safer burst input, button state and save rollback, gradual buying works. Touch ergonomics untested. |
| Visuals | 57 | 57 | 59 | 59 | 63 | Original atlas, result icon, aligned edges and contrast. No device rendering. |
| UI/UX | 49 | 49 | 64 | 64 | 67 | Guidance and net gains, then local reward placement. Thin row still needs finger tests. |
| Presentation | 52 | 52 | 56 | 56 | 65 | Clear feedback, then retained contact frame and merge highlight. No new sound layers. |
| Balance | 37 | 41 | 52 | 54 | 54 | Less lost production, distinct speed grades and viable add route. Late exponential costs remain a risk. |
| Originality | 55 | 55 | 56 | 56 | 57 | Persistent ore identity better explained and highlighted. Underlying mechanic is still the same. |
| Stability | 32 | 47 | 51 | 60 | 62 | Burst matrix, rollback, settled lip fix, then frame sweep. External solver only. |


# v0.9 · Motion and proportions (2026-12-19 JST)

Base: bed77e46563be1474c9d792fa074dd165395e7d5. Owner feedback: static-looking ore, unsatisfying ram/frame size. Preserve $1 tier-1 payout, triple progression, existing prices, capacity, starter flag, persistence, merge and contact-only reward semantics.

- **Motion pass:** keep the 27×6 belt run and relative guide/guard/bed geometry, translate the inlet and bed down 40. Increase head thickness 16→24, shaft 18→24, frame 184→224 design pixels. Rebound after visual recovery and release clearance, with real impulse/spin, weakened interior steering and edge bias. Limit the up-kick based on density and time toward the next stroke; retain the stronger lip-clearing controller.
- **Feedback pass:** short bounded chamber-only recoil, brief merge flash/glints, merge clip on the same exclusive audio channel only when idle. Shorten press clip .136→.118 s and vary pitch subtly by batch size; keep quiet coin amplitude .027 and single audio voice. Keep one summed payout label, earned at impact only.
- **Regression maintenance:** update outdated $10, $30, $90 assertions to $1, $3, $9; extend the existing gradual stage route's simulated time budget to reflect lower income; add launch, motion, frame and payout tests. Historical v0.8 figures above are unchanged.

Verification in this environment: Git diff and independent Python reduced-model checks, **not C# or Unity execution**. Analytic geometry preserves the belt/guide offsets. At 540×960, nominal machine footprint changes from 498×305.4 to 494×368.9 design-viewport pixels; tested with the same layout formula at 540×840, 540×960, 540×1170 and 960×620, with positive margins. Ideal ballistic peak heights for a single ore at base grade are ~12.29 design pixels versus ~1.2 previously; full chamber ~4.03, grade 20 ~0.40 (before contacts and solver effects). A simplified one-circle floor/ram timing model produced successively shorter five-period tick totals at all 21 grades: 605, 545, 490, 435, 400, 355, 320, 300, 265, 240, 225, 205, 190, 185, 180, 175, 170, 165, 160, 155, 150. The model does not simulate stacking, conveyor contacts, collision-order variations or Unity rendering. Unity EditMode/PlayMode, actual multi-body jam behavior, perceived sound and visual feel remain unverified. Do not treat the previous v0.8 bridge tests as a pass for v0.9.

Provisional director scores (design review only, not player/engine measurements): fun 62/100 (repeat motion target); satisfaction 73 (larger rebound and heavier-looking head); retention 34 (same limited stage content and $1 pacing); controls 68 (unchanged button layout); visuals 66 (taller frame); UI/UX 67 (fixed controls); presentation 71 (recovery, recoil, merge cue); balance 46 (starter price relative to income worsens); originality 57 (persistent ore remains); stability 55 (new dynamics require actual solver validation). These are subjective estimates and may fall if a real play session exposes regressions.

# v0.10 · Larger, livelier ore and softer interface (2026-12-19 JST)

Base: 30d1f69fb1d7b6c71d68f4e446e77d6f7feddc4e. Owner reported weak crush, tiny ore, overly square UI and almost no visible rebound.

- **Physical scale:** circle/sprite diameter 13.6→20 (+47%); at 540×960 nominal visible diameter 22.4→32.9 viewport pixels. Shift shield/guide/ram left edge to 75/77/78; unchanged belt length 27.66, widened inlet. Change restore positions from a staggered partial second row to ten per full row to avoid slot duplication at capacity. Stronger packed-lip tap with existing head-clearance condition.
- **Impact:** contact still triggers a single immutable batch, then progressive 86%→28% squash over 25–39ms, 58–90ms impact beat inclusive of compression, faster recovery, stronger short original impact with quiet coin and payout text pulse. No new audio channel.
- **Rebound:** density/tempo-based target arc with temporary bounded gravity scale (2.2–18; restored at flight end/escape), actual impulse and rotation, weaker interior steering, shorter flight for high grades. Minimum wait 80ms. Do not infer a comparable absolute production rate to v0.9; some high grades have a longer period in exchange for a visible hop.
- **UI:** procedural original 48×48 nine-slice round surface with soft corners, applied to the control panel, header, modal, progress bars and masked factory viewport. Existing art, English text, button actions and logical hit areas retained.
- **Checks:** 1,330 restore pairs all separated by ≥0.65 design px; 12 entrance points clear static surfaces and each other in geometric calculation. An independent Godot 4.8 headless transport-only proxy used matching circle and static geometry, 120Hz, approximate force/material settings and no ram. At purchase strides 1/4/15/60 solver steps, 20/20 bodies made physical receiver-support contact in 589/743/590/1503 ticks respectively. This does **not** verify the Unity solver, a running press, earnings, or stack rebound behavior. Independent Python reduced single-circle floor/ram timing model: five-period totals in ticks for grades 0–20 = 605, 550, 485, 440, 405, 360, 335, 310, 285, 270, 250, 240, 225, 220, 215, 210, 205, 200, 195, 190, 185. Single-ore simulated apex ~32.2 (grade 0), ~7.0 (grade 20), compared with v0.9's ideal ~12.3/~0.4; different models, not directly measured A/B. Actual Unity compile/PlayMode, dense press/launch jams, touch UI, audio and subjective satisfaction remain unverified. Added tests for progressive squash, larger ore geometry, high-grade rebound and display at slow frames.
- Haptics remain pending a native short-duration implementation; do not use the long generic device vibration at every automatic press. No changes to economy, purchases or inventory rules.

Provisional design scores, not play-test results: fun 65 (visible repeated motion), satisfaction 78 (deeper contact and higher hop), retention 34 (existing progression), controls 68 (same hit targets), visuals 73 (larger bodies/round chrome), UI/UX 71 (softened without extra pages), presentation 76 (visible press stages), balance 45 (slightly slower upper grades), originality 57 (same permanent ore principle), stability 55 (geometry/transport proxy passed, Unity multi-body press still pending).

**Additional dynamic pass:** In an independent Godot proxy with a manually positioned rectangular ram, mirrored stroke state machine, approximate contact detection, force/impulse/temporary gravity logic and two-hit-per-ore criterion (no C# execution, economy, UI or Unity solver), the first 8-condition sweep passed 6/8. At fastest grade a body could remain near the guide junction with an ore contact but not a guide contact; another run exposed a body that had only paid once. Widen the local forward-assist region to x∈[61,77), y>156, keep 2.8 world units/s drive, and use a clearance-gated upward/right tap with 0.22s per-body cooldown. Retest all 8 cases, grades 0 and 20, stride 1/4/15/60: 8/8 ended with 20 supported bodies each receiving ≥2 mirrored contact events. Low-grade solver-step totals 759/766/778/1578; high-grade 781/714/747/1763. The proxy is a comparative diagnostic, not a Unity test or proof against all jams. The actual Unity regression now requires two hits per bought body and includes stride 60.

# v0.11 · Local ore income and first-session economy (2026-12-19 JST)

Base: b0b9c08df948e75fd96659b3f49f0013de8bfd9a. Owner requests individual per-ore income at each stone's position and first paid ADD $15. Preserve one free starter, permanence, 1×3^tier payout, 15K/200K targets and 20 ore cap.

- One accepted press -> one immutable credit record per hit with ID, tier, actual cash delta and contact position; sum still reconciles with cash, with no second award or second sound. Pooled green, outlined local labels, upward fade, crowded-lane layout and faint leader only when displaced. Layout solved once per batch/viewport change. Zero-credit overflow suppressed. Reference image used only for general high-contrast local feedback, not copied assets, fonts or UI layout.
- Confirmed ADD 15; trial cost formula ceil(15 × 1.22^min(n,12) × (1+max(0,n−12)/12)^2.25), where n is existing lifetime paid buys. First five prices: 15,19,23,28,34. Trial MERGE ceil(30×2.75^tierIndex), PRESS SPEED ceil(120×1.7^level). The earlier pure exponential cost would exceed the cash cap far before the 511 paid buys required for a single tier-10 ore. New ADD prices at n=12,20,40,100,511 are 164,515,2449,19243,755438. No retroactive refunds or save migration; only future price quotes change.
- Independent economic comparison uses v0.10 reduced-model 21 stroke periods, all active ores eligible every stroke, free starter already at the bed, one affordable selected action per stroke. No physics/transport delay, ad, user input delay or actual Unity run. v0.10 $35/100/400: first purchase 35.3s, add-only 981.1s to 15K, merge-first 471.9s, speed/affordable-ROI 452.8s. Changing only $35→$15 gives 15.1s first purchase, add-only 854.1s, merge-first 369.0s, speed/ROI 353.4s. Selected $15/$30/$120 soft-tail variant: first purchase ~15.1s, first merge ~40–46s, first speed ~106.9s, add-only 852.0s, merge-first 300.5s, speed/ROI 261.9s to 15K. In the synthetic 200K cumulative run, ROI reaches 200K at ~538.2s; this is NOT playable stage 2 timing or proof of retention. Candidate faster $15/$22/$85 yielded 219.6s to 15K; retain the more measured $30/$120 path with distinct upgrade goals. Check actual first-session targets before final tuning.
- Numeric layout proxy: 165 dense/random adversarial layouts, 3,300 labels across 520×440, 520×680 and 940×340; no geometric overlaps or clipping, including all-equal clustered positions and widths up to 150. Actual Unity font metrics, rendering, overlap with moving machinery, device/touch, C# compilation and Unity Test Runner were not executed. Updated model tests for exact $15 threshold, rollback, merge/cap, monotonic and reachable costs, and PlayMode tests for credit IDs/amounts/positions, dedupe, one sound and label geometry.
- Provisional design scores (not actual gameplay ratings): fun 69 (more frequent choices), satisfaction 79 (local feedback), retention 39 (shorter early wait, stage 2 pending), controls 68 (same actions), visuals 74 (local high contrast), UI/UX 75 (individual attribution), presentation 78 (local feedback), balance 62 (simulated pacing/finite late prices), originality 57 (persistent ore), stability 57 (numeric checks only; prior actual Unity gate remains).

# v0.12 · Forge Steel visual direction (2026-12-19 JST)

Base: 1672b6608c05b42a884d9c12ae123691fb84b04c. Owner asks for richer pixel-art UI and industrial presentation. Reference image informed contrast and visual hierarchy only; no competitor assets/layout imported.

- Implemented procedural original point-filtered workshop backdrop and metal rail/wall/bed/ram art, custom Forge Pixel font, chamfered bevel UI, larger icons, separated ADD price plaque, stronger header and outlined labels. Transparent clipped play region keeps the same central height. No physics, cash, costs, free starter, persistence, or navigation feature changes.
- Checks: generated TrueType parsed with fontTools and FreeType; required UI glyphs present. Font widths checked at 540×840, 540×960, 540×1170 and 960×620 with worst-case test labels at minimum sizes. Added PlayMode resource/glyph/point-filter regression (not executed). Unity executable is unavailable, so actual import/compilation, Canvas appearance, touch interaction and game runtime remain unverified.
- Provisional design-only scores (not player tests): fun 69 (same loop), satisfaction 79 (same contact), retention 39 (same progression), controls 70 (cost grouping), visuals 82 (original more dimensional pixel style), UI/UX 79 (hierarchy and enlarged icons), presentation 82 (consistent steelwork), balance 62 (unchanged), originality 61 (own typography and visual identity), stability 57 (static checks only, Unity gate pending).

## v0.12.1 · Unity Safe Mode compilation hotfix

Owner's Unity 6000.7.0f1 console reported CS0246 in `FactoryPhysicsTests.cs` line 31: `FactoryArt` is invisible to the named PlayMode test assembly. The v0.12 change incorrectly referenced a type in the predefined Assembly-CSharp from `OrePress.Physics.Tests`. Move the existing pure rendering class and its unchanged `.meta` to `UI/Feedback` (the auto-referenced `OrePress.Feedback` assembly, already referenced by the tests). Leave its public namespace and code unchanged, and keep the regression test. No gameplay changes. Verified assembly definitions and source/metadata blob identity; Unity compilation still requires the owner's editor. Check nearest assembly definitions before adding cross-assembly tests in future.

# v0.13 · Loading screen (2026-12-19 JST)

Owner approved the generated factory illustration, transparent title logo, and lower progress bar. Implemented a separate blocking loading Canvas with exact PNG bytes, proportion-preserving background, safe-area title and rail, simple amber progress smoothing driven by completed startup phases (not a download percentage). Ore simulation, purchases and saves remain inactive until the loading view finishes; restores still earn nothing while closed. The preview checks Unity's platform network reachability before initialization and before entering the factory, shows NO CONNECTION / RETRY when reported NotReachable, and does not spin indefinitely without a retry control. Reachability does not certify internet access; production service probe remains TBD.

Independent geometry/phase smoothing checks at seven screen/safe-area configurations and four frame rates passed. Source, font and asset count unchanged except loading additions. Actual Unity compile, asset import, startup rendering, on-device offline/retry behavior and audio remain untested in this environment.

# v0.14 · Readable merge animation (2026-12-19 JST)

Owner reports merge lacks a visible animation. Keep the exact instant persisted two-to-one merge, tier value, price and physical survivor unchanged. The physics adapter now returns an immutable visual receipt containing the two chosen IDs, source tier, positions and rotations. Presentation alone renders two same-tier inputs accelerating toward the live result for 0.18 seconds, reveals the authentic new-tier sprite with palette flash and eight expanding light rays for 0.30 seconds, and plays an original brief two-note metallic chime on the existing exclusive audio voice. Press impact interrupts gathering and reveals the credited ore immediately; rapid independent merges get separate pooled effects, chains remove only superseded effects, with a bounded ten-effect pool. A pending merge chime may wait up to 0.18 seconds for the exclusive press channel; it cannot stack or interrupt a press.

Independent curve/pool proxy: 1,001 gather samples, 1,000 source-position pairs and 1,000 chain/rapid transitions passed; new PlayMode tests cover exact receipt, physical survivor, no contact award, visual endpoints and bounded audio. Unity compilation, scene rendering, sound, rapid purchase during merge and real PlayMode tests are not executed here. No anti-gravity change in this focused merge pass.
