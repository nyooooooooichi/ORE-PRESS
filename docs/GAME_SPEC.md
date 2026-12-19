# ORE PRESS — Game Specification v0.1

Baseline: 2026-12-18 (JST). Source: owner design conversation. This is a requirements baseline, not a claim that any feature is implemented.

**Status convention:** Confirmed = owner-approved or clearly established in the conversation. Baseline = previous assistant design accepted as the working direction, subject to balance testing. TBD = not yet decided; do not silently turn into a confirmed rule.

## 1. Identity and platform (confirmed)
- Title: ORE PRESS; development name: ORE-PRESS; studio: NOVA studios.
- Tagline: Crush. Merge. Evolve.
- Original 2D pixel-art incremental/merge factory game, mobile portrait.
- English player-facing UI, international audience, iOS and Android targets.
- Development: Unity 6 + C#, Windows for initial development; iOS build/signing pipeline remains to be arranged.
- Public GitHub repository by owner's explicit choice. No third-party assets may be copied.

## 2. Core loop (latest owner feedback; permanent ore)
1. First run: **ADD ORE · FREE** grants one permanent starter ore, saved before it enters the physical factory. Then the same control shows the regular price; no separate FREE button.
2. Each successful CASH purchase via ADD ORE creates exactly one permanent tier-1 physical ore. No infinite free FEED copies or consumable inventory. The preview removes the separate feed button in favor of one purchase/placement control. No automatic creation of new inventory.
3. Use Unity 2D physics for gravity, rolling, ore-to-ore collisions and contact-based conveyor traction. A short belt and guarded open gap deliver permanent ores into a broad receiver; visible head and surfaces match physical geometry.
4. The press activates automatically at the receiving area. CASH is awarded only when the descending press reaches an eligible ore's physical surface. At that instant all arrived ores in the receiving footprint (including stacked ores) earn their own tier value once per stroke; no duplicate payouts. The same ore can earn on every later press. Show synchronized squash, one local CASH popup per credited ore at its actual contact position (no summed popup; use nearby non-overlapping lanes when crowded), and one primary press sound with a much quieter coin tail, with no overlapping playback, then leave every ore physically in the working area. No disappearance, fade, shard replacement, collection tray, or press-triggered recycling. No payout from a timer, restore, spawn, side obstruction, upstroke, or offline time.
5. Normal ore payout starts at $1 (tier 1) and triples for each successive tier: 1, 3, 9, 27, 81, 243, 729, 2187, 6561, 19683. Spend CASH to add permanent ore bodies, merge two compatible ores into one higher tier (the only ordinary removal of a body), and upgrade press speed. Play through stage targets, earn PICKAXE, unlock evolution and equipment.
6. Maintain original pixel art and English UI. Prioritize physical feedback, rapid presses and no jamming.

Provisional preview geometry: up to 20 permanent physical bodies; each saved ore entry restores exactly one body and tier on start, with no reward on restore. Temporary inlet crowding disables purchase before charging. The v0.8 ore diameter is 13.6 design pixels (up from 11.2); wide receiver, staggered restore slots when crowded, gentle dispersal forces, grounded squash and physical rebound are trial tuning values, not final balance. v0.9 thickens the ram (16→24), extends the frame (184→224) and translates the existing short infeed and bed together by 40 design pixels. Recovery precedes a bounded physical hop and rolling motion, scaled by speed and density; one short chamber recoil and a local merge flash add clarity. No ore is recycled or additionally credited by release. v0.10 trial increases the actual ore diameter from 13.6 to 20, widens the guarded entry and uses ten restoration slots per row. Contact starts a brief progressive squash down to 28% height, then recovery and a much higher bounded physical rebound with temporary gravity scaling. The original short belt, inventory cap, payouts and save rules remain. Round the interface controls and factory viewport without changing English labels or functionality.

Three CASH upgrade categories remain ADD ORE, MERGE ORE and PRESS SPEED. **Confirmed first paid ADD ORE price: $15 after the one free starter.** v0.11 provisional costs: ADD ORE grows ×1.22 for the first 12 paid purchases, then uses a softened polynomial tail to keep hundreds of later purchases reachable; MERGE starts at $30 (×2.75 per tier), PRESS SPEED at $120 (×1.7 per grade). Tier values, stage targets, speed timings, capacity and save schema are unchanged. Remaining cost curves, tier/capacity tuning, press/transport parameters and full merge animation remain provisional. Earlier design includes a free upgrade offer via rewarded ad when CASH is insufficient; exact eligibility, frequency and UI are TBD.

## 3. Stages and production economy
- Confirmed: stage-based game; STAGE 1 target $15K cumulative earned income; STAGE 2 target $200K; initial scope STAGE 1–1K. Scope of the cumulative counter is noted below.
- Baseline formula: target(1)=15000; target(2)=200000; for n>=3, target(n)=round(200000 * 1.01^(n-2)), rounding only the final value. Equivalent unrounded growth is 1% per stage.
- Reference checkpoints: stage 3 $202K, 100 ~$530.3K, 500 ~$28.38M, 1K ~$4.11B. Actual progression speed must be simulated; the 1-to-2 jump and subsequent 1% increments may need tuning.
- Track earned income separately from spendable CASH, so purchases do not subtract stage-earned progress.
- **Interpretation requiring confirmation:** stage-specific earned total resets on entry to next stage (rather than a cumulative lifetime counter); starting balance, ore/upgrade reset or carry-over, overflow handling and stage transition UI are TBD. The conversation used “stage-based” and “cumulative income” without resolving these details fully.
- PICKAXE is a stage-clear reward; quantity/formula TBD. Never pay the same clear twice; store completed transition atomically.
- Clear STAGE 1 unlocks SHOP and EVOLUTION. HOME is centered in the bottom navigation; proposed order SHOP / HOME / EVOLUTION. Before unlock only available features can be accessed.
- STAGE 1K completion/endgame behavior and later expansion TBD.
- All displayed large numbers (CASH, prices, counters, levels, stages, currencies, etc.) use abbreviated notation: 1K=1000, 1M=1000000, 1B=1000000000, 1T=1000000000000. Small numbers display normally. Formatting baseline: up to 2 decimals, strip trailing zeroes; suffix promotion at rounding boundaries; precise stored values, no precision loss from display.

## 4. Currencies (confirmed)
| Currency | Uses | Supply |
|---|---|---|
| CASH | Ore and production improvements | Repeated physical press-contact payouts, applicable ad bonuses |
| PICKAXE | Evolution tree nodes | Stage clear |
| KEY | Gacha (25 per single pull) | Gameplay and paid packs; non-paid acquisition rules TBD |

No direct CASH or PICKAXE rewards from gacha. No offline income. No ticking production while the application is closed or paused/inactive.

## 5. Evolution (confirmed direction)
- Branching node tree using PICKAXE, unlocked after STAGE 1.
- Permanent bonuses such as increased income (+5% example).
- Present prerequisites visually and prevent buying locked nodes or overspending.
- Full node list, paths, costs, bonus stacking and levels TBD.

## 6. Gacha and equipment
- One shared pool of ORE, PRESS and CONVEYOR equipment; exactly one equipped item per category (three slots).
- These are separate from the normal production ore/merge tiers. Equipment changes appearance and gives individual abilities. No extra payout currencies, temporary consumables or other item categories in the pool.
- Single pull: 25 KEY. Ten-pull baseline: 250 KEY with ten independent draws.
- No pity/guaranteed rarity, encyclopedia or achievements.
- Baseline rarity probabilities: COMMON 50%, RARE 30%, EPIC 15%, LEGENDARY 4%, MYTHIC 1%. Category probability 1/3 each; uniform within category/rarity. 48 items total, including exactly 3 MYTHIC per category (9 total). See [catalog](GACHA_CATALOG.md).
- Duplicate baseline: auto level up by one; max Lv.5; each higher level improves its own ability. Count-limited bonuses increase by 3 activations per level as baseline. Exact non-count scaling, activation/cooldown and max-level duplicate outcome TBD. Equipment cannot be sold.
- Confirm ownership before equipping, atomically deduct keys and record rewards; save before revealing results. No duplicate purchase/reward if callbacks retry.
- Display exact individual-item probability before any premium-currency purchase/draw; explain that no pity exists. Probability per item = rarity percentage / (3 * count per category for that rarity). Do not hide exact odds through misleading rounding.
- Gacha and equipment inventory UI are not a separate collection encyclopedia.

## 7. Advertising design
### 7.1 Owner-approved experience
- Optional upper-right bonus icon, periodically/randomly available; offers either 2x income or 2x press speed; only one offer at a time. After opt-in and verified ad reward, apply for a limited time. Frequency/duration TBD.
- Optional rewarded free-upgrade offer when insufficient CASH; details TBD.
- BREAK TIME: after 10 minutes (600 seconds) of actual active play, show “TIME FOR A BREAK!” and countdown 3 → 2 → 1, then automatically display an ad (no WATCH AD button). Small CASH bonus after successful ad completion. Amount scales with stage, formula TBD.
- Preserve active-play timer and pending break in local save. Never count background/offline, loading, ad playback or time with simulation paused.
- If app is terminated before break ad completion, save pending state. After restart and successful loading, allow up to 10 active-play seconds before showing BREAK TIME and countdown again. That grace is one cumulative allowance per pending break, not replenished by restarting. Reset 600-second interval only after resolving break.
- Never block device controls, trap player indefinitely, duplicate reward, or treat an SDK failure/cancellation as a completed rewarded ad.
 
### 7.2 Production release gate (important)
The automatic interruption above is a requested concept, **not cleared for production**. Google Play restricts unexpected full-screen ads and full-screen ads that cannot be dismissed within its required period; rewarded ads require explicit opt-in. A countdown alone is not a guarantee of compliance. Before selecting actual placements:
- Use a test service/mock for the concept. Only run real interstitials at acceptable natural breaks, with the SDK's required close control, and only use rewarded formats with explicit opt-in.
- If the requested mid-play automatic placement/reward or restart recovery is incompatible, obtain the owner's approval of a compliant alternate experience before shipping. Do not attempt to bypass SDK close/consent controls or penalize dismissal.
- Fail gracefully if ads unavailable. No forced ad on splash/loading; avoid repeat ad loops after failures. Handle age/region, privacy consent and required disclosures.
- Sources for store review (checked 2026-12-18): [Google Play Ads](https://support.google.com/googleplay/android-developer/answer/9857753), [Apple App Review Guidelines](https://developer.apple.com/app-store/review/guidelines/). Re-check actual vendor and store terms before integrating.

## 8. In-app purchases (confirmed scope)
Only three paid product types:
1. KEY packs — consumable, quantity/prices TBD.
2. REMOVE ADS — permanent, buy-once; disables automatic break ads. Prior design also mentioned ad-free optional upgrade/boosts, but whether these rewards can still be claimed and at what rate is TBD. Label the exact entitlement truthfully before sale.
3. VIP PASS — permanent, buy-once, +20% production CASH income; VIP mark and special cosmetics as working design (details TBD). VIP and REMOVE ADS are separate; VIP alone does not remove ads.

No other premium packs or subscriptions. Prices and native product IDs TBD. Use store billing, validate transactions and entitlement state; idempotent grants. Purchased KEY must not expire; paid permanent entitlements must restore via platform mechanisms where supported. Restore Purchases is not a general game-data migration or recovery of spent KEY. No external payment mechanism in the app.

## 9. Saving and connectivity
- Local device save; autosave. No account registration, cloud migration/transfer or user-facing cross-device game-data import.
- Offline launch: cannot enter gameplay from loading screen if offline. Display English connection/error status and retry safely rather than spin forever. Exact network probe/service and mid-session disconnect behavior TBD.
- While app closed: zero offline revenue and stage progress.
- Save important transactions (cash/key/pickaxe changes, merges, stage claims, item levels, equipped IDs, tutorial flags, settings, ad countdown/grace, permanent purchase state) atomically. Use stable schema versions and recover from interrupted writes without duplicating rewards.
- Local save cannot guarantee resistance to file editing or app-data deletion; do not claim tamper-proof anti-cheat. Paid non-consumables restore independently through store; clearly disclose loss risk for local game progress.

## 10. Screens / UX
- App loading screen; first-run tutorial; HOME factory; SHOP (including gacha and equipment access); EVOLUTION; SETTINGS overlay.
- Portrait safe-area aware layout, coherent original pixel art, prominent production and purchase controls, centered HOME tab. Avoid unnecessary menus or decorative text.
- Settings exactly: SOUND (music/SFX master On/Off), VIBRATION (On/Off), SUPPORT, PRIVACY POLICY, RESTORE PURCHASES, RESUME (close settings and return).
- Support and privacy destinations, asset pipeline, sound/haptic detail and complete tutorial text TBD.
- No encyclopedia, achievement screen, pity, offline rewards or data-transfer menu.

## 11. Unresolved design / tuning checklist
- Ore count, merge algorithm and tiers; costs and growth curves for 3 upgrade categories; press/conveyor simulation; starting CASH.
- Stage reward quantities, stage transition reset/carry-over and effective difficulty; post-1K behavior.
- Evolution tree data; free KEY sources; exact gacha effect triggers, max-level duplicates, other level scaling.
- Optional ad effect durations and frequency, break reward formula, REMOVE ADS behavior for optional rewards.
- Product prices/IDs, VIP cosmetic details, official support/privacy addresses, art/audio.
- Exact Unity 6 editor patch, package selection, ad provider, store integration, connection service, save schema and test device coverage.
- Trademark/title collision check, store review, disclosures, privacy and age-rating classification prior to release.

See [development plan](DEVELOPMENT_PLAN.md) for implementation gates. Do not interpret this document as a completed game.
