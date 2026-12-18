# Factory preview v0.4 — retained ore and manual press (development-only)

## Run
Use the existing Unity 6.7 LTS (6000.7.0f1) project. Open Assets/Scenes/SampleScene.unity and press Play. Select a portrait 9:16 Game view. The runtime preview uses the original pixel atlas and English UI. No scene object placement is required. Device testing requires a Development Build.

## Owner-approved changes
- First run: the existing ADD ORE control reads **ADD ORE · FREE**. Claim once; save the entitlement before spawning the first physical ore. The same button immediately shows its price. Further taps buy ore ownership only at the regular cost. No independent tutorial/free button.
- **FEED ORE** creates one dynamic ore per accepted tap at a free infeed slot. Real 2D gravity, rolling, ore-to-ore contacts and force-based belt traction. No timer-driven production or repeat while held.
- Short conveyor (approximately 55 design pixels); its exit is 49 pixels left of the head's edge. An open sloped guide delivers ores onto a separate plate beneath the piston. Rendered surface and head dimensions share the physics coordinates.
- Press activates when an ore is supported on the receiving plate or its stack; actual collider sweep and clearance guard constrain the stroke. During contact, the ore's collider and sprite squash together, the cash payout fires once per feed, and original metallic impact plus coin-chime audio plays.
- The same whole ore expands and moves to a visible collection tray via the front outlet. No crush-triggered destruction, fade or shard replacement. No reward on feed, upstroke, idle, or escape.

## Provisional mechanics & tuning
- Feed uses highest owned tier; ADD ORE increases merge stock. Tier captured on feed. The relationship between ore-count upgrade and throughput remains TBD.
- 20 physical/display bodies max. Rapid taps use separate spawn slots; overflow is queued until a safe slot is open, with LINE FULL at 20 outstanding. When the tray is full, a new explicit feed reuses a whole collected physical body rather than discarding it; it takes the selected tier. There is no autonomous re-feed. These are preview-only capacity decisions.
- 120 Hz isolated 2D physics scene, dynamic ores, kinematic ram, horizontal capsule collider during squash and swept contact; conservative clearance is measured after each step. The transfer to the collection tray is a separate scripted presentation plane with collisions disabled, not a new crushing event.
- Existing economy, stage 1 target ($15K), shop/evolution unlock placeholders, audio toggle and save path/schema are unchanged. Stage progression beyond stage 1 and other full-game features remain unimplemented. Vibration setting exists but native haptics do not.
- Only economy and starter entitlement persist. The physical factory/tray is reset on reopening, as in earlier previews. No offline revenue.

## Validation
Added EditMode checks for duplicate starter and rollback on save failure; PlayMode tests for idle zero, one immediately spawned body, actual squash-only payout, intact original body after crushing, six rapid taps, collision contacts, queue drain, visible head overlap, and rapid starter taps followed by an actual saved-state reload. Also checks geometry clearance.

**Not run:** cloud workspace lacks the Unity Editor. Compilation, PlayMode tests, portrait rendering, audio and gameplay feel still need actual Unity verification. Do not describe this as passed QA.

### Portrait acceptance checklist
1. Existing save: verify existing ADD ORE price, with no separate FREE modal. Fresh local save/profile: check ADD ORE · FREE and CASH $0.
2. Tap ADD ORE once, immediately tap it repeatedly; only one starter body, price changes to $35 and no extra free ownership.
3. Single FEED ORE: one ore immediately visible, rolls down short belt and guide; cash unchanged until receiver press squash, then +$10 and impact/chime. Ore expands and remains visible in tray.
4. Rapid FEED ORE taps: bodies collide, travel into receiver, every accepted feed pays exactly once and remains visible; no ore/head penetration, jam, or idle earnings. Repeat at upgraded speed.
5. Stop Play and start again, or fully reopen device build, without clearing save; starter stays paid-price and owned count is not increased automatically. No offline payout.
6. Confirm English text and pixel-art assets remain, and check 9:16 layout and sound setting.
