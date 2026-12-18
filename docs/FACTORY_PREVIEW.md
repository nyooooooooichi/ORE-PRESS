# Factory preview v0.1 — development-only

## How to run
Use the existing Unity 6.7 LTS (6000.7.0f1) URP project. Open Assets/Scenes/SampleScene.unity and press Play. The factory preview builds its interface and input system automatically; no manual object/scene editing is necessary. For device testing, use a Development Build and the SampleScene. It intentionally does not bootstrap in production builds.

## Implemented in code
- Original pixel atlas for the press, conveyor, factory environment, ores and interface icons. Safe-area responsive portrait layout and full-width editor/landscape layout. See [visual direction and mockups](VISUAL_DIRECTION.md).
- One-time free starter ore; active play earns CASH on completed cycles; add ores, merge two matching ores (lowest available tier), improve press speed.
- Stage 1 earned-income counter separate from cash; $15K unlock indicator, one provisional pickaxe reward, stages 2–1000 target function only.
- Local versioned alternating-slot snapshots, digest-based partial-write detection, pause behavior without offline earnings; no account or migration.
- Settings shell and locked navigation; shop/evolution unlock placeholders, not operational.
- EditMode domain tests supplied. No Unity executable available in cloud implementation environment; compile, rendering, NUnit execution and phone tests are pending.

## Provisional tuning — not final owner decisions
| Parameter | Preview value |
|---|---|
| Starting CASH | 0 |
| Starter ore | 1, once |
| Starting ore value | $10 per completed press |
| Ore tier growth | 3x per tier; 10 tiers |
| Ore buy | $35, increases by 22% per purchase |
| Merge | Two matching ores into next tier; $100 at tier 1, then 1.9x per tier |
| Press speed | $400 starting cost, cost growth 1.8x; 1.12x speed per upgrade |
| Base press cycle | 1.25 seconds, minimum 0.32 seconds |
| Capacity | 20 ores; speed upgrades max 20 |
| Stage 1 completion | One pickaxe; stop advancing after stage 1 for this preview |

One press credits all currently owned ores in this prototype. Artwork movement is deterministic animation, not a finalized rigidbody/physics implementation. Subsequent stage reset/carry-over semantics, key sources, all equipment effects, boosts, evolution, actual ads/billing, online startup gate, support/privacy URLs, final audio/haptics, complete UI and production build remain unimplemented. Settings toggles persist but sound/haptic assets are not yet present.

Save snapshots are separate from any future release data. A corrupt latest slot can recover from the previous valid snapshot; this is not a security or cloud backup mechanism.
