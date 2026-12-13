# Reference art pass
The three actual PNG assets in Assets/UI/ReferenceIcons are cut from the user-supplied GDD cover illustration (clipboard, shop, map), with transparency, for this diploma project. Modal UI follows the reference: dark brown header, cream body and dimmed background.

Terrain uses a continuous authoring mesh across the allowed camera volume in all three zones. Distant aul houses use foundations sampled from the terrain, not arbitrary heights. Courtyard adds timber porch, bench, vines, geometric carpet, flowers and well roof. Lighting and camera framing are revised. Chicken import is preferred; if unavailable an original anatomical feather/profile mesh with articulated leg and head animation clips replaces the primitive. Cow and sheep still require imported models, and missing ones are reported rather than displaying chickens.

Apply in Unity 2022.3.62f3: Pull main, then Dagestan Valley → Art → 2. Build Mountain Yard from local assets. Use option 1 if packs are missing. This editor operation saves ordinary scene and asset files. Commit generated .unity, .asset, .anim, .controller, materials and .meta files after validation. The repository does not yet contain the locally generated scene and external model binaries.

Not tested: Unity compilation, rendering, animation and target device performance. Internet access to binary archives is unavailable here. No claim of identical visual quality. Full reference art, genuine cow/sheep imports, all icons and further polishing remain.
