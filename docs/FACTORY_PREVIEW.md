# Factory preview v0.5 — persistent physical ores (development-only)

## Owner feedback
The supplied 22.8-second recording of v0.4 shows a persistent pile of 20 copies despite only 3 owned ores, CASH $11.33K unchanged, and the head repeatedly reversing without a successful crush. The owner explicitly rejected consumable ore and the collection bin. Purchased ore must remain in the working area and pay each time it is pressed.

## Revised loop
- On a fresh save, **ADD ORE · FREE** grants one real starter body; after that the same prominently placed button shows the CASH price. Each successful purchase adds exactly one tier-1 body at an available entrance position. Both free and paid purchases persist first. If the inlet is occupied or CASH/ownership capacity is insufficient, no purchase occurs.
- No infinite FEED ORE button, no duplicate highest-tier copies, no collection tray or disappear-on-crush behavior. This is a deliberate preview control simplification to match the permanent-ore direction.
- Each owned ore retains its actual tier and body identity across strikes. After every genuine descending head contact, the ore earns its tier's value at most once for that stroke. It can earn again on the next contact. No body is created, recycled, moved to a bin, or destroyed by impact.
- The original atlas and English UI remain. Smaller 11.2 design-pixel ores, a short infeed and guarded gap lead into a broad receiver with room for all 20 bodies in a row. Real 2D gravity/rolling/collisions and force-based traction remain. Gentle lateral forces distribute the ores across the bed; after head clearance impacted ores get a small physical rebound. These motion/size parameters are provisional.
- The press computes contact with the actual circles and its rectangular underside (including partial edge contacts) on the 120Hz step. The stroke stops at a small surface clearance instead of getting blocked by a second mismatched cast condition. The displayed ore briefly squashes vertically while its physical circle stays intact, preventing shape-change pile instability. Original impact/chime, flash and combined cash popup occur at contact. No payment for a side obstruction or an ore that has not arrived.
- MERGE explicitly combines two same-tier owned ores into one higher-tier body. This is the only normal gameplay action that removes an ore body. Press speed upgrades remain.
- The saved ownership is restored into the receiving bed on reopen: e.g. the recorded 3 owned ores restore exactly 3 physical bodies, not 20 copies. CASH, tiers, upgrade costs and starter flag use the existing save schema. Restoring creates no coins and there are no offline rewards. Press income is saved in short batches (approximately one second) to reduce synchronous disk writes; abrupt termination can lose the final unsaved income interval. Purchases, merges, pause/quit persist immediately.
- Stage 1 and other existing preview limitations remain unchanged.

## Runtime acceptance checklist
Use Unity 6.7 LTS and the existing SampleScene, optionally select a 9:16 Game view. New profile:
1. Start at zero; tap ADD ORE · FREE. One body appears, paid price replaces FREE. First actual press awards CASH; leave it and verify the same body repeatedly earns, never disappears or moves to storage.
2. Buy a second body once affordable. Count in the scene equals owned count; no unlimited FEED button. Repeat acquisitions and merge; each purchase increases by one, merge decreases by one and increases tier.
3. Reopen without clearing saves. Restore exactly the owned tier counts, retain paid-price control and cash; no offline payout.
4. Test 20 owned ores (including at highest press speed). Verify that cash keeps increasing, all ores stay visible and contacts do not jam or overlap the head. Check audio/visual feel and portrait layout.

## Validation status
Added PlayMode tests for repeated hits on the same original body, six rapid paid adds, real collision contacts, merge, saved-state restore, full 20-body chamber at .32-second cycle, contact geometry and one payout per body/stroke. Added EditMode paid purchase rollback test.
Static check: evaluated 19,899 sampled circle/head contact positions against the analytic rectangle overlap equation (zero computed overlap after clearance), and checked every 1–20 slot arrangement (minimum center spacing exceeds diameter by about 0.316 design pixels). Checked delimiters in six edited C# files. These are geometry/source checks, not a live physics simulation.
Cloud environment has no Unity Editor or C# compiler. Unity compilation, PlayMode execution, portrait rendering and gameplay feel are NOT verified. Static geometric checks are not a replacement for those runtime tests.
