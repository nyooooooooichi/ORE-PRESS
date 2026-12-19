# ORE PRESS — visual direction v0.2

Owner feedback: both the viewport and factory felt too narrow. Expand the area where production is visible, compact the control layout, and use a cohesive original pixel-art visual style.

## Reference research (for principles only)

- [Mindustry](https://store.steampowered.com/app/1127400/Mindustry/) — recognizable industrial machinery and conveyor routes, readable block silhouettes.
- [Dome Keeper](https://store.steampowered.com/app/1637320/Dome_Keeper/) — dark mining environment, bright mineral accents, strong visual focus on activity.
- [Wall World](https://store.steampowered.com/app/2187290/Wall_World/) — contrast between heavy machinery and atmospheric mining environments.
- [Forager](https://store.steampowered.com/app/751780/Forager/) — clear resource icons and an easy-to-scan resource-management interface.

References were used for general visual principles only. No source game screenshots, UI layouts, text, sprites, characters, or levels were copied or included in project art.

## Original art system

- Dark navy steel, amber industrial paint, turquoise status lights and distinct ore colors.
- Custom 512×512 pixel atlas: workshop background, press frame, ram, hopper, conveyor, ten ore sprites, six interface icons.
- Hand-authored pixel geometry generated with `Tools/generate_preview_atlas.py`, from scratch, without external art. The compiled PNG bytes live in Unity Resources and load through point sampling without import compression.
- Keep the production scene as the main visual focus. The v0.5 preview retains this atlas with smaller permanent ores, short guarded infeed, broad receiving bed and kinematic press. No separated collection tray. Contact drives a brief visual squash, metallic impact, coin chime, and physical rebound.
- No changes to purchase, merge, stage or save balance in this visual pass.

## Responsive layout

- Portrait: use the entire safe area, three compact upgrades side by side at the bottom, centered HOME, large factory viewport occupying about 66% of the standard 540×960 layout height (actual percentage varies by aspect ratio).
- Tall phones: the machine room expands vertically instead of leaving a fixed 9:16 black border.
- Wide preview: use full safe area, broad factory on left and vertical upgrades on right. This is for editor preview/development, not a decision to ship a PC game.
- No manual Unity scene placement is needed.

## Design-only previews

These are independently rendered **v0.2 layout mockups**, not screenshots of a running Unity build. Sample numbers illustrate the arrangement; the later persistent-ore press and main ADD ORE control are not shown.

![Portrait layout mockup](visual_preview_portrait.png)
![Wide layout mockup](visual_preview_wide.png)

Unity Editor compilation and device rendering still require actual runtime verification.

## v0.12 — Forge Steel visual refinement

Owner supplied a Coin Bonus screenshot as a visual reference. Adopt only its general qualities: dimensional pixel controls, bold legible text, a cohesive industrial environment and high-contrast local payouts. Do not trace its artwork, recreate its chamber or navigation, or reproduce its proprietary UI composition.

- Original dark teal workshop plating, subdued rivets and central light, with no boxed inset behind the playfield. Procedural point-sampled steel rails, bed, walls and amber-trimmed press face are drawn within the existing geometry. The retained original ore, conveyor, support and icon atlas remains in use.
- Original Forge Pixel TrueType lettering is generated from seven-row glyph geometry in `Tools/generate_forge_font.py` (requires Python and fontTools). The resource is checked in; Unity imports it automatically. The fallback remains Unity's legacy built-in font.
- Stepped chamfered nine-slice control skin, larger ore and action icons, independent price plaque within the same ADD ORE hit target, emphasized cash/stage progress, more recognizable navigation. Keep the original single full-width ADD ORE, compact MERGE/PRESS SPEED row and three-tab navigation. This is not a change to feature unlocks or input behavior.
- Same factory bounds, ore sizes, collider positions and payment timing as v0.11. Actual Unity Canvas, font import, device rendering and subjective visual comparison remain pending.

## v0.13 — Loading screen key art

Owner approved original AI-generated portrait hydraulic-forge key art and a separate transparent copper/steel ORE PRESS title logo. Retain both exact PNG sources as Unity TextAssets (`loading_background.bytes`, `loading_logo.bytes`) to preserve alpha and avoid importer compression. The logo is centered in the upper safe area; the lower safe area has only a metal-rimmed amber progress bar during normal startup. The image maintains its aspect ratio, cropping to cover the portrait area, with a centered portrait preview on wide displays. No extra normal-loading text or badges.
