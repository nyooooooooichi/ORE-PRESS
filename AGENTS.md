# ORE PRESS — repository instructions

## Product authority
- Read docs/GAME_SPEC.md, docs/GACHA_CATALOG.md and docs/DEVELOPMENT_PLAN.md before work.
- For gameplay iteration, also read docs/GAME_RESEARCH.md, docs/GAME_ANALYSIS.md, docs/GAME_LEARNINGS.md, docs/IMPROVEMENT_LOG.md and docs/DEVELOPMENT_ROADMAP.md. Preserve prior measurements and distinguish simulated results from Unity runs.
- Preserve confirmed rules. Later explicit owner decisions supersede earlier ones; update documentation in the same change when scope or behavior changes.
- Treat provisional values and unresolved decisions as such. Do not invent a settled value or claim that a prototype is release-ready.
- Communicate with the owner in Japanese; use English for all player-facing copy and stable code identifiers.
- This is an original NOVA studios game. Do not copy proprietary game assets, layouts, levels or text. Use original or properly licensed assets only.

## Engineering
- Unity 6, C#, portrait mobile; keep core simulation and balance independent from scene/UI, ad and billing SDKs.
- Exact Unity patch and packages must be recorded after selecting a verified editor installation. No fabricated editor or SDK version.
- Use stable item/upgrade IDs, data-driven tables, deterministic testable math, and non-display numeric values for calculations.
- Do not use formatted K/M/B/T text as a balance source; test numeric boundaries and rounding.
- Persist local game state with versioned transactional saves and recovery; handle app background/kill and duplicate SDK callbacks.
- No account, migration, offline earnings, achievements, collection encyclopedia, or gacha pity.
- Stub third-party services during early development. Ads and purchases must not be considered live without verified SDK setup and store-policy checks.
- Do not commit tokens, service credentials, signing keys, personal data, generated cache folders, or secrets to this public repository. Keep Unity .meta files and project settings once generated.

## Change procedure
- Make focused changes on a feature branch and review the diff before merging. Never force-push or overwrite unrelated user changes.
- Keep test cases near the implementation; run applicable tests and report exactly what was run and what was not.
- Before marking any phase complete, check its acceptance criteria in docs/DEVELOPMENT_PLAN.md.
- Avoid scope creep. Ask the owner before changing explicitly adopted functionality; use documented provisional tuning only for experiments.
