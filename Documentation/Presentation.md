# Presentation update — Dagestan Valley

31 original PNG assets are versioned in Assets/UI/ValleySkin (25 illustrated icons generated for this project, six original nine-slice surfaces). They replace the previous screenshot crops. All are individual Unity Sprite assets with stable metadata. The previous ReferenceIcons folder is retained only for old scene references; new Canvas uses ValleySkin.

UI: illustrated navigation, pause/close (no unsupported Unicode), coin, 4x2 resource inventory, six shop purchase cards with prices and availability, three map cards, two order cards with real item quantities, detail artwork and progress, illustrated Match-3 tiles, settings/menu/credits. Text and interactive widgets remain independent scene objects. Settings values for music and SFX are persisted; actual separate audio mixer/audio content is not implemented yet.

Graphics: Linear color space, HDR camera, postprocessing mask/trigger explicitly wired, ACES, color grading, white balance, bloom, vignette, 4096 main shadow map, four cascades, surface textures, optional URP SSAO (reflection fallback; actual visual result and performance unverified). Quality override uses the existing pipeline in all quality levels; tune mobile tiers after testing.

## Apply once, preserving local world
Pull main and let Unity import the new sprites. Stop Play mode. Dagestan Valley > Art > 3. Apply final UI and lighting (keep existing world). This replaces only Canvas presentation and modifies render settings; it does not rebuild terrain, animals, buildings or gameplay roots. It saves the actual scene and assets. On a fresh checkout build the three-zone scene with option 2 first. Option 2 now also invokes the premium skin.

The current locally generated FarmWorld, imported CC0 models and render settings have never been committed by the user. Therefore the remote FarmWorld is still the earlier vertical slice. Commit the generated scene, Assets (including .meta) and ProjectSettings from the local checkout once, excluding Library and cache. Future edits can then directly target the actual saved scene, without recurring editor authoring commands. No runtime scene or Canvas construction was added.

## Acceptance gaps
This commit has not been compiled or rendered in Unity here. The exact visual fidelity, imported animal models, mountain art, complete 22-screen catalog, separate MainMenu scene, dialogues, daily reward, audio, mobile quality tiers and final testing remain incomplete. The new map uses representative artwork, not captured location thumbnails. Verify on the user's actual scene before calling this final.
