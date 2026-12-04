# Dungeon Merchant skill presentation

Unity uses the exported PNG/JSON assets and `SkillPresentationCatalog`; Node and the upstream repository are authoring dependencies only. Runtime combat definitions and saves remain in their existing formats.

## Rebuild assets

1. Clone `https://github.com/patch-gg/pixelfx.git` beside this project and check out `5294518ce7c72e48b6100a744596e0acf57f2826`.
2. Run `node Tools/PixelFX/export.mjs ../pixelfx --gif` from the project root. Requires Node 18+; GIF previews additionally use ffmpeg.
3. In Unity, run **Dungeon Merchant → Skills → Rebuild Presentation Catalog**, then **Validate Presentation**.
4. Run `node Tools/PixelFX/verify.mjs` to check generated sheet bounds and endings.

`manifest.json` records palettes, source effects, seeds, timing, scale and remixes. `PixelFxImporter` converts top-left frame rectangles/pivots to Unity coordinates and derives stable sprite IDs from asset path and frame index. Reimporting does not intentionally regenerate references.

## Combat behavior

Ground targeting is enabled for `soul_vortex`, `bow_soul_rain` and `flame_nova`. Press the slot key or click its HUD button, move the circular marker, left-click to confirm, or right-click/Escape to cancel. The cast center is locked on confirmation; costs, cooldown and quest credit begin then. The marker checks the 6.5-unit cast range, actual floor tiles and solid line-of-sight blockers, ignoring triggers, the caster and damageable actors. Escape is consumed before menu hotkeys, and confirmation clicks cannot start normal attacks. Opening menus, losing focus, pause, hurt, death and disable cancel an unconfirmed selection. The same HUD/API handles both scenes and both input backends.

Soul Vortex damages at the selected point and its returns still heal the caster. Rain retains the original artwork and landing/wave schedule. Nova's existing radial projectiles originate at the selected center; the circle marks the burst footprint, not a limit on projectile travel. Its center flash reuses the fire explosion sheet. `SkillGroundTargetingValidation` runs focused Play-mode checks in the disposable sample scene; `SkillGroundTargetingReview.Capture` writes scene previews without entering Play mode or touching saves.

Soul Vortex (`soul_vortex`, Tinh Hồn Trận) uses the deterministic `soul-ground` recipe in `soul-remix.mjs`: a symmetric floor ring with transparent center, a single contraction and eight inward motes over 1.1 seconds. Its full boundary scales to the unchanged area radius; the bright core occupies about 55% of the diameter. `soul_impact` flashes once per damaged target and `soul_wisp` returns to the caster over 0.45 seconds using the cosmetic pool, with no collider or healing callback. Damage and healing remain immediate at release frame 4. The ground stays at its cast position while returns follow the owner; pause and owner cleanup apply to both. The review uses the previous disk snapshot from `Library/SkillVfxBaseline/SoulVortexDisk` when available and illustrates three cosmetic returns.

The testing asset also enables zero mana/stamina costs for every skill/spell. Toggle **Dungeon Merchant → Skills → Testing → Disable Skill Resource Costs** to restore original costs. Casting checks, consumption and UI descriptions all use the effective costs; spell definitions and learning/upgrade prices remain unchanged.

For development, `Assets/Game/Resources/SkillTestingSettings.asset` enables zero cooldowns for all skills/spells in both the Editor and player builds. Toggle **Dungeon Merchant → Skills → Testing → Disable Skill Cooldowns** to restore the original values without editing combat definitions. The skill HUD and cooldown descriptions use the same override; active animations and resource costs still apply.

Fireball uses `SkillCastFire.shader` only during its cast animation to map the baked blue/violet hand glow to fire colors without modifying the shared character sheet. Its launch height is -0.08 world units from the character pivot (hand level at the current 2x character scale). `fire_explosion` replaces the hit spark and also plays at natural expiry; it is cosmetic and adds no area damage. Regenerate that asset with `node Tools/PixelFX/export.mjs ../pixelfx --only=fire_explosion --gif`; `sourceDuration` samples the opening 1.2 seconds of the upstream blast into a compact 0.65-second clip.

`sword_soul_wave`, `wind_haste`, `bow_soul_rain` and `bow_pierce` retain their original VFX by request. Their profiles set `useOriginalVfx`; the caster selects the original playback paths while retaining corrected release timing, buff lifetime, rain landing damage and cleanup. Catalog rebuilds preserve this choice. Original sprite scale, tint, rain-arrow orientation and impact artwork remain intact.

`PlayerSkillBarUI` delegates to `PlayerSkillCaster`. Accepted casts pay resources, start cooldown and record the quest once; their direction, target, damage, level and healing are captured before animation. Magic releases at frame 4, physical releases at frame 4, and soul wave at frame 6. Movement skills and whirlwind keep their existing immediate start and durations. Hurt may interrupt magic; physical attacks retain their existing interruption policy.

`sword_dash` (Lưu Ảnh Đột Kích) and `bow_backstep` (Ảnh Bộ Hồi Tiễn) are innate weapon actions: right click uses the action for the currently equipped sword or bow. They do not appear in the learn/equip lists; the HUD shows the current action and its cooldown. New saves start each action at level 1, while levels from older saves remain usable. Their existing animation and VFX profiles remain part of the 16-profile catalog.

`SkillVfxLibrary` supports legacy resource paths and data clips, reuses cosmetic objects, and bounds the inactive pool to 128 objects. Projectile visuals use a child transform so visual scale cannot change collision. Decorative rain arrows disable collision/physics; the wave scheduler applies damage at landing, exactly once per wave. The player remains the owner of visual effects and pending rain tasks.

Aura lifetime is tied to the corresponding timed buff. Refresh uses a pool lease ID to avoid refreshing an unrelated reused object. Settings exposes a persistent screen-shake switch; the camera removes each previous shake offset before following and adds a bounded new offset afterward. No global hit-stop is used.

## Review and validation

Open `Artifacts/SkillVfx/index.html` for 14 learnable-skill and 2 default-weapon-action animated comparisons. These are controlled sprite/VFX previews, not recordings of AI combat. The gallery slows projectile travel for inspection. Runtime test evidence is separate in `playmode-validation.txt` and `performance.txt`.

To rerun runtime validation, open the sample `SkillVfxValidation` scene, enter Play mode, and add `SkillVfxValidationRunner` to an empty object. It creates disposable fixtures without save agents, checks all 16 skills at levels 1/3/5 and simulated 30/60/120 FPS, then compares a former allocate/play/destroy cosmetic path against pooled upgraded visuals in the same scene. It restores time and quality settings when finished or destroyed. The sample scene is excluded from builds. The Crypt scene now instantiates the existing dungeon overlay and skill HUD prefabs because the original scene had neither; this makes the Q/E/R/T UI and Settings available there.

`SkillVfxReview.Capture(spellId)` writes before/after PNG sequences outside Assets. After capturing all IDs, run `node Tools/PixelFX/encode-reviews.mjs` to assemble GIFs and the gallery.

Review correction: the original `.meta` files contain stale unpadded names in `internalIDToNameTable`; the actual imported sprite rectangles already use zero-padded names. The numeric sorter hardens compatibility with unpadded sources; the review did not establish an existing ordering defect in those imported sheets.

Licenses and upstream notices are retained under `ThirdParty/PixelFX`. Patch gallery fonts are not included.
