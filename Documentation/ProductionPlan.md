# Dagestan Valley — visual production pass
Source: GDD v2.0, pp. 1, 3, 8, 9; the 22-screen catalog. Hero target is the illustrated courtyard, not a literal rendered screenshot. Preserve 25×25m yard, two starting plots, purchase gates, 35–45° orthographic camera, no new game systems.
 
| Gate | Implementation | Acceptance |
|---|---|---|
| P0 Audit | Remote FarmWorld is still the greybox. Preserve root IDs and save progression; never overwrite user's local generated scene with old YAML. | Local scene committed after build |
| P1 Composition | Reposition two yard plots, pen, well; wider house, foreground boundary, branching paving and lower 36° orthographic view | No clipping, readable objects |
| P2 Valley | Continuous indexed terrain, raised near/middle/far ridges, fog, river, slope trees | Mountains visible in default and allowed camera views |
| P3 Dressing | Board, pottery, flowers, hay, pergola, rug, distinct cow/sheep shelter and fixed purchase sites | All props grounded, no visual purchase cheats |
| P4 Render | Revised palette, ambient, sun, ACES, gentle bloom, fog, lighter ground textures, existing SSAO | Verify screenshot and actual HDR/Volume |
| P5 Sprite QA | All 25 icon PNGs directly cleaned/recentered in Git; six panel surfaces unchanged | Decoded and round-trip checked indexed PNG pixels; visual review still required |
| P6 UX | Framed navigation, safe captions, 1920x1080 canvas, compact pause/menu/confirmation panels | No clipped captions, mouse/touch interaction |
| P7 Performance | Shared terrain vertices and no duplicate imported/fallback tree pass | Profile PC and phone |
| P8 Release | Compile, playtest, inspect 3 screenshots and the 22 UI screens, save scene, commit Assets/ProjectSettings | Not passed until tested in Unity |

## Apply
Pull main, back up your local work, then use the existing Dagestan Valley > Art > 2. Build Mountain Yard from local assets. No new editor menu. All 25 corrected icon PNGs are committed; no local image processing step. If source models are missing, use option 1 first. The tool saves normal Unity objects/materials/meshes/Canvas. Commit generated Assets and ProjectSettings (with .meta) once; exclude Library/Temp/Logs. Afterwards edits can target the actual saved scene.
 
## Known blockers
Remote scene still contains first greybox, not the user's saved world; binary models not uploaded. No Unity runtime available here. The result is a substantial visual production source pass, not a tested final build or certified identical recreation. Cow/sheep still depend on successful external model imports; existing authored hen fallback remains. Some locked buildings are intentionally absent in early-game screenshots. All 22 screens and mobile performance still require acceptance. No claim of AAA quality until actual Game view review.

## Sprite QA
25 individual 192×192 indexed PNGs decoded, disconnected outer fragments removed, centered with at least 10px transparent margin when possible, encoded with valid PNG chunks and decoded again to check exact pixel round-trip. Sprite GUIDs and six nine-slice surfaces are unchanged. Wheat removed 994 opaque fragment pixels; Carrot 380. This is pixel QA, not an artistic redraw or manual approval of every icon.
