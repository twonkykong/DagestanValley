# Mountain Yard — art authoring pass
## Current commit
Editor-only CC0 pack downloader and scene authoring tools, plus custom landscape/architecture mesh source. No ZIP or third-party binary has been downloaded into this GitHub commit: the remote environment could not resolve the archive host. Unity compilation and screenshots have not been verified. This is not a finished visual pass.

## Local instructions (Unity 2022.3.62f3)
1. Pull main. Open the project and wait for compilation.
2. Menu **Dagestan Valley → Art → 1. Download CC0 models and build Mountain Yard**. The first run may transfer about 300 MB of free archives. Archive cache is under Library/DagestanArtCache; repeat runs reuse downloaded ZIPs. No third-party scripts or Unity packages are executed.
3. The tool extracts supported models and textures under Assets/ThirdParty, refreshes the AssetDatabase, opens FarmWorld and saves ordinary scene objects, URP materials and generated mesh assets. It does not create any scene objects at runtime. It does not touch the campaign/economy scripts.
4. Review the Game view and test the original Q01–Q05 loop. If the editor reports a missing resource or incorrect material, read Documentation/LocalArtImportReport.txt and LocalArtBuildReport.txt.
5. For rebuilding without network, choose **2. Build Mountain Yard from local assets**. The builder is designed for the current two-plot vertical slice only. Do not run after expanding the gameplay scene without revising the builder.
6. Commit Assets and ProjectSettings (including .meta) after checking results. Do not commit the Library archive cache. Do not upload unlicensed extra resources.

## Sources (all CC0 per linked source)
- Quaternius Medieval Village MegaKit Standard: https://opengameart.org/content/medieval-village-megakit
- Quaternius Stylized Nature MegaKit Standard: https://opengameart.org/content/stylized-nature-megakit
- Quaternius LowPoly Crops Pack: https://opengameart.org/content/lowpoly-crops-pack
- Quaternius LowPoly Animated Farm Animal Pack: https://opengameart.org/content/lowpoly-animated-farm-animal-pack
- CDmir / TinyWorlds Chicken (animated): https://opengameart.org/content/chicken-animated
- Quaternius Fantasy Props MegaKit Standard: https://opengameart.org/content/fantasy-props-megakit
CC0: https://creativecommons.org/publicdomain/zero/1.0/

## Known limitations
The download sources and stated licenses were checked, but archive formats, model names, textures, rig and animation clip compatibility were not verified. The chicken pack may contain only a Blender file or a non-Unity animation format. If the appropriate model cannot be imported, the tool retains the original visual and reports the failure; it does not pretend a model is present. If Idle/Walk clips cannot be bound, decorative movement is disabled to avoid sliding. The current courtyard layout is an initial art pass; house and mountains are authored mesh geometry, not an approved recreation of the reference. Imported architecture modules are downloaded for subsequent visual integration; the current main house uses authored masonry. Grove, Terraces, sheep/cow prefab setup, foliage material tuning, UI redesign, sound and complete campaign still remain. A Unity screenshot and hands-on playtest are required before approving visual fidelity.
