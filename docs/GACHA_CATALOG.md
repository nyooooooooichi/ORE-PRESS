# Gacha item catalog — v0.1

Design baseline from the conversation, not a finalized gameplay balance sheet. Names/effect descriptions below preserve the previously proposed launch set (Lv.1). Some effects are variants of the same mechanic with different strengths; distinct meaningful roles and exact trigger/cooldown rules still require balance validation. Do not claim every literal trigger is implemented.

## Pool / odds

All 3 categories share one pool, each category equally likely within each rarity. There is no pity. Each pull costs 25 KEY; 10 pulls cost 250 KEY (baseline).

| Rarity | Total odds | Each category | All items | Exact odds per item |
|---|---:|---:|---:|---|
| COMMON | 50% | 4 | 12 | 50/12% (approx. 4.166667%) |
| RARE | 30% | 4 | 12 | 30/12% (2.5%) |
| EPIC | 15% | 3 | 9 | 15/9% (approx. 1.666667%) |
| LEGENDARY | 4% | 2 | 6 | 4/6% (approx. 0.666667%) |
| MYTHIC | 1% | 3 | 9 | 1/9% (approx. 0.111111%) |
| Total | 100% | 16 | 48 | |

## ORE

| Item | Rarity | Lv.1 ability |
|---|---|---|
| Copper Ore | COMMON | Income +3% |
| Iron Ore | COMMON | Income +5% |
| Silver Ore | COMMON | 5% chance of +20% additional income |
| Gold Ore | COMMON | Bonus income every 10 presses |
| Ruby Ore | RARE | Income +10% |
| Sapphire Ore | RARE | Critical income chance +5 percentage points |
| Emerald Ore | RARE | Consecutive presses increase income up to +15% |
| Topaz Ore | RARE | 10% chance of double income |
| Diamond Ore | EPIC | Income +20% |
| Amethyst Ore | EPIC | Critical income pays 3x |
| Obsidian Ore | EPIC | Large bonus every 20 presses |
| Celestial Ore | LEGENDARY | Income +35%; bonus chance +10 percentage points |
| Phantom Ore | LEGENDARY | 5% chance to triple the next 5 press incomes |
| Eternal Ore | MYTHIC | Income +50% |
| Cosmic Ore | MYTHIC | 10x income every 10 presses |
| Void Ore | MYTHIC | 20% chance of +100% additional income |

## PRESS

| Item | Rarity | Lv.1 ability |
|---|---|---|
| Basic Press | COMMON | Press speed +3% |
| Steel Press | COMMON | Press speed +5% |
| Heavy Press | COMMON | Bonus income every 5 presses |
| Mini Press | COMMON | Temporary press-speed increase every 10 presses |
| Turbo Press | RARE | Press speed +10% |
| Power Press | RARE | Income per press +8% |
| Double Press | RARE | 10% chance of extra press |
| Rapid Press | RARE | Press speed +30% for 17 presses |
| Quantum Press | EPIC | Press speed +20% |
| Golden Press | EPIC | Income +50% for 17 presses |
| Overload Press | EPIC | After 15 consecutive presses, next 5 at double speed |
| Inferno Press | LEGENDARY | Press speed +35%; income +15% |
| Titan Press | LEGENDARY | Income doubles for 20 presses |
| God Press | MYTHIC | Press speed +50% |
| Infinity Press | MYTHIC | Double press speed and income for 17 presses |
| Singularity Press | MYTHIC | After 50 presses, next income 20x |

## CONVEYOR

| Item | Rarity | Lv.1 ability |
|---|---|---|
| Basic Belt | COMMON | Conveyor speed +3% |
| Steel Belt | COMMON | Conveyor speed +5% |
| Lucky Belt | COMMON | 5% chance of bonus income |
| Energy Belt | COMMON | Every 10 presses, +5% income for next 5 presses |
| Turbo Belt | RARE | Conveyor speed +10% |
| Magnetic Belt | RARE | Income +8% |
| Golden Belt | RARE | Bonus income every 10 presses |
| Speed Belt | RARE | Conveyor speed +25% for 20 presses |
| Hyper Belt | EPIC | Conveyor speed +20% |
| Fortune Belt | EPIC | 10% chance of double income |
| Accelerator Belt | EPIC | Press speed +20% for 30 seconds |
| Lightning Belt | LEGENDARY | Conveyor speed +35%; press speed +10% |
| Royal Belt | LEGENDARY | Income +25%; conveyor speed +15% |
| Phantom Belt | MYTHIC | Conveyor speed +50% |
| Dimension Belt | MYTHIC | Double income and press speed for 30 seconds |
| Galaxy Belt | MYTHIC | 5% chance of 5x income for 10 presses |

## Equipment and leveling

- Equip one ORE, one PRESS, one CONVEYOR. The 3 categories may operate together.
- Duplicate auto-level by 1 until Lv.5 (baseline); count-limited effects add +3 usable presses per level. Other scaling and Lv.5 duplicate behavior still TBD.
- Effects end after their indicated use/duration; subsequent triggering is supported by design, but recurrence conditions and cooldowns must be defined before implementation. Non-count effects have no automatic +3 rule.
- Critical income base rate/multiplier, unspecified bonus amount/duration, consecutive definition, effect proc order, multiplicative vs additive stacking (beyond VIP +20%), recursion prevention and simultaneous-effects caps must be defined and tested.
- No pity, sell, additional reward currencies or item encyclopedia.
- The working title “Gold Ore” here is an equipment ID, not a normal ore tier. Keep those namespaces separate in data.
- Preserve explicit MYTHIC count of 3 per category and confirm exact odds shown to the player before launch.

## Data reference

The machine-readable design catalog is [gacha_catalog.json](gacha_catalog.json). Descriptions are design text, **not executable effects**. Numeric effect parameters and triggers will need a later structured balance schema and simulation; do not parse English strings at runtime.
