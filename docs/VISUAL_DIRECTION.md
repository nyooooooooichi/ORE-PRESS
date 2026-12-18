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
- Keep the production scene as the main visual focus. The v0.4 preview retains this atlas, with a shorter infeed, wider open gap, aligned guide/receiver, separated collection tray and kinematic press. Ore motion is real 2D physics until post-press transfer; ores remain whole and impact sparks/audio follow squash contact.
- No changes to purchase, merge, stage or save balance in this visual pass.

## Responsive layout

- Portrait: use the entire safe area, three compact upgrades side by side at the bottom, centered HOME, large factory viewport occupying about 66% of the standard 540×960 layout height (actual percentage varies by aspect ratio).
- Tall phones: the machine room expands vertically instead of leaving a fixed 9:16 black border.
- Wide preview: use full safe area, broad factory on left and vertical upgrades on right. This is for editor preview/development, not a decision to ship a PC game.
- No manual Unity scene placement is needed.

## Design-only previews

These are independently rendered **v0.2 layout mockups**, not screenshots of a running Unity build. Sample numbers illustrate the arrangement; the later manual feed, separated receiver and collection tray are not shown.

![Portrait layout mockup](visual_preview_portrait.png)
![Wide layout mockup](visual_preview_wide.png)

Unity Editor compilation and device rendering still require actual runtime verification.
