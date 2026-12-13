# V5 visual regression repair
Source: GDD v2.0, pp. 9 and 13, and actual user screenshot after fef0e43.
 
- Replaced terrain material-index mesh with one continuous indexed grid and one painted 1024px albedo per zone. The yard is level and explicitly green. New asset folder prevents stale native buffers from the old terrain. Other mesh updates now explicitly clear/rebuild vertex and index buffers instead of CopySerialized.
- Mountains are shaped relative to the orthographic projection and the ravine, with smooth color transitions instead of arbitrary blue patches. Exact triangle-height sampling is used for distant aul foundations, slope trees, meadow tufts and river. The aul is one lightweight mesh with seven distinct masonry silhouettes, each supported by a buried plinth.
- Closer camera, smooth crown normals, denser wheat and grass, furrows and roof trim. Purchase/progression rules unchanged.
- Pause window follows screen 04: compact, no filler body, one green action, two neutral actions. Dynamic Cyrillic font asset attempts to include Russian alphabet and ё; warns if source font unavailable.
- The existing art option 2 saves normal scene objects and validates finite terrain, 483 level yard samples and one ground submesh before saving. No new editor menu or runtime generation.
 
## Verification
Source-only changes. No Unity execution or actual rendered screenshot available here. The exact visual result and cause of the old blue patches cannot be conclusively verified without the local scene. This replaces the suspected failure path rather than asserting it was the only cause. External animal model binaries and user's generated scene remain absent from GitHub; 22-screen full visual acceptance and PC/mobile profiling are not complete.
 
Apply: pull main; run existing Dagestan Valley > Art > 2. Build Mountain Yard from local assets. Commit the saved scene and generated V5 mesh/material/font assets, including .meta files. Check Documentation/LocalArtBuildReport.txt and Unity Console. Do not delete the previous generated folders until scene and references are validated.

## UI source changes after second reference review
Shop categories (buildings, animals, upgrades) use existing shop definitions; the upgrades tab directs players to the selected plot, rather than buying globally. Journal now displays three separate scene-authored rows with live quest text, progress and orders. No invented optional quests. The existing card grids and other screens remain subject to visual acceptance.

The build checks 132 yard locations with temporary MeshCollider.Raycast, logs 15 viewport probes for distant terrain, and attempts a 1600×900 editor camera render in Documentation/ArtPreviewV5.png. The collider is removed before the scene is saved. The capture is optional and its success is recorded in LocalArtBuildReport.txt. These checks execute locally, not here.
