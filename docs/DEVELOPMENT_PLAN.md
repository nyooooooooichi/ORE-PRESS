# Development plan — ORE PRESS

Date: 2026-12-18. Unity 6.7 LTS (6000.7.0f1) project initialized by the owner and synced to GitHub. v0.7 retains the permanent physical ore loop and footprint-wide repeated payouts; increases ore size, anchors the squash and visible ram to the bed, shortens impact audio, and opens the central factory area with compact English controls. Unity compile/build and PlayMode checks remain pending. See [factory preview](FACTORY_PREVIEW.md).

Update 2026-12-19 · v0.8 fixes burst and gradual feeding, speed progression, presentation and write failure behavior. [External checks](IMPROVEMENT_LOG.md) do not close the Unity validation gate. See [roadmap](DEVELOPMENT_ROADMAP.md).

Update 2026-12-19 · v0.9 adds the livelier rebound, taller press frame and short impact/merge feedback. The approved $1 starting payout is unchanged from the preceding balance commit. Unity gate remains open.

Update 2026-12-19 · v0.10 trial increases physical ore diameter, entry width, squash depth and rebound height; adds rounded interface chrome. The 20-body cap, payout and save schema stay unchanged. Unity validation remains open.

Update 2026-12-19 · v0.11 displays each actual per-ore credit above the contact, sets the first paid ADD to $15 and trials revised costs. Unity validation remains open.

## Technology direction
- Unity 6, C#, 2D portrait. Select and pin an exact installed Unity 6 patch and compatible packages when the actual editor can initialize the project. Commit generated project settings and Unity .meta files; never hand-fabricate editor version or generated metadata.
- Keep simulation, economy, progression and gacha in testable C# domain code without scene or SDK dependencies. Separate UI and visual animation from economic state.
- Start with local saves and mocked connectivity, ads and purchase interfaces. Only connect production SDKs after their requirements are verified.

## Intended directory layout (not yet Unity-generated)
```
ORE-PRESS/
  AGENTS.md
  README.md
  docs/
    GAME_SPEC.md
    GACHA_CATALOG.md
    DEVELOPMENT_PLAN.md
  Assets/
    OREPress/
      Art/           # Original sprite, tiles and animations
      Audio/
      Data/          # Versioned balance/catalog data
      Scenes/
      Prefabs/
      Scripts/
        Domain/      # Currency, production, stage, gacha, evolution
        Application/ # Commands, timers and save orchestration
        Infrastructure/ # Save, connectivity, mock/live ads and store
        UI/
      Tests/
        EditMode/
        PlayMode/
  Packages/          # Unity-generated package manifest/lock
  ProjectSettings/   # Unity-generated editor configuration
```

## Delivery milestones and acceptance criteria

| Phase | Deliverable | Acceptance |
|---|---|---|
| 0 | Requirements and rules | Current product decisions documented; uncertain features visibly marked; 48-item catalog complete. |
| 1 | Unity foundation | Actual editor opens; portrait test scene builds; version + package manifest pinned; EditMode tests run. |
| 2 | Factory vertical slice | ADD ORE · FREE grants starter once and saves before feed; buy / merge / press-speed commands; one physical body per owned ore; real 2D rolling/collisions and belt traction; automatic repeated press contacts, individual local reward display per credited ore and one non-overlapping sound per stroke, including all eligible stacked ores at most once per stroke; no press-triggered deletion, collection, or piston penetration; no payout without contact or offline. |
| 3 | Stage and persistence | Stage 1 target $15K; stage 2 $200K; approved progression and reset semantics; stage unlocks correct; saves survive reload, interruption and schema updates. |
| 4 | Evolution | Tree prerequisites, PICKAXE spending, bonuses and persistence; all node values defined and tested. |
| 5 | Gacha/equipment | 25 KEY/pull; 48 defined items; 9 MYTHIC; rarity probabilities and per-item odds tested; one slot/category; no pity; duplicate/level limits and ability combinations verified. |
| 6 | UI polish | English layout, accessible safe areas, centered HOME, pixel-art consistency, loading, tutorial and exact six settings actions working. |
| 7 | Monetization/connectivity | Mock and native integration separated; verified native receipt/reward callbacks; purchases idempotent; restore non-consumables; no offline launch; approved break-ad flow and fail-open behavior; consent/disclosures. |
| 8 | Balance and QA | Simulate stage 1–1K, review progression time, test all item effects, app kills and low-memory cases, numbers, performance/battery; Android device checks and iOS device checks. |
| 9 | Release readiness | Store policy/age rating/privacy/support/title rights review; production credentials configured outside Git; signed Android/iOS builds; actual store sandbox tests. |

## Minimum automated test coverage
- Economy: insufficient balance, exact cost, invalid/duplicate commands, nonnegative values, VIP +20% production bonus; display formatting 999, 1K, 15K, 200K, 1M and rollover boundaries.
- Time: production only in active play; pause/resume; never pay for offline time; missing connection prevents initial entry.
- Stages: 1=$15K, 2=$200K, 3 formula, all baseline 1K targets finite and monotonic, no duplicate clear reward; final reset/carry-over rule after approval.
- Gacha: total chance 100%, 48 unique IDs, 16 per category, 3 MYTHIC per category, no negative keys, 10-pull = ten independent rolls, injected deterministic RNG tests plus statistical sanity check; duplicate handling at max level.
- Save: atomic writes/recovery path, schema validation, malformed save, interrupted transitions, idempotent grants.
- Break: 600 active seconds, no background increments, pending state persists, ten-second cumulative grace survives repeated resumes, failures do not block play permanently, REMOVE ADS entitlement suppresses automatic placement, simulations are not production-policy approval.
- Store: cancellation/failure/repeated completion cannot grant multiple KEY packs or non-consumables; restores do not invent game save data.

## Developer workflow
- Use focused feature branches and reviewed changes with concise, testable acceptance criteria.
- User intent and approved decisions take priority; record tuning experiments separately until validated.
- Before committing review generated files, asset license/provenance, secrets, and relevant tests. Document what could not execute.
- Initial Windows development; provision Apple-compatible build/signing for iOS at release stage.
