# Factory preview v0.3 — manual feed + 2D physics (development-only)

## Run
Use the existing Unity 6.7 LTS (6000.7.0f1) URP project. Open Assets/Scenes/SampleScene.unity and press Play. The factory UI, original pixel atlas, input and isolated 2D physics scene initialize automatically; no scene object placement is needed. For device testing use a Development Build. It does not bootstrap in production builds.

## Owner-approved revised game loop
- On first run, claim one starter ore; this also feeds the first body. Thereafter, tap **FEED ORE** once to immediately create one physical ore. Holding the button or doing nothing never spawns ore or awards money.
- Dynamic Rigidbody2D with CircleCollider2D, gravity, angular motion, ore-to-ore contacts and force-based belt traction. A sloping infeed uses the existing atlas. The press uses a kinematic Rigidbody2D with a box collider.
- The press starts lowering when an ore reaches the crushing area. Only a real collision beneath the descending head emits a one-shot crush event. Remove that live body, credit its tier value, and play synchronized original metallic impact audio, sparks and floating cash. Upstroke, feed, waiting and escaping bodies award nothing.
- No offline production or time-derived earnings. Modal screens, loss of focus and app pause stop the local physics stepping. In-flight bodies are not persisted; because feeding is free and no income is credited until contact, reopening cannot duplicate a press reward. Existing local economy save path and schema are unchanged.
- Existing responsive portrait/wide layout and the original art are preserved, except the added infeed, narrowed moving ram for clearance, ore bodies, and feed button. Older design mockups predate these changes.

## Provisional mechanics & tuning
- A tap feeds the highest owned tier; tier set when the ore is created. An ore ownership inventory is reusable stock for purchases/merges. Feeding does not decrement that stock. Newest owner direction supersedes the former automatic all-ore payout.
- 20 live bodies max; occupied entry slots temporarily disable FEED ORE (LINE FULL) until space opens. No queued or automatic spawn. Exact ore count upgrade-to-throughput relationship remains TBD.
- Existing preview values remain: starting CASH 0; $10 tier-1 crush; 3x per tier, 10 tiers; buy $35 and +22% per purchase; merge two compatible ores, $100 tier-1 with 1.9x cost growth; base speed upgrade $400 with 1.8x cost growth, 1.12x speed multiplier; base press cycle 1.25s (minimum .32s); inventory cap 20/speed upgrade cap 20. These are tuning placeholders, not newly approved balance.
- Stage 1: $15K earned progress, provisional 1 PICKAXE, shop/evolution unlock placeholders. Stage 2–1000 targets remain defined but stage transition not implemented.
- Factory room physics: 120Hz isolated local physics scene, force on actual conveyor contact, no visual position animation as a substitute for physics. The UI mirrors body coordinates and angles on both aspect ratios. Press collision events are guarded per instance before cash can be credited.
- Sound toggle controls the new synthetic feed/impact audio. Vibration setting persists, but a native haptic implementation is still not included.

## Validation status
EditMode domain tests and PlayMode physics tests are supplied. PlayMode cases cover idle earning zero, one feed growing exactly one body with no payout before contact, multiple bodies with once-only payouts, and actual ore-to-ore collision callbacks. This cloud environment has no Unity Editor, so compilation, runtime simulations, audio/device rendering and balance feel must still be verified on the actual editor.
 
Evolution/gacha/production ads/real store purchases/online startup/support/privacy URLs/final assets/stage transition are development work, not operational release features.
