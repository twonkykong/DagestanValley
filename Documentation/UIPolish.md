# UI polish — screenshot follow-up
- Fix light coin text on light HUD and remove the previous hard-coded cream/gold text overrides. Resolve TMP foreground from the nearest known surface sprite or panel tint; preserve dark status colors on light panels. Explicitly enable the TMP outline keyword when the preset has a nonzero outline width.
- New original transparent 900x350 title sprite (golden dimensional Balsamiq lettering, mountain emblem, foliage accents). The sprite is committed as a PNG, not a TMP render at runtime. Both new and existing MainMenu scenes replace the old separate emblem and text title.
- Settings sliders share an identical masked capsule track and fill domain; green fill is rectangular and clipped to the actual capsule. Independent thin rim sits above both colors. Handle and track use matching travel bounds, and the original Slider references and events are retained during migration.
- Apply with existing Art option 3, which retains the world and updates the HUD and MainMenu. Option 2 also uses these changes.
- Source/PNG inspection only. Unity compilation, rendered contrast and slider endpoint visuals still require local verification.
