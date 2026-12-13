# Valley expansion — art and campaign iteration

## Build
Pull main in Unity 2022.3.62f3. With the game stopped, run **Dagestan Valley → Art → 1. Download CC0 models and build Mountain Yard** if model archives were not downloaded successfully, otherwise **2. Build Mountain Yard from local assets**. The second command now also builds Grove and Terraces, serialized Canvas panels, camera bindings and campaign links. It writes the resulting scene and mesh/material/volume assets to disk. No runtime scene or Canvas construction. Existing saves are migrated by counting delivered story order IDs.

The repository cannot read locally generated scenes and assets until the user commits them. The updated source code is versioned; the assembled result must be generated once in the user's Unity and committed with all .meta files. Do not overwrite local edits; the command asks to save open scenes first. Back up or commit the existing scene before running.

## Changes
- Closer orthographic camera, darker and less varied ground palette, warmer neutral lighting, URP neutral tonemapping/color adjustments/subtle vignette.
- Native mesh foliage, authored branched trees if licensed model not found, distant stone aul houses, more environmental detail.
- Three zones, 2+3+3 plots, stage visuals for all cultures, model lookup for sheep/cow, workshop, bridge, festival decor.
- New smaller cream/wood HUD, modal plot/animal/shop/map/order/stock/quest panels, pause/new game/final and both mini-games.
- Q01–Q16 progression, two order slots, eleven story order templates, repeatable orders, wood renewal, workshop, purchases and final supply.
- Keyboard and mouse pan/zoom plus mobile touch pan/pinch.

## Explicitly not verified / incomplete
No Unity Editor or access to local generated files here. No compilation, screenshots, target builds or playtest in this environment. The assets are only downloaded by the local installer and their names/rigs are not verified; if a model is missing the build logs it (cow/sheep may be invisible). The river, new zones, authored architecture and procedural vegetation are initial art, not final approved art. UI icons, separate main menu/settings/audio, cinematic/dialogues, full animal animation tuning and precise visual matching remain. GDD does not specify story order templates/rewards 2–11 or the finale reward; these are provisional documented balance choices. Q14 requires 11 total and 11 story orders so all required story orders are seen. Check the acceptance matrix, do not claim a complete game or 45–75 minutes until tested.

Sources and licenses remain in AssetLicenses.md. LocalArtImportReport.txt and LocalArtBuildReport.txt are important: if foliage and animal model paths cannot be matched, send these reports rather than assuming downloads succeeded.
