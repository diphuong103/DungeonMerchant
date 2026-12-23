# Unity Project Audit Report — DungeonMerchant

**Audit date:** 2026-12-23
**Audit type:** Read-only technical and gameplay audit (Unity MCP + static source and data inspection)
**Branch / HEAD:** `fix/audit-remediation` @ `33f8025`, with 161 uncommitted working-tree entries
**Report location:** project root. `Documentation/` does not exist, and this read-only phase did not create it.

> **How to read the evidence tags**
> - **[RUNTIME]**: I saw it in Play Mode during this working session. That includes the manual playthroughs of Level01_Crypt and level2_v2, the ground-drop pickup tests and the sword-slash tests, all run *before* the read-only audit phase began.
> - **[ARTIFACT]**: a pass/fail record written by the project's own validation runners under `Artifacts/`. I read these files but did not re-run the runners during the audit.
> - **[MCP]**: I inspected a scene or prefab with Unity MCP. Scenes were opened additively and closed without saving.
> - **[CODE]**: a conclusion from reading source or data files. Nothing was run, so the behaviour is **not reproduced**.
>
> No issue below is described as reproduced unless it carries a [RUNTIME] tag.

---

## 1. Executive Summary

DungeonMerchant is a Unity 6.3 LTS 2D top-down action RPG. You play a merchant-adventurer based in an outdoor hub with four seasonal regions. From there you travel through a world map into dungeons. The core loop works end to end: hub → world map → dungeon → boss → victory or defeat → back to hub or map, with saving throughout. It is backed by a large set of systems:

- 8-direction movement with sprint, dodge and jump
- sword combos and a bow
- 16 learnable spells and weapon skills
- a 30-level progression with 7-axis stat allocation
- 84 data-driven items, with crafting, trade and forge enhancement
- 27 quests
- a versioned JSON save with backup recovery
- a settings menu with key rebinding

**Overall health:** Good for a vertical slice, but not yet content-complete.

- All 4 build scenes and 556 prefabs have **0 missing scripts and 0 missing references** [MCP].
- The existing validation runners all report PASS [ARTIFACT].
- **No P0 (crash, data loss or blocked progression) issue was found.**

**Main gaps:**

1. **Content.** Only 2 of the 5 world-map dungeons have scenes. "VỰC MA NHÃN HƯ VÔ", "NGỤC HẮC VIÊM" and "ĐIỆN HUYẾT NGUYỆT" have no scene.
2. **Combat bugs and feel** [CODE]:
   - The antidote item (I043) can never be used.
   - Player knockback is overwritten by velocity-driven movement.
   - Dodge gives no invulnerability.
   - There are no damage numbers, and no level-up VFX or sound.
3. **Consistency:**
   - Player and enemy use different defense formulas.
   - Crypt regulars give 3 XP, while Level 2 regulars give 28–55 XP.
   - Level 2 enemies have no hit/death VFX and no per-enemy health bars.
   - The Level 2 HUD differs from the Crypt and Hub HUD.
4. **Maintainability:**
   - `SteleServicePopupUI.cs` is a 4,516-line god class.
   - 79 scripts are in the global namespace, with no assembly definitions.
   - Several legacy scenes and scripts are outside the build.
   - Gameplay data lives in JSON files rather than ScriptableObjects, unlike the CLAUDE.md convention.
5. **Release hygiene:**
   - `Builds/Release/DungeonMerchant.exe` predates the current changes.
   - There are 161 uncommitted changes.
   - `PROJECT_STATUS.md` is out of date.

**Final tallies** (details in §16, §17 and the closing summary):

- **55 features inspected:**
  - 34 IMPLEMENTED
  - 12 PARTIALLY IMPLEMENTED
  - 4 NOT IMPLEMENTED
  - 3 UNVERIFIED
  - 2 BROKEN
- **Issues:** P0 = 0, P1 = 6, P2 = 14, P3 = 13

---

## 2. Project Information

| Item | Value | Evidence |
|---|---|---|
| Unity version | 6000.3.25f1 (Unity 6.3 LTS) | `ProjectSettings/ProjectVersion.txt` |
| Render pipeline | URP 17.3.0, 2D Renderer (pipeline asset "MapURP") | `Packages/manifest.json`, GraphicsSettings [MCP] |
| Input | Input System 1.20, `activeInputHandler = 1` (new system only) | ProjectSettings [MCP] |
| Scripting backend | Mono, API compatibility .NET Standard 2.0 | PlayerSettings [MCP] |
| Target | StandaloneWindows64 | EditorUserBuildSettings [MCP] |
| Company / product / version | DefaultCompany / DungeonMerchant / 1.0 | PlayerSettings [MCP] |
| Default resolution | 1024×768 | PlayerSettings [MCP] |
| Physics 2D | gravity (0,0); `queriesHitTriggers = true`; fixed timestep 0.02 | Physics2DSettings, TimeManager |
| Transparency sort | Custom Axis (mode 3), axis (0,1,0) → Y-sorting is configured | `ProjectSettings/GraphicsSettings.asset:39-40` |
| Layers | Default, TransparentFX, Ignore Raycast, Water, UI, Path(8), Wall(9), Decor_High(10), Layer 1/2/3 (20–22) | TagManager [MCP] |
| Layer collision ignores (2D) | Layer1↔Layer2, Layer1↔Layer3, Layer2↔Layer3 | Physics2DSettings [MCP] |
| Tags | Built-in only; no custom tags | TagManager [MCP] |
| Sorting layers | Default, Ground, Water, Paths, Layer 1, Actors_YSort, Layer 2, Canopy_Overhead, Layer 3, Decoration, Obstacles, Overhead | TagManager [MCP] |
| Notable packages | URP, 2D (sprite/tilemap/animation/psdimporter/aseprite), Input System, Unity MCP bridge | `Packages/manifest.json` |
| Release build | `Builds/Release/DungeonMerchant.exe`, older than the current working-tree changes | file timestamps |
| Version control | Git; 161 uncommitted entries (94 modified, 2 deleted, 65 untracked) | `git status` |

**Build scenes, in order:**

1. `Assets/Game/Scenes/Gameplay/Intro.unity`
2. `Assets/Game/Scenes/Gameplay/Gameplay.unity` (the Hub)
3. `Assets/Game/Scenes/Gameplay/Level01_Crypt.unity`
4. `Assets/Game/Scenes/Gameplay/level2_v2.unity`

---

## 3. Project Architecture

### 3.1 Folder structure (main areas)

| Path | Content |
|---|---|
| `Assets/Game/Scripts/` | 159 runtime C# files, about 30k lines. Subfolders include Player, Combat, Enemies, Levels, UI, World (FourSeasons), Items, Quests, Save, Audio, Camera, Skills |
| `Assets/Game/Editor/`, `Assets/Editor/` | Scene builders, validators, importers (for example `ItemDatabaseExcelImporter`, `CryptLevelSetup`, `CryptLevelValidation`, `Level2V2MapBuilder`) |
| `Assets/Game/Data/` | ScriptableObject data: `ItemDatabase.asset` plus generated item assets, level definitions |
| `Assets/Game/Resources/` | JSON data: `SpellDefinitions.json`, `PlayerProgression.json`, `QuestDefinitions.json`. Also `GameInput.inputactions` and visual databases |
| `Assets/Game/Prefabs/` | 525 prefabs (enemies by region, FourSeasons world kits, UI) |
| `Assets/Game/Art/` | about 2,454 PNGs, including player animation sheets for each weapon |
| `Assets/Game/Scenes/` | Build scenes plus samples and legacy scenes (see §4) |
| `Artifacts/` | JSON output from the validation runners |
| `Docs/`, `PROJECT_STATUS.md` | Project documentation (partly stale) |

Asset counts under `Assets/Game` [MCP/filesystem]:

| Asset type | Count |
|---|---|
| Prefabs | 525 |
| `.asset` files | 2,249 |
| PNG | 2,454 |
| AnimationClips | 39 |
| AnimatorControllers | 25 |
| Audio files | 21 |
| All `.cs` files in the project | 225 |

### 3.2 Code organisation

- **Namespaces are mixed:**
  - 79 runtime scripts are in the global namespace (for example `PlayerInventory`, `ItemData`, `ItemDatabase`, `PlayerEquipment`, `PlayerQuestLog`, `PlayerSaveAgent`).
  - Some game code sits in the third-party namespace `Cainos.PixelArtTopDown_Basic`. That includes the main player controller `TopDownCharacterController`.
  - Other code uses `FourSeasonsWorld` or `DungeonMerchant.*`.
- **No assembly definitions (`.asmdef`).** All runtime code compiles into Assembly-CSharp, so any script change recompiles everything.
- **Largest files** (maintainability risk):

  | File | Lines |
  |---|---|
  | `UI/SteleServicePopupUI.cs` | 4,516 |
  | `Player/TopDownCharacterController.cs` | 2,204 |
  | `Levels/CryptLevelController.cs` | 825 |
  | `UI/WorldMapScreen.cs` | 801 |
  | `Quests/PlayerQuestLog.cs` | 704 |

- **Player composition:** the player prefab holds the controller, health, a Rigidbody2D and a collider. Several systems are added at runtime with `AddComponent` in `Awake`: PlayerStats, PlayerSaveAgent, PlayerQuestLog, Spellbook, ConsumableUse, SkillCaster, PlayerInventory and PlayerEquipment [CODE]. These dependencies are implicit, so you cannot see or edit them in the Inspector.
- **Decoupling:**
  - C# events are used for stats and inventory: `LevelChanged`, `Died`, inventory change events.
  - UI also discovers objects with `FindGameObjectWithTag` / `FindFirstObjectByType`, in some places inside `Update`.
- **Data:**
  - Items are ScriptableObjects (`ItemDatabase`), imported from Excel.
  - Spells, progression and quests are JSON files in `Resources`. That departs from the CLAUDE.md rule of storing data in ScriptableObjects.
- **Animation:**
  - Player animation is code-driven sprite sequences from `PlayerWeaponVisualDatabase`. The Animator is only a fallback, with no 2D blend trees. That departs from the CLAUDE.md animation convention.
  - Enemies use AnimatorControllers or sprite animation, depending on the region.
- **Persistence:** `PlayerSaveAgent` writes versioned JSON with atomic write and backup (see §10).

---

## 4. Complete Scene Inventory

### 4.1 Build scenes [MCP]

| # | Scene | Size / GOs | Role | Key systems found | Notes |
|---|---|---|---|---|---|
| 0 | `Intro.unity` | 14 GOs | Title / start screen | `IntroScreen` (async-loads Gameplay; any key continues; **N** + confirm starts a new profile) | No EventSystem, no buttons, no settings/quit/credits |
| 1 | `Gameplay.unity` (Hub) | 47 MB, 11,704 GOs | Outdoor hub with 4 seasonal regions | `OutdoorCampController`, 44 `FSForageable`, 11 `SteleInteractable`, 5 `WorldMapNode`, 4 `SeasonalPortalGate`. Main Camera has `CameraFollow` (disabled) and `DungeonCameraController` | Very large scene file; I did not inspect it visually |
| 2 | `Level01_Crypt.unity` | 743 GOs | Dungeon 1, "crypt" | `CryptLevelController`, 5 zones, 7 gates, 14 enemy definitions, final boss Abyss Overlord, darkness/light system, poison pools, `CryptRunUI` | Inactive test roots still in the scene: `Area01_EnemyTest`, `Level01_EnemyOverview` |
| 3 | `level2_v2.unity` | 685 GOs | Dungeon 2, "spider" node | 12 `EnemyBrain`, orc boss + `Level2V2SpecialAttacks`, `Level2V2BossHealthUI`, key + boss gate, 2 chests, healing altar, checkpoint, north exit, `Level2RunResults`, minimap, 11 `Level2HealthPotionDrop` | 2 EventSystems; the one inside `PF_DungeonOverlayUI` is inactive, which is fine |

Missing scripts in all four build scenes: **0**. Missing object references: **0** [MCP].

### 4.2 Non-build scenes (clutter / legacy) [filesystem]

| Scene | Notes |
|---|---|
| `Demo.unity`, `Screen/Game/Asset/Demo1` | Third-party demo |
| `Level01_Crypt_Improved.unity` | Alternate Crypt version, not in build |
| `Samples/` folder: Demo2, MapVisualBenchmark, MapWaterSample, SampleScene, SC Demo, SkillVfxValidation | Samples and validation scenes |
| `SC All Props` | Asset showcase |
| `Settings/URP2DSceneTemplate` | Template |

None of these are in the build. They add import time and confuse anyone navigating the project.

---

## 5. Gameplay Systems Inventory

| System | Main scripts | Data source | Scenes |
|---|---|---|---|
| Player locomotion & animation | `TopDownCharacterController`, `PlayerWeaponVisualDatabase` | Visual database assets | All gameplay scenes |
| Player health / death / revive | `PlayerHealth` | Progression JSON | All gameplay scenes |
| Stats / leveling | `PlayerStats` | `Resources/PlayerProgression.json` | All |
| Melee / bow combat | `TopDownCharacterController` (attack), `IDamageable` | Weapon `ItemData` | All |
| Skills / spells | `PlayerSkillCaster`, Spellbook | `Resources/SpellDefinitions.json` | All |
| Enemies | `EnemyBrain`, `EnemyHealthBar`, region-specific abilities | Enemy definitions / prefabs | Hub (outdoor), Crypt, Level 2 |
| Bosses | `CryptLevelController` boss phases, `Level2V2SpecialAttacks`, `Level2V2BossHealthUI` | Scene / prefab | Crypt, Level 2 |
| Inventory / equipment | `PlayerInventory`, `PlayerEquipment`, `PlayerConsumableUse` | `ItemDatabase.asset` (84 items) | All |
| Crafting / trade / forge | `SteleServicePopupUI`, `ForgeEnhancementCatalog` | Recipe / exchange catalogs | Hub |
| Loot | `OutdoorPickup`, `DaCatItemPickup`, `Level2HealthPotionDrop`, `GroundLootVisual` | `OutdoorWorld.asset` loot tables | All |
| Quests | `PlayerQuestLog` | `Resources/QuestDefinitions.json` (27 quests) | Hub (stele) + events from all scenes |
| World map / progression gating | `WorldMapScreen`, `WorldMapNode`, `GameSessionFlow` | Node list | Hub |
| Save / load | `PlayerSaveAgent` | `player-save-v1.json` | All |
| UI / HUD | `HubPlayerStatsUI`, `CryptRunUI`, `Level2V2CombatHUD`, `DungeonOverlayUI`, `GameSettingsPanel`, hotbar | — | All |
| Audio | Audio catalog, `CryptSound`, AudioMixer "GameAudio" | 9 tracks, 14 cues | All |
| Camera | `DungeonCameraController` (follow + skill shake) | — | All |
| Input | `Resources/GameInput.inputactions` + rebinding in `GameSettingsPanel` | — | All |

---

## 6. Player

- **Physics** [MCP]:
  - Rigidbody2D is Dynamic, gravity 0, rotation frozen, interpolated, continuous collision detection. This matches CLAUDE.md.
  - CapsuleCollider2D on layer Default.
- **Scale** [MCP]:
  - Player scale is **2** in Hub and Crypt and **4** in level2_v2.
  - Melee uses `OverlapCircleAll` with fixed world-unit offsets: 0.48 distance and 0.38 radius [CODE].
  - So relative to the sprite, melee reach in Level 2 is about half of what it is elsewhere. [CODE, UNVERIFIED at runtime]
- **Movement** [CODE + RUNTIME]:
  - Base speed 3 plus a stat bonus. Movement is 8-direction and normalized; sprites are 4-direction.
  - Sprint: double-tap, ×1.55 speed, uses stamina.
  - Dodge and jump are available.
  - Input is read in `Update` and physics applied in `FixedUpdate` via velocity.
- **Animation** [CODE + RUNTIME]:
  - Custom sprite-sequence playback, one sheet per weapon visual profile.
  - The sword slash now uses the special slash sheet, re-pivoted at runtime so the feet line up with the walk frames. Verified in play: frame size matches walk frames, the arc VFX shows, the combo works.
- **Health** [CODE]:
  - 0.45 s invulnerability after a hit; 1.25 s after a checkpoint revive.
  - No damage inside the safe hub zone.
  - On death: fall animation, then the `Died` event and SendMessage.
- **Knockback** [CODE]: `AddForce` is applied on hit, but `FixedUpdate` sets `linearVelocity` from input every step, so the impulse is overwritten on the next physics step. **Effectively no knockback.**
- **Dodge** [CODE]: there is no invulnerability check in `PlayerHealth` (no `IsDodging` guard). Dodge only moves the player; it does not avoid damage.

---

## 7. Combat

| Aspect | Finding | Evidence |
|---|---|---|
| Hit detection | `OverlapCircleAll`, no layer mask, line-of-sight check, `IDamageable` targets, de-duplicated per swing (validation "hits once with duplicate colliders") | [CODE], [ARTIFACT] combat-persistence |
| Damage | `stats.Attack` with crit roll | [CODE] |
| Defense formula | Player: `dmg × 100 / (100 + Def)` (percentage). Enemy: `amount − defense` (flat). **Inconsistent** | [CODE] |
| Combo | 3-hit combo, 1.8 s window; the 3rd hit uses the special multipliers | [CODE], [RUNTIME] |
| Attack speed | Scales animation fps; no separate basic-attack cooldown | [CODE] |
| Bow | 4 bows (I115…); bow skills validated: multishot charges resources once, rejects duplicate casts, releases exactly once | [ARTIFACT] combat-persistence |
| Feedback | Arc VFX on hit, red flash on enemy, "impact" cue | [CODE], [RUNTIME] |
| Damage numbers | None (`FSFloatingText` is used only for pickups) | [CODE] |
| Screen shake | Skills only (`DungeonCameraController.RequestSkillShake`); none on basic hits or when the player takes damage | [CODE] |
| Hit-stop | Not found | [CODE] |
| Level 2 hit/death VFX | `hitEffectPrefab` / `deathEffectPrefab` are null on 12/12 Level 2 enemies | [MCP] |

---

## 8. Enemy / Boss

### 8.1 Common AI — `EnemyBrain` [CODE + RUNTIME]

- **States:** Idle, Patrol, Chase, Attack, Hurt, Special, Dead.
- **Movement:**
  - Detection radius and leash distance.
  - Obstacle raycasts.
  - Melee or projectile attack type.
- **Boss specials:**
  - The boss shows a warning before its special attack.
  - The boss becomes stronger (enrages) below 30% HP.
- **Rewards and quests:**
  - Gold, XP and items go straight to the inventory; overflow drops on the ground.
  - Quest events fire: `kill:any`, `kill:crypt` (Crypt scene), `kill:<id>`, `boss:<id>`.

### 8.2 Level01_Crypt [MCP + RUNTIME]

- **14 enemy definitions:** 9 Regular, 2 Elite, 4 MiniBoss, plus the final boss **Abyss Overlord**. The boss has 1,200 base HP, which grows by 12% per player level.
- **Boss phases:**
  - At 80% HP it summons adds.
  - Phase 2 starts at 50% HP and adds a beam, a fissure and a shockwave.
  - A boss HP bar appears in `CryptRunUI`.
- **Visibility:** attack guide markers are hidden at the user's earlier request.
- **Health bars:** Crypt enemy prefabs include `EnemyHealthBar`.
- **Balance:** regular enemies give **3 XP**.

### 8.3 level2_v2 [MCP + RUNTIME]

- **Enemies:**
  - slime ×3, skeleton_warrior ×3, goblin_spearman ×3, dark_cultist_mage, shadow_bat.
  - **All have `attackType = Melee`, including the "mage".**
- **Boss:**
  - `orc_boss`: 1,500 HP, defense 4, 250 XP.
  - Slam special that becomes stronger (enrage) at low HP.
  - Dedicated boss HP UI.
- **Rewards:** regular enemies give **28–55 XP**, roughly 10–18× a Crypt regular.
- **Health bars:** no `EnemyHealthBar` is referenced in `level2_v2.unity`, and no script adds one at runtime [CODE/MCP]. Regular Level 2 enemies appear to have no health bars (static evidence only).
- **Hit/death VFX:** none (see §7).

### 8.4 Outdoor (Hub) enemies [filesystem]

- Seasonal enemy prefabs (for example `spring_bee`, `spring_guardian`, `autumn_crow`, `autumn_spore`, `autumn_spore_king`) include `EnemyHealthBar`.
- Regular and elite loot tables are in `Assets/Game/Settings/OutdoorWorld.asset`.

---

## 9. Skills / RPG Progression

| Aspect | Finding | Evidence |
|---|---|---|
| Spells | 16 in `Resources/SpellDefinitions.json`: 8 magic, 4 sword, 4 bow; mana/stamina costs, cooldowns, max level 5 | [CODE] |
| Learning | Learn and upgrade with gold and materials at the Magic stele | [CODE] |
| Slots | 4 skill slots (Q/E/R/T) with cooldown overlays; weapon skill on RMB; cooldown follows the skill when it is moved to another slot | [CODE], [ARTIFACT] |
| Skill selection on level-up | None (not a roguelite) | [CODE] |
| Levels | `Resources/PlayerProgression.json`: 30 levels, HP 100 → 3,035 | [CODE] |
| Stat allocation | 7 axes with a radar chart; reset costs 50 gold | [CODE] |
| Level-up feedback | Text only: "Lên cấp N! Mở bảng nhân vật để cộng điểm." in `CryptRunUI.cs:270`; Level2V2CombatHUD also listens. No VFX, no SFX, no Hub/outdoor feedback | [CODE] |
| Data format | JSON in Resources, not ScriptableObjects (CLAUDE.md deviation) | [CODE] |

---

## 10. Inventory / Equipment

### Items and inventory

- **84 items:**

  | Category | Count |
  |---|---|
  | Material | 18 |
  | Weapon (4 sword, 4 bow) | 8 |
  | Armor | 4 |
  | Helmet | 4 |
  | Accessory | 13 |
  | Consumable | 10 |
  | QuestItem | 19 |
  | Currency | 1 |
  | KeyItem | 7 |

  Of these, 2 are legacy or disabled. All items have icons and descriptions [MCP].
- Inventory capacity is **20 slots**; overflow drops on the ground.

### Equipment

- Slots are weapon, armor, helmet, accessory and OffHand.
- **No item uses the OffHand slot.**
- Durability and enhancement up to +5 exist (`ForgeEnhancementCatalog`).

### Consumables

- **I043 "Thuốc giải độc"** has effect type `CleanseDebuff`. `PlayerConsumableUse.ApplyEffect` has no case for it and returns false, so the item **can never be used** [CODE].
- `TemporaryInvincibility` is also unhandled, but no item uses it.
- `UseItem` contains a hard-coded special case for item I127 (attack buff) [CODE].
- **The poison debuff** (`DaCatPoisonEffect`) is applied only by `DaCatMonsterAbilities`. That component is on prefabs that are not in any build scene. Poison pools in the Crypt are a separate hazard [CODE/MCP].

### Economy

- 38 crafting recipes and 16 trade exchanges [CODE].
- Loot was improved this session:
  - Ground drops use `GroundLootVisual`: glow, outline, sparkle, quantity label.
  - Amounts were raised: outdoor regulars drop 2–3 of the primary item plus 60% for 1–2 secondaries; elites drop 4–6 plus 2–3.
  - Level 2 drops: HP 55% and mana 35%, up to 2 each.

  Verified in play: outdoor pickup +5/+5; Level 2 +2 I127, +1 I130; Crypt +2 I127, +20 gold [RUNTIME].

### Save

`PlayerSaveAgent`, JSON v2, single slot.

- **Reliability:**
  - Atomic write with `.tmp` + `File.Replace`.
  - `.bak` recovery.
  - 3 s debounced autosave, plus saves on pause and quit.
- **What is saved:**
  - EXP, spent points, HP and mana
  - inventory, equipment, quick slots
  - quests
  - enhancements, durability
  - spells, stat allocations
  - cleared and unlocked dungeons, discovered regions
  - Level 2 pickups
- **Player position is not saved.** Loading returns you to the scene's spawn point.
- The SaveSystem validation passes 31 checks [ARTIFACT].

---

## 11. Dungeon / Level Design

| Dungeon | World-map node | Scene | Status |
|---|---|---|---|
| Crypt | "crypt" | `Level01_Crypt` | Complete: 5 zones, 7 gates, mini-bosses, final boss with phases, darkness/light, poison pools, chest, results [RUNTIME] |
| Spider / swamp ruins | "spider" | `level2_v2` | Complete: key and boss gate, 2 chests, healing altar, checkpoint, boss, north exit, results, minimap [RUNTIME] |
| VỰC MA NHÃN HƯ VÔ | "eye" | — | **No scene** |
| NGỤC HẮC VIÊM | "demon" | — | **No scene** |
| ĐIỆN HUYẾT NGUYỆT | "moon" | — | **No scene** |

- Dungeons unlock in order: each node needs the previous one cleared.
- The hub has 4 seasonal regions with forageables, camps, seasonal portal gates and service steles.
- There are no NPC characters or dialogue: `Dialogue/` is empty. Story and services are delivered through stele pop-ups (Combat, Quest, Trade, Magic, Forge, Memorial).
- **Level design observations:**
  - The Crypt still holds inactive test roots.
  - Level 2's player scale is 4, versus 2 elsewhere. That affects combat ranges (see §6).

---

## 12. UI / UX

| Area | Finding | Evidence |
|---|---|---|
| Title | `IntroScreen` uses keyboard prompts only (any key / N); no menu buttons, settings, credits or quit; no EventSystem | [MCP] |
| Loading | Synchronous `SceneManager.LoadScene` from hub → dungeon; no loading screen (only the Intro → Gameplay load is async) | [CODE] |
| Pause / settings | `DungeonOverlayUI` + `GameSettingsPanel`: audio, display, vsync, effects, screen shake, key rebinding, quit to title or desktop | [CODE] |
| Victory / defeat | Victory: "VỀ TRANG CHỦ" + "QUAY LẠI MAP". Game Over: "VỀ TRANG CHỦ" + "CHƠI LẠI" | [RUNTIME] |
| HUD consistency | Hub and Crypt use `HubPlayerStatsUI`-style bars. The Level 2 HUD shows HP, mana, gold and keys but **no EXP or stamina bar**, in a different style | [RUNTIME/MCP] |
| Canvas scaling | Level 2 HUD reference 1440×900 vs overlay 1920×1080, so elements scale differently | [MCP] |
| Hotbar labels | Skill icons show 1–4 while their keys are Q/E/R/T; item quick slots also show 1–4 | [RUNTIME screenshots] |
| Text overlap | Screenshot `01_crypt_hud` showed message text overlapping the hotbar header. That predates the `KeepClearOfHotbar` fix; I did not re-verify the current state | [Screenshot] |
| Minimap | Present in level2_v2 | [RUNTIME, earlier session] |
| Language | Vietnamese UI text throughout | [RUNTIME] |

---

## 13. Audio / VFX

- **Music:**
  - The audio catalog has 9 tracks.
  - Level 2 reuses the Crypt BGM and boss BGM.
- **SFX:**
  - 14 generic cues: attack, weapon-skill, magic-skill, hurt, death, enemy-death, pickup, service, npc, ui, warning, impact, victory, potion.
  - The Crypt's authored cue ids go through `CryptSound.AuthoredCue` and map onto generic warning/attack cues. There are no unique boss or enemy sounds.
- **Mixer:** AudioMixer "GameAudio" with Music, SFX and UI groups, exposed in the settings panel.
- **Asset count:** only 21 audio files in `Assets/Game`.
- **VFX:**
  - Skill VFX exist (a SkillVfxValidation scene is present).
  - Sword arc VFX.
  - New loot glow and sparkle.
  - Missing:
    - No level-up VFX.
    - No hit or death VFX for Level 2 enemies.
    - No damage numbers.
    - No hit-stop.

---

## 14. Technical Quality

| Area | Finding | Severity |
|---|---|---|
| Missing scripts / refs | 0 in all build scenes and 556 prefabs [MCP] | ✅ |
| Console | Only "PlayerLoop called recursively", caused by MCP screenshot capture. Obsolete-API compile warnings: `TextureImporter.spritesheet` (ImproveMapBuilder), `Collider2D.usedByComposite` (Level02DungeonSceneBuilder, SwampKitSetup), `Physics2D.OverlapCircleNonAlloc` (OutdoorNavigationValidation) | P3 |
| Per-frame lookups | `FindGameObjectWithTag` in several `Update` methods (mostly null-guarded). `Level02ForestHUD.Update` calls `FindFirstObjectByType` every frame (legacy, not in build). `DungeonHUDController` throttles its search | P3 |
| Allocations | `OverlapCircleAll` / `GetComponentsInParent` allocate on every hit | P3 |
| Event hygiene | Lambda `Died +=` in `OutdoorCampController` is never unsubscribed | P3 |
| Input bypass | `Keyboard.current` used directly in `IntroScreen`, `Level2V2TreasureChest:89` and `SwampRuinsController`, so rebinding and gamepad do not apply there | P2 |
| Unused input asset | `Assets/Settings/InputSystem_Actions.inputactions` (template) is unreferenced; the real one is `Resources/GameInput.inputactions` | P3 |
| Editor guards | Editor code is correctly wrapped in `#if UNITY_EDITOR` | ✅ |
| Unreferenced scripts | FoundationPlayModeProbe, FoundationSceneProbe (editor-only, gated), Level01StandaloneSmoke (DEVELOPMENT_BUILD), SkillGroundTargetingValidation, SkillVfxValidationRunner, DungeonFlowActions | P3 |
| Legacy cluster (not in build) | SwampRuinsController, Level02ForestHUD, Level02AmbientPulse, Level2DungeonDirector, Level2DungeonSealDoor, Level2DungeonSpikeHazard, Level2DungeonSpriteAnimation, Level2RoomController, Level2CheckpointTrigger, Level01CombatPilot, PlayerWorldHealthBar, MapVisualBenchmark | P3 |
| Architecture | God class (4,516 lines), 79 global-namespace scripts, third-party namespace reused for game code, no asmdefs | P2 |
| Data conventions | JSON instead of ScriptableObjects; Animator/blend trees not used for the player (CLAUDE.md deviations) | P3 |
| Tests | No NUnit / Unity Test Framework tests (`[Test]` / `[UnityTest]`) found. Quality relies on custom editor validation runners writing `Artifacts/*.json` | P2 |
| Validation results | Level01: flow-smoke 50, combat-persistence 403, boss-cancellation 38, standalone-first 23, standalone-reopen 12. SaveSystem 31; PlayerLocomotion 10; foundation 162; TaskCompletion 117; outdoor-playmode 67. **All PASS** [ARTIFACT] | ✅ |
| Repo hygiene | 161 uncommitted changes; stale `PROJECT_STATUS.md` (says 85 items, actual 84); release exe older than current code | P2 |

---

## 15. Actual Gameplay Flow

The flow below is as observed in play [RUNTIME] or traced through the code [CODE].

```
Intro (IntroScreen)
  ├─ any key → async-load Gameplay (continue existing save)
  └─ N + confirm → new profile → Gameplay
Gameplay (Hub, outdoor seasons)
  ├─ explore, forage, fight camps, collect loot          [RUNTIME: drop pickup]
  ├─ steles: Combat / Quest / Trade / Magic / Forge / Memorial (pop-up UI)
  ├─ ESC → pause/settings → quit to title/desktop
  ├─ death outdoors → reload Gameplay
  └─ World map → node "crypt" → LoadScene(Level01_Crypt)  (sync, no loading screen)
Level01_Crypt                                             [RUNTIME: full run]
  zones 1–5 → gates → mini-bosses → Abyss Overlord (80% summons, 50% phase 2)
  ├─ Victory panel → "VỀ TRANG CHỦ" (Hub) | "QUAY LẠI MAP" (world map)
  └─ Game Over    → "VỀ TRANG CHỦ" | "CHƠI LẠI" (restart level)
World map → node "spider" (unlocked after crypt) → level2_v2   [RUNTIME: full run]
  enemies → key → boss gate → orc_boss → north exit → Level2RunResults
  checkpoint respawn, healing altar, chests
World map → "eye" / "demon" / "moon" → no scene (content ends here)
```

`GameSessionFlow` saves before every scene transition [CODE]. Progress is gated in order through cleared-dungeon flags in the save.

---

## 16. Feature Implementation Status Matrix

### 16.1 Summary table

| ID | Feature | Status |
|---|---|---|
| F01 | Player movement (walk / 8-dir) | IMPLEMENTED |
| F02 | Sprint + stamina | IMPLEMENTED |
| F03 | Dodge | PARTIALLY IMPLEMENTED |
| F04 | Jump | IMPLEMENTED |
| F05 | Player sprite animation | IMPLEMENTED |
| F06 | Player health / i-frames / death | IMPLEMENTED |
| F07 | Player knockback | BROKEN |
| F08 | Sword melee + combo | IMPLEMENTED |
| F09 | Bow combat | IMPLEMENTED |
| F10 | Damage / defense formulas | PARTIALLY IMPLEMENTED |
| F11 | Hit feedback (flash / arc / SFX) | PARTIALLY IMPLEMENTED |
| F12 | Damage numbers | NOT IMPLEMENTED |
| F13 | Screen shake | PARTIALLY IMPLEMENTED |
| F14 | Enemy AI (EnemyBrain) | IMPLEMENTED |
| F15 | Enemy ranged attacks | PARTIALLY IMPLEMENTED |
| F16 | Enemy health bars | PARTIALLY IMPLEMENTED |
| F17 | Crypt final boss (Abyss Overlord) | IMPLEMENTED |
| F18 | Level 2 boss (orc_boss) | IMPLEMENTED |
| F19 | Enemy hit/death VFX | PARTIALLY IMPLEMENTED |
| F20 | Spells / weapon skills | IMPLEMENTED |
| F21 | Skill slots & cooldown UI | IMPLEMENTED |
| F22 | EXP & leveling | IMPLEMENTED |
| F23 | Stat allocation | IMPLEMENTED |
| F24 | Level-up feedback | PARTIALLY IMPLEMENTED |
| F25 | Inventory | IMPLEMENTED |
| F26 | Equipment | IMPLEMENTED |
| F27 | Consumables (general) | IMPLEMENTED |
| F28 | Antidote / CleanseDebuff (I043) | BROKEN |
| F29 | Poison debuff | UNVERIFIED |
| F30 | Durability & enhancement (Forge) | UNVERIFIED |
| F31 | Crafting & trade | UNVERIFIED |
| F32 | Ground loot / drops | IMPLEMENTED |
| F33 | Gold / currency | IMPLEMENTED |
| F34 | Quests | IMPLEMENTED |
| F35 | NPC dialogue | NOT IMPLEMENTED |
| F36 | World map & unlocking | PARTIALLY IMPLEMENTED |
| F37 | Dungeon 1 — Level01_Crypt | IMPLEMENTED |
| F38 | Dungeon 2 — level2_v2 | IMPLEMENTED |
| F39 | Dungeons 3–5 | NOT IMPLEMENTED |
| F40 | Outdoor hub (seasons, forage, camps, portals) | IMPLEMENTED |
| F41 | Checkpoint / respawn | IMPLEMENTED |
| F42 | Title screen | PARTIALLY IMPLEMENTED |
| F43 | Pause / settings / rebinding | IMPLEMENTED |
| F44 | Loading screen | NOT IMPLEMENTED |
| F45 | Hub / Crypt HUD | IMPLEMENTED |
| F46 | Level 2 HUD | PARTIALLY IMPLEMENTED |
| F47 | Minimap (Level 2) | IMPLEMENTED |
| F48 | Victory / Game Over panels | IMPLEMENTED |
| F49 | Save / load | IMPLEMENTED |
| F50 | Music & SFX | PARTIALLY IMPLEMENTED |
| F51 | Audio mixer & volume settings | IMPLEMENTED |
| F52 | Input System actions | IMPLEMENTED |
| F53 | Camera follow & skill shake | IMPLEMENTED |
| F54 | Y-sorting | IMPLEMENTED |
| F55 | Automated validation | IMPLEMENTED |

**Counts:**

| Status | Count |
|---|---|
| IMPLEMENTED | 34 |
| PARTIALLY IMPLEMENTED | 12 |
| NOT IMPLEMENTED | 4 |
| UNVERIFIED | 3 |
| BROKEN | 2 |
| **Total** | **55** |

### 16.2 Feature details

Each feature below uses the same fields: Scripts, Scenes, GameObjects/prefabs, Description, Evidence, Missing, Problems and Next action.

**F01 Player movement — IMPLEMENTED**
- **Scripts:** `Player/TopDownCharacterController.cs`
- **Scenes:** all gameplay scenes
- **GameObjects/prefabs:** Player
- **Description:** 8-direction normalized movement driven by Rigidbody2D velocity in FixedUpdate; base speed 3 plus a stat bonus.
- **Evidence:** [RUNTIME] playthroughs; [ARTIFACT] PlayerLocomotion validation, 10 PASS.
- **Missing:** nothing significant.
- **Problems:** the scale difference (2 vs 4) affects feel between scenes.
- **Next action:** none.

**F02 Sprint + stamina — IMPLEMENTED**
- **Scripts:** `TopDownCharacterController`, `PlayerStats`
- **Scenes:** all
- **GameObjects/prefabs:** Player
- **Description:** double-tap or the Sprint action gives ×1.55 speed and drains stamina.
- **Evidence:** [CODE], [RUNTIME]
- **Missing:** no stamina bar in the Level 2 HUD.
- **Problems:** players get no stamina feedback in Level 2.
- **Next action:** add a stamina bar to the Level 2 HUD (see F46).

**F03 Dodge — PARTIALLY IMPLEMENTED**
- **Scripts:** `TopDownCharacterController`, `PlayerHealth`
- **Scenes:** all
- **GameObjects/prefabs:** Player
- **Description:** dodge movement burst.
- **Evidence:** [CODE]: `PlayerHealth` has no dodge invulnerability check.
- **Missing:** invulnerability frames during the dodge.
- **Problems:** dodge does not avoid damage, which defeats its purpose.
- **Next action:** expose `IsDodging` and skip damage in `PlayerHealth` while it is true.

**F04 Jump — IMPLEMENTED**
- **Scripts:** `TopDownCharacterController`
- **Scenes:** all
- **GameObjects/prefabs:** Player
- **Description:** visual jump.
- **Evidence:** [CODE], [ARTIFACT] locomotion.
- **Missing:** —
- **Problems:** gameplay purpose unclear (no jumpable obstacles observed).
- **Next action:** decide whether jump has a gameplay use.

**F05 Player sprite animation — IMPLEMENTED**
- **Scripts:** `TopDownCharacterController`, `PlayerWeaponVisualDatabase`
- **Scenes:** all
- **GameObjects/prefabs:** Player; `Art/Characters/PlayerAnimations/*`
- **Description:** code-driven sprite sequences per weapon. Sword attacks use the re-pivoted slash sheet.
- **Evidence:** [RUNTIME] slash screenshots `slash_00..04`.
- **Missing:** no Animator blend trees.
- **Problems:** CLAUDE.md deviation; hard to author new animations without code.
- **Next action:** keep as is, or migrate to an Animator; document the choice.

**F06 Player health / i-frames / death — IMPLEMENTED**
- **Scripts:** `PlayerHealth`
- **Scenes:** all
- **GameObjects/prefabs:** Player
- **Description:** 0.45 s hit i-frames, 1.25 s after revive, safe-hub immunity, death animation and `Died` event.
- **Evidence:** [CODE], [RUNTIME] (Game Over panel)
- **Missing:** —
- **Problems:** —
- **Next action:** —

**F07 Player knockback — BROKEN (code analysis, not reproduced)**
- **Scripts:** `PlayerHealth`, `TopDownCharacterController`
- **Scenes:** all
- **GameObjects/prefabs:** Player
- **Description:** `AddForce` impulse on hit.
- **Evidence:** [CODE]: `FixedUpdate` overwrites `linearVelocity` every step.
- **Missing:** a knockback state that suspends input velocity.
- **Problems:** knockback is effectively nullified.
- **Next action:** add a short knockback timer during which the controller does not set velocity.

**F08 Sword melee + combo — IMPLEMENTED**
- **Scripts:** `TopDownCharacterController`
- **Scenes:** all
- **GameObjects/prefabs:** Player, sword items I111…
- **Description:** 3-hit combo, 1.8 s window, slash frames, arc VFX.
- **Evidence:** [RUNTIME] Crypt with I111; [ARTIFACT] combat-persistence.
- **Missing:** hit-stop.
- **Problems:** reach shrinks relative to the sprite in Level 2 (F01).
- **Next action:** scale attack offset and radius by `transform.lossyScale`.

**F09 Bow combat — IMPLEMENTED**
- **Scripts:** `TopDownCharacterController`, `PlayerSkillCaster`
- **Scenes:** all
- **GameObjects/prefabs:** bows I115…
- **Description:** bow attacks and bow skills.
- **Evidence:** [ARTIFACT] combat-persistence, including "I115 equips at level 1", "hits once" and the multishot checks.
- **Missing:** —
- **Problems:** not replayed manually during the audit.
- **Next action:** —

**F10 Damage / defense formulas — PARTIALLY IMPLEMENTED**
- **Scripts:** `PlayerHealth`, `EnemyBrain`
- **Scenes:** all
- **GameObjects/prefabs:** —
- **Description:** the player uses percentage defense; enemies use flat defense.
- **Evidence:** [CODE]
- **Missing:** a unified formula.
- **Problems:** high-defense enemies can trivialize low-damage hits; the two formulas balance differently.
- **Next action:** pick one formula, with a minimum-damage floor.

**F11 Hit feedback — PARTIALLY IMPLEMENTED**
- **Scripts:** `EnemyBrain`, controller
- **Scenes:** all
- **GameObjects/prefabs:** enemies
- **Description:** red flash, arc VFX, impact cue.
- **Evidence:** [CODE], [RUNTIME]
- **Missing:** damage numbers, hit-stop, shake on hit.
- **Problems:** hits feel light.
- **Next action:** add hit-stop (≈50 ms) and light shake on hit and when hurt.

**F12 Damage numbers — NOT IMPLEMENTED**
- **Scripts:** (`FSFloatingText` exists but is used only for pickups)
- **Scenes:** —
- **GameObjects/prefabs:** —
- **Description:** —
- **Evidence:** [CODE]
- **Missing:** floating damage and crit numbers.
- **Problems:** crits and defense are invisible to the player.
- **Next action:** reuse `FSFloatingText` on `IDamageable` hits.

**F13 Screen shake — PARTIALLY IMPLEMENTED**
- **Scripts:** `DungeonCameraController.RequestSkillShake`
- **Scenes:** all
- **GameObjects/prefabs:** Main Camera
- **Description:** shake on skills only; a settings toggle exists.
- **Evidence:** [CODE]
- **Missing:** shake on basic hits and on taking damage.
- **Problems:** —
- **Next action:** add generic `RequestShake(intensity)`.

**F14 Enemy AI — IMPLEMENTED**
- **Scripts:** `EnemyBrain`
- **Scenes:** Hub, Crypt, Level 2
- **GameObjects/prefabs:** enemy prefabs
- **Description:** Idle, Patrol, Chase, Attack, Hurt, Special, Dead; leash; obstacle raycasts.
- **Evidence:** [RUNTIME], [ARTIFACT] flow-smoke (spawned 27).
- **Missing:** —
- **Problems:** —
- **Next action:** —

**F15 Enemy ranged attacks — PARTIALLY IMPLEMENTED**
- **Scripts:** `EnemyBrain` (projectile mode)
- **Scenes:** Level 2
- **GameObjects/prefabs:** dark_cultist_mage, shadow_bat
- **Description:** projectile mode exists in code.
- **Evidence:** [MCP]: all Level 2 enemies have `attackType = Melee`.
- **Missing:** the ranged configuration for the "mage".
- **Problems:** little variety in enemy behaviour.
- **Next action:** set the mage to Projectile with a projectile prefab.

**F16 Enemy health bars — PARTIALLY IMPLEMENTED**
- **Scripts:** `EnemyHealthBar`
- **Scenes:** Crypt, Hub
- **GameObjects/prefabs:** Crypt and outdoor enemy prefabs
- **Description:** world-space HP bar.
- **Evidence:** [filesystem]: present in Crypt and outdoor prefabs, absent from `level2_v2.unity`, no runtime `AddComponent`.
- **Missing:** Level 2 regular-enemy bars.
- **Problems:** inconsistent between dungeons (static evidence).
- **Next action:** add `EnemyHealthBar` to the Level 2 enemies.

**F17 Crypt final boss — IMPLEMENTED**
- **Scripts:** `CryptLevelController`, `CryptRunUI`
- **Scenes:** Level01_Crypt
- **GameObjects/prefabs:** `abyss_overlord.prefab`
- **Description:** 1,200 base HP, summons at 80%, phase 2 at 50% (beam, fissure, shockwave), boss bar.
- **Evidence:** [RUNTIME], [ARTIFACT] boss-cancellation 38.
- **Missing:** a unique boss SFX.
- **Problems:** shares generic cues.
- **Next action:** author boss SFX.

**F18 Level 2 boss — IMPLEMENTED**
- **Scripts:** `Level2V2SpecialAttacks`, `Level2V2BossHealthUI`
- **Scenes:** level2_v2
- **GameObjects/prefabs:** orc_boss
- **Description:** 1,500 HP, slam, enrage.
- **Evidence:** [RUNTIME]
- **Missing:** a second attack pattern, death VFX.
- **Problems:** simpler than the Crypt boss.
- **Next action:** add one more special and death VFX.

**F19 Enemy hit/death VFX — PARTIALLY IMPLEMENTED**
- **Scripts:** `EnemyBrain`
- **Scenes:** Level 2
- **GameObjects/prefabs:** 12 Level 2 enemies
- **Description:** fields `hitEffectPrefab` and `deathEffectPrefab`.
- **Evidence:** [MCP]: null on 12/12 Level 2 enemies.
- **Missing:** VFX assignment.
- **Problems:** deaths feel flat.
- **Next action:** assign shared hit and death prefabs.

**F20 Spells / weapon skills — IMPLEMENTED**
- **Scripts:** `PlayerSkillCaster`, Spellbook
- **Scenes:** all
- **GameObjects/prefabs:** skill VFX
- **Description:** 16 spells, 5 levels each, mana/stamina costs, cooldowns.
- **Evidence:** [ARTIFACT] combat-persistence; [RUNTIME] whirlwind.
- **Missing:** —
- **Problems:** JSON data, not ScriptableObjects.
- **Next action:** —

**F21 Skill slots & cooldown UI — IMPLEMENTED**
- **Scripts:** hotbar UI
- **Scenes:** all
- **GameObjects/prefabs:** hotbar
- **Description:** 4 slots plus RMB weapon skill.
- **Evidence:** [RUNTIME], [ARTIFACT]
- **Missing:** —
- **Problems:** slot labels 1–4 do not match keys Q/E/R/T.
- **Next action:** show the bound key names from the InputAction.

**F22 EXP & leveling — IMPLEMENTED**
- **Scripts:** `PlayerStats`
- **Scenes:** all
- **GameObjects/prefabs:** —
- **Description:** 30 levels.
- **Evidence:** [ARTIFACT] flow-smoke (EXP 176).
- **Missing:** —
- **Problems:** Crypt 3 XP vs Level 2 28–55 XP per regular enemy.
- **Next action:** rebalance the XP curve per dungeon.

**F23 Stat allocation — IMPLEMENTED**
- **Scripts:** character panel UI, `PlayerStats`
- **Scenes:** all
- **GameObjects/prefabs:** —
- **Description:** 7 axes, radar chart, reset for 50 gold.
- **Evidence:** [CODE]
- **Missing:** —
- **Problems:** —
- **Next action:** —

**F24 Level-up feedback — PARTIALLY IMPLEMENTED**
- **Scripts:** `CryptRunUI.cs:270`, `Level2V2CombatHUD`
- **Scenes:** Crypt, Level 2
- **GameObjects/prefabs:** —
- **Description:** text message only.
- **Evidence:** [CODE]
- **Missing:** VFX, SFX, Hub feedback.
- **Problems:** level-ups go unnoticed outdoors.
- **Next action:** add a global LevelChanged → VFX + cue + toast.

**F25 Inventory — IMPLEMENTED**
- **Scripts:** `PlayerInventory`
- **Scenes:** all
- **GameObjects/prefabs:** inventory UI
- **Description:** 20 slots, overflow to ground.
- **Evidence:** [RUNTIME], [ARTIFACT] SaveSystem.
- **Missing:** sorting and filtering (not observed).
- **Problems:** —
- **Next action:** —

**F26 Equipment — IMPLEMENTED**
- **Scripts:** `PlayerEquipment`
- **Scenes:** all
- **GameObjects/prefabs:** —
- **Description:** weapon, armor, helmet and accessory slots.
- **Evidence:** [ARTIFACT] combat-persistence.
- **Missing:** OffHand items.
- **Problems:** the OffHand slot is unused.
- **Next action:** remove the slot or add shields.

**F27 Consumables — IMPLEMENTED**
- **Scripts:** `PlayerConsumableUse`
- **Scenes:** all
- **GameObjects/prefabs:** I127, I130 …
- **Description:** HP and mana potions, buffs, quick slots.
- **Evidence:** [RUNTIME] potion pickups and use.
- **Missing:** —
- **Problems:** hard-coded I127 special case.
- **Next action:** move it to the `ItemData` effect.

**F28 Antidote I043 — BROKEN (code analysis)**
- **Scripts:** `PlayerConsumableUse.ApplyEffect`
- **Scenes:** all
- **GameObjects/prefabs:** item I043 "Thuốc giải độc"
- **Description:** effect `CleanseDebuff`.
- **Evidence:** [CODE]: no switch case, so the method returns false.
- **Missing:** cleanse handler.
- **Problems:** the item can never be used.
- **Next action:** implement a cleanse that removes `DaCatPoisonEffect` and other debuffs.

**F29 Poison debuff — UNVERIFIED**
- **Scripts:** `DaCatPoisonEffect`, `DaCatMonsterAbilities`
- **Scenes:** none in build (Crypt poison pools are separate)
- **GameObjects/prefabs:** DaCat prefabs
- **Description:** damage-over-time.
- **Evidence:** [CODE]: only referenced by non-build prefabs.
- **Missing:** use in build content.
- **Problems:** the antidote has no target.
- **Next action:** wire it into a build-scene enemy, or drop it.

**F30 Durability & enhancement — UNVERIFIED**
- **Scripts:** `ForgeEnhancementCatalog`, `SteleServicePopupUI`
- **Scenes:** Hub
- **GameObjects/prefabs:** Forge stele
- **Description:** +5 enhancement, durability.
- **Evidence:** [CODE]; saved fields exist.
- **Missing:** a runtime check during this audit.
- **Problems:** —
- **Next action:** play through the Forge.

**F31 Crafting & trade — UNVERIFIED**
- **Scripts:** `SteleServicePopupUI`
- **Scenes:** Hub
- **GameObjects/prefabs:** Trade and Forge steles
- **Description:** 38 recipes, 16 exchanges.
- **Evidence:** [CODE]
- **Missing:** a runtime check.
- **Problems:** all logic sits in the god class.
- **Next action:** play-test, then extract services.

**F32 Ground loot — IMPLEMENTED**
- **Scripts:** `GroundLootVisual`, `OutdoorPickup`, `DaCatItemPickup`, `Level2HealthPotionDrop`, `CryptLevelController`
- **Scenes:** all
- **GameObjects/prefabs:** runtime drops
- **Description:** glow, outline, sparkle, quantity label; auto-size.
- **Evidence:** [RUNTIME] outdoor, Level 2 and Crypt pickups; [ARTIFACT] flow-smoke 50 PASS.
- **Missing:** —
- **Problems:** uncommitted.
- **Next action:** commit.

**F33 Gold / currency — IMPLEMENTED**
- **Scripts:** `PlayerInventory`
- **Scenes:** all
- **GameObjects/prefabs:** —
- **Description:** gold from enemies and chests.
- **Evidence:** [RUNTIME] +20 gold.
- **Missing:** —
- **Problems:** —
- **Next action:** —

**F34 Quests — IMPLEMENTED**
- **Scripts:** `PlayerQuestLog`
- **Scenes:** Hub plus events from all scenes
- **GameObjects/prefabs:** Quest stele
- **Description:** 27 quests (main 01–07, side, repeatable bounties); every event key has an emitter.
- **Evidence:** [CODE], [ARTIFACT] TaskCompletion 117.
- **Missing:** NPC quest givers.
- **Problems:** —
- **Next action:** —

**F35 NPC dialogue — NOT IMPLEMENTED**
- **Scripts:** —
- **Scenes:** —
- **GameObjects/prefabs:** `Dialogue/` folder is empty
- **Description:** —
- **Evidence:** [filesystem]
- **Missing:** NPCs and a dialogue system.
- **Problems:** the story is delivered only through stele pop-ups.
- **Next action:** decide scope (optional for a merchant RPG).

**F36 World map & unlocking — PARTIALLY IMPLEMENTED**
- **Scripts:** `WorldMapScreen`, `WorldMapNode`
- **Scenes:** Hub
- **GameObjects/prefabs:** 5 nodes
- **Description:** dungeons unlock in order.
- **Evidence:** [CODE], [RUNTIME]
- **Missing:** scenes for 3 nodes.
- **Problems:** the progression path dead-ends.
- **Next action:** see F39, or hide the locked nodes with "coming soon".

**F37 Level01_Crypt — IMPLEMENTED**
- **Scripts:** `CryptLevelController`, `CryptRunUI`
- **Scenes:** Level01_Crypt
- **GameObjects/prefabs:** 743 GOs
- **Description:** full dungeon.
- **Evidence:** [RUNTIME], [ARTIFACT] 5 validation suites PASS.
- **Missing:** —
- **Problems:** inactive test roots left in the scene.
- **Next action:** remove the test roots.

**F38 level2_v2 — IMPLEMENTED**
- **Scripts:** Level2V2* scripts
- **Scenes:** level2_v2
- **GameObjects/prefabs:** 685 GOs
- **Description:** full dungeon.
- **Evidence:** [RUNTIME]
- **Missing:** unique BGM, VFX, health bars.
- **Problems:** scale 4 vs 2.
- **Next action:** see F16, F19, F46, F50.

**F39 Dungeons 3–5 — NOT IMPLEMENTED**
- **Scripts:** —
- **Scenes:** —
- **GameObjects/prefabs:** world-map nodes eye, demon, moon
- **Description:** —
- **Evidence:** [MCP]: no target scene.
- **Missing:** all content.
- **Problems:** about 60% of the advertised dungeons are absent.
- **Next action:** build dungeon 3 from the Level 2 template.

**F40 Outdoor hub — IMPLEMENTED**
- **Scripts:** `OutdoorCampController`, `FSForageable`, `SeasonalPortalGate`, `SteleInteractable`
- **Scenes:** Gameplay
- **GameObjects/prefabs:** 11,704 GOs
- **Description:** 4 seasons, forage, camps, portals.
- **Evidence:** [ARTIFACT] outdoor-playmode 67; [RUNTIME] pickup.
- **Missing:** —
- **Problems:** 47 MB scene, not visually audited.
- **Next action:** consider splitting into additive scenes.

**F41 Checkpoint / respawn — IMPLEMENTED**
- **Scripts:** Level 2 checkpoint, `PlayerHealth` revive
- **Scenes:** level2_v2
- **GameObjects/prefabs:** checkpoint
- **Description:** respawn with 1.25 s i-frames.
- **Evidence:** [RUNTIME, earlier session]
- **Missing:** —
- **Problems:** —
- **Next action:** —

**F42 Title screen — PARTIALLY IMPLEMENTED**
- **Scripts:** `IntroScreen`
- **Scenes:** Intro
- **GameObjects/prefabs:** 14 GOs
- **Description:** keyboard prompts only.
- **Evidence:** [MCP]
- **Missing:** buttons, settings, credits, quit, gamepad/mouse support.
- **Problems:** uses `Keyboard.current` directly.
- **Next action:** build a button menu on the Input System UI module.

**F43 Pause / settings / rebinding — IMPLEMENTED**
- **Scripts:** `DungeonOverlayUI`, `GameSettingsPanel`
- **Scenes:** all
- **GameObjects/prefabs:** `PF_DungeonOverlayUI`
- **Description:** audio, display, vsync, effects, shake, rebind, quit.
- **Evidence:** [RUNTIME]
- **Missing:** —
- **Problems:** rebinding does not apply where `Keyboard.current` is used.
- **Next action:** route those through InputActions.

**F44 Loading screen — NOT IMPLEMENTED**
- **Scripts:** —
- **Scenes:** —
- **GameObjects/prefabs:** —
- **Description:** synchronous `LoadScene`.
- **Evidence:** [CODE]
- **Missing:** a loading screen with async load.
- **Problems:** possible hitch or freeze when loading the 47 MB hub.
- **Next action:** add a fade plus `LoadSceneAsync`.

**F45 Hub / Crypt HUD — IMPLEMENTED**
- **Scripts:** `HubPlayerStatsUI`, `CryptRunUI`
- **Scenes:** Hub, Crypt
- **GameObjects/prefabs:** HUD canvases
- **Description:** HP, mana, EXP, stamina, hotbar.
- **Evidence:** [RUNTIME screenshots]
- **Missing:** —
- **Problems:** a possible message/hotbar overlap (unverified after the fix).
- **Next action:** re-check screenshots.

**F46 Level 2 HUD — PARTIALLY IMPLEMENTED**
- **Scripts:** `Level2V2CombatHUD`
- **Scenes:** level2_v2
- **GameObjects/prefabs:** HUD canvas (1440×900)
- **Description:** HP, mana, gold, keys.
- **Evidence:** [RUNTIME], [MCP]
- **Missing:** EXP and stamina bars.
- **Problems:** style and scaler differ from the other HUDs.
- **Next action:** reuse the Hub HUD prefab.

**F47 Minimap — IMPLEMENTED**
- **Scripts:** Level 2 minimap
- **Scenes:** level2_v2
- **GameObjects/prefabs:** —
- **Description:** minimap.
- **Evidence:** [RUNTIME, earlier session]
- **Missing:** a Crypt minimap.
- **Problems:** —
- **Next action:** optional.

**F48 Victory / Game Over panels — IMPLEMENTED**
- **Scripts:** `CryptRunUI`, `Level2RunResults`
- **Scenes:** Crypt, Level 2
- **GameObjects/prefabs:** —
- **Description:** victory leads to Hub or map; defeat leads to Hub or restart.
- **Evidence:** [RUNTIME]
- **Missing:** —
- **Problems:** —
- **Next action:** —

**F49 Save / load — IMPLEMENTED**
- **Scripts:** `PlayerSaveAgent`, `GameSessionFlow`
- **Scenes:** all
- **GameObjects/prefabs:** —
- **Description:** versioned JSON, atomic write, `.bak`, autosave.
- **Evidence:** [ARTIFACT] SaveSystem 31; [RUNTIME] save backup and restore.
- **Missing:** player position, multiple slots.
- **Problems:** resume always starts at the spawn point.
- **Next action:** save the hub position.

**F50 Music & SFX — PARTIALLY IMPLEMENTED**
- **Scripts:** audio catalog, `CryptSound`
- **Scenes:** all
- **GameObjects/prefabs:** 21 audio files
- **Description:** 9 tracks, 14 generic cues.
- **Evidence:** [CODE]
- **Missing:** unique enemy and boss SFX; Level 2 BGM.
- **Problems:** repetitive audio.
- **Next action:** author more cues.

**F51 Audio mixer & volume — IMPLEMENTED**
- **Scripts:** `GameSettingsPanel`
- **Scenes:** all
- **GameObjects/prefabs:** AudioMixer GameAudio
- **Description:** Music, SFX and UI groups.
- **Evidence:** [CODE]
- **Missing:** —
- **Problems:** —
- **Next action:** —

**F52 Input System actions — IMPLEMENTED**
- **Scripts:** controller, `GameSettingsPanel`
- **Scenes:** all
- **GameObjects/prefabs:** `Resources/GameInput.inputactions`
- **Description:** Gameplay and UI maps with rebinding.
- **Evidence:** [CODE]
- **Missing:** —
- **Problems:** 3 scripts bypass the actions; an unused template asset exists.
- **Next action:** see P2-08.

**F53 Camera — IMPLEMENTED**
- **Scripts:** `DungeonCameraController`
- **Scenes:** all
- **GameObjects/prefabs:** Main Camera
- **Description:** follow plus skill shake.
- **Evidence:** [RUNTIME]
- **Missing:** —
- **Problems:** the disabled `CameraFollow` component is still attached.
- **Next action:** remove the dead component.

**F54 Y-sorting — IMPLEMENTED**
- **Scripts:** —
- **Scenes:** all
- **GameObjects/prefabs:** GraphicsSettings
- **Description:** Custom Axis (0,1,0) and the `Actors_YSort` sorting layer.
- **Evidence:** `ProjectSettings/GraphicsSettings.asset:39-40`
- **Missing:** —
- **Problems:** —
- **Next action:** —

**F55 Automated validation — IMPLEMENTED**
- **Scripts:** editor validators (`CryptLevelValidation`, `PlayerLocomotionValidation`, …)
- **Scenes:** —
- **GameObjects/prefabs:** `Artifacts/*.json`
- **Description:** custom runners.
- **Evidence:** [ARTIFACT] all PASS.
- **Missing:** a Unity Test Framework suite and CI.
- **Problems:** results are not re-runnable headless in CI.
- **Next action:** wrap the runners in `[UnityTest]`s.

---

## 17. Bugs and Issues by Priority

> "Verified" means I reproduced it in Play Mode. Everything else is static analysis and needs reproduction before it is fixed.

### P0 — Critical (crash / data loss / blocked progression)

None found.

### P1 — High

**P1-01 — Antidote I043 can never be used** (BROKEN, code analysis)

- **Problem:** the `CleanseDebuff` effect is not handled in `PlayerConsumableUse.ApplyEffect`, so the method returns false.
- **Repro:** not executed. Expected path: get I043 → use it from inventory or a quick slot → nothing happens and the item is not consumed.
- **Affected:** `PlayerConsumableUse`, item I043.
- **Expected:** removes poison and other debuffs and consumes the item.
- **Actual:** returns false.
- **Solution:** add a `CleanseDebuff` case that removes `DaCatPoisonEffect` and similar effects. Also handle `TemporaryInvincibility`.

**P1-02 — Player knockback is nullified** (code analysis)

- **Problem:** the `AddForce` impulse is overwritten by `linearVelocity` assignment in `FixedUpdate`.
- **Repro:** not executed.
- **Affected:** `PlayerHealth`, `TopDownCharacterController`.
- **Expected:** a brief push away from the attacker.
- **Actual:** the impulse is lost on the next physics step.
- **Solution:** add a knockback timer that suspends input velocity, or set the velocity directly for N steps.

**P1-03 — Dodge has no invulnerability** (code analysis)

- **Problem:** `PlayerHealth` never checks the dodge state.
- **Repro:** not executed.
- **Affected:** `PlayerHealth`, controller.
- **Expected:** i-frames during the dodge.
- **Actual:** damage is taken mid-dodge.
- **Solution:** expose `IsDodging`; return early from `TakeDamage`.

**P1-04 — 3 of 5 world-map dungeons have no content**

- **Problem:** the eye, demon and moon nodes have no scene.
- **Repro:** read from world-map node data [MCP].
- **Affected:** `WorldMapNode`, the progression arc.
- **Expected:** playable dungeons, or clearly marked "coming soon".
- **Actual:** progression ends after level2_v2.
- **Solution:** build dungeon 3, and mark the other nodes as "coming soon" in the meantime.

**P1-05 — Melee reach does not scale with player scale** (code analysis, UNVERIFIED)

- **Problem:** fixed world-unit offset and radius while the player scale is 4 in Level 2 and 2 elsewhere.
- **Repro:** not executed.
- **Affected:** controller melee, level2_v2.
- **Expected:** consistent reach relative to the sprite.
- **Actual:** about half the relative reach in Level 2.
- **Solution:** multiply the offset and radius by `transform.lossyScale.x / 2`, or normalize the Level 2 scale.

**P1-06 — Level 2 HUD lacks EXP and stamina bars**

- **Problem:** no feedback for sprint stamina or level progress.
- **Repro:** observed in Level 2 play [RUNTIME].
- **Affected:** `Level2V2CombatHUD`.
- **Expected:** the same bars as the Hub and Crypt.
- **Actual:** HP, mana, gold and keys only.
- **Solution:** reuse the Hub HUD component or prefab.

### P2 — Medium

| ID | Problem | Affected | Expected → Actual | Solution |
|---|---|---|---|---|
| P2-01 | No damage numbers | combat | Visible damage and crits → none | Spawn `FSFloatingText` on hit |
| P2-02 | No hit-stop and no shake on basic hits | combat feel | Impactful hits → light feel | Add hit-stop and a generic shake |
| P2-03 | Level 2 enemies lack hit/death VFX (12/12 null) [MCP] | level2_v2 enemies | VFX → none | Assign shared prefabs |
| P2-04 | Level 2 regular enemies have no health bars (static evidence) | level2_v2 | Bars as in the Crypt → none | Add `EnemyHealthBar` |
| P2-05 | Inconsistent defense formulas (player % vs enemy flat) | balance | One model → two | Unify, with a damage floor |
| P2-06 | XP imbalance: Crypt regulars 3 XP vs Level 2 28–55 | progression | Smooth curve → spike | Rebalance |
| P2-07 | "Mage" enemy is melee; Level 2 has no ranged enemies | level2_v2 | Variety → all melee | Configure projectiles |
| P2-08 | `Keyboard.current` bypasses rebinding and gamepad (IntroScreen, Level2V2TreasureChest:89, SwampRuinsController) | input | Uses bound actions → hard-coded keys | Use InputActions |
| P2-09 | No loading screen; synchronous loads | scene flow | Smooth transition → possible freeze | `LoadSceneAsync` + fade |
| P2-10 | Title screen has no menu (settings, quit, credits) | Intro | Standard menu → key prompts only | Build a menu |
| P2-11 | No level-up VFX/SFX; text only in dungeons | progression UX | Celebration → text only | Global level-up feedback |
| P2-12 | `SteleServicePopupUI` is a 4,516-line god class | maintainability | Modular → monolith | Split per service |
| P2-13 | No Unity Test Framework / CI; validation is editor-only | QA | Headless tests → manual runners | Wrap runners as tests |
| P2-14 | Stale release build, 161 uncommitted changes, stale `PROJECT_STATUS.md` | release | Reproducible build → drift | Commit, rebuild, update docs |

### P3 — Low

| ID | Problem | Solution |
|---|---|---|
| P3-01 | Skill slot labels 1–4 do not match keys Q/E/R/T | Show bound key names |
| P3-02 | Canvas scaler mismatch (1440×900 vs 1920×1080) | Standardise on 1920×1080 |
| P3-03 | Generic shared SFX; Level 2 reuses Crypt BGM | Author unique audio |
| P3-04 | OffHand slot unused | Remove it or add items |
| P3-05 | Hard-coded I127 hack in `UseItem` | Make it data-driven |
| P3-06 | Inactive test roots in Level01_Crypt | Delete them |
| P3-07 | Legacy and unused scripts and scenes outside the build | Archive or delete |
| P3-08 | 79 global-namespace scripts; game code in the `Cainos` namespace; no asmdefs | Introduce `DungeonMerchant.*` + asmdefs |
| P3-09 | JSON data and code-driven animation deviate from CLAUDE.md | Document the decision or migrate |
| P3-10 | Obsolete-API compile warnings (4 files) | Update the APIs |
| P3-11 | Per-frame `Find*` calls and per-hit allocations | Cache references, use NonAlloc buffers |
| P3-12 | Lambda `Died +=` never unsubscribed (OutdoorCampController) | Use a named handler and unsubscribe |
| P3-13 | Unused template `InputSystem_Actions.inputactions`; disabled `CameraFollow` on Main Camera | Remove |

**Issue totals:** P0 = 0, P1 = 6, P2 = 14, P3 = 13 (33 issues).

---

## 18. Missing Features

1. Dungeons 3–5 (eye, demon, moon): scenes, enemies, bosses.
2. Dodge invulnerability frames.
3. Cleanse / antidote effect handler.
4. Damage numbers and hit-stop.
5. Level-up VFX and SFX, plus global feedback.
6. Loading screen with async loading.
7. Title menu (settings, credits, quit, gamepad navigation).
8. NPCs and a dialogue system (optional by design).
9. Ranged enemies in Level 2; unique enemy and boss SFX; Level 2 BGM.
10. Saving the player's position; multiple save slots.
11. OffHand items.
12. Unity Test Framework suite and CI build.

---

## 19. Features Needing Improvement

- **Combat feel:** knockback, shake on hit, hit-stop, damage numbers, Level 2 VFX.
- **Balance:** unify defense formulas; smooth the XP rewards between dungeons.
- **HUD consistency:** one HUD prefab across Hub, Crypt and Level 2, with the same scaler and the same bars.
- **Input:** remove direct `Keyboard.current` use; show the bound key names on the hotbar.
- **Level 2:** player scale 4 vs 2 elsewhere, which affects ranges and visuals.
- **Architecture:**
  - Split `SteleServicePopupUI`.
  - Make player component dependencies explicit instead of runtime `AddComponent`.
  - Namespaces and asmdefs.
- **Hub scene size (47 MB):** split into additive scenes per season to cut load time and merge conflicts.
- **Data:** decide JSON vs ScriptableObject and align CLAUDE.md with that choice.

---

## 20. Roadmap

**Phase 1 — Stabilise (1–2 weeks)**

1. Commit the current working tree in logical commits and rebuild the release exe.
2. Fix P1-01 (antidote), P1-02 (knockback) and P1-03 (dodge i-frames), with a validation check for each.
3. Normalize the Level 2 melee reach (P1-05) and the HUD (P1-06, P3-02).
4. Update `PROJECT_STATUS.md` and remove the Crypt test roots.

**Phase 2 — Feel and consistency (1–2 weeks)**

1. Damage numbers, hit-stop, generic shake, level-up feedback.
2. Level 2 VFX, health bars and ranged mage.
3. Unify the damage formula and rebalance XP.
4. Fix the input bypasses; hotbar key labels.

**Phase 3 — Front-end and flow (1 week)**

1. Title menu, loading screen with async load.
2. Save the hub position.

**Phase 4 — Content (largest effort)**

1. Dungeon 3 using the Level 2 pipeline (`Level2V2MapBuilder`), then dungeons 4–5.
2. Unique enemy and boss audio, plus per-dungeon BGM.

**Phase 5 — Engineering health (ongoing)**

1. Asmdefs and namespaces; split the god class.
2. Convert the validators to Unity Test Framework tests and add a CI build.
3. Archive legacy scenes and scripts.

---

## 21. Inspection Limitations

- **No fresh Play Mode runs during the read-only phase.** Running the game would have written to `player-save-v1.json` and to `Artifacts/*.json`, which would change project state. Runtime evidence comes from earlier in the same working session, before the audit began: Crypt and Level 2 playthroughs, drop pickups and slash tests, with the save backed up and restored byte-for-byte afterwards.
- **Code-analysis findings are not reproduced:** P1-01, P1-02, P1-03, P1-05, P2-04, P2-05 and others marked [CODE] need confirming in Play Mode.
- **Validation artifacts:** I read them but did not re-run them. Many file timestamps are the same (2026-12-20 09:24, a checkout time), so artifact age is not reliable evidence of freshness.
- **The Hub scene (47 MB, 11,704 GOs)** was inspected only through component census. I did not review its layout, collisions or visuals.
- **UI overlap** was judged from screenshots taken earlier; the state after the `KeepClearOfHotbar` fix is unverified.
- **Not inspected:**
  - performance profiling (FPS, GC, memory)
  - the standalone player build
  - gamepad input
  - multiple resolutions or aspect ratios
  - localisation beyond Vietnamese
- **Not play-tested in this audit:** Forge, crafting and trade (F30, F31).
- **Audio:** judged by catalog and mapping, not by listening.

---

## 22. Evidence / File References

| Topic | Reference |
|---|---|
| Player controller (movement, attack, slash re-pivot) | `Assets/Game/Scripts/Player/TopDownCharacterController.cs` |
| Health, i-frames, knockback | `Assets/Game/Scripts/Player/PlayerHealth.cs` |
| Consumables (missing CleanseDebuff) | `PlayerConsumableUse.ApplyEffect` |
| Enemy AI | `EnemyBrain.cs` |
| Enemy HP bar | `EnemyHealthBar.cs`; present in `Assets/Game/Prefabs/Enemies/Level01_Crypt/Combat/*.prefab` and `Prefabs/Enemies/Outdoor/*.prefab`; not referenced in `level2_v2.unity` |
| Crypt level / boss | `Assets/Game/Scripts/Levels/CryptLevelController.cs`, `CryptRunUI.cs:270` |
| Level 2 | `Level2V2SpecialAttacks`, `Level2V2BossHealthUI`, `Level2V2CombatHUD`, `Level2V2TreasureChest.cs:89`, `Level2V2HealingAltar.cs`, `Level2HealthPotionDrop.cs`, `Level2RunResults` |
| Loot visuals | `Assets/Game/Scripts/World/GroundLootVisual.cs`, `World/FourSeasons/OutdoorPickup.cs`, `Levels/DaCatItemPickup.cs` |
| Loot tables | `Assets/Game/Settings/OutdoorWorld.asset` |
| Stele services (god class) | `UI/SteleServicePopupUI.cs` (4,516 lines) |
| World map | `UI/WorldMapScreen.cs`, `WorldMapNode` |
| Save | `PlayerSaveAgent`; save file `%USERPROFILE%/AppData/LocalLow/DefaultCompany/DungeonMerchant/player-save-v1.json` |
| Data | `Assets/Game/Resources/SpellDefinitions.json`, `PlayerProgression.json`, `QuestDefinitions.json`, `Assets/Game/Data/Items/ItemDatabase.asset` |
| Input | `Assets/Game/Resources/GameInput.inputactions`; unused `Assets/Settings/InputSystem_Actions.inputactions` |
| Y-sort config | `ProjectSettings/GraphicsSettings.asset:39-40` |
| Validation runners | `Assets/Game/Editor/CryptLevelValidation.cs`, `PlayerLocomotionValidation.cs` |
| Validation results | `Artifacts/Level01Validation/*.json`, `Artifacts/PlayerLocomotion/*.json`, SaveSystem, PlanAudit, TaskCompletion, outdoor-playmode artifacts |
| Screenshots | `Screenshots/LevelHUD/` (HUD and slash captures) |
| Project status doc (stale) | `PROJECT_STATUS.md` |

---

## Final Summary

**Total features inspected: 55**

| Status | Count |
|---|---|
| IMPLEMENTED | 34 |
| PARTIALLY IMPLEMENTED | 12 |
| NOT IMPLEMENTED | 4 |
| UNVERIFIED | 3 |
| BROKEN | 2 |

**Issues:**

| Priority | Count |
|---|---|
| P0 | 0 |
| P1 | 6 |
| P2 | 14 |
| P3 | 13 |

**Top 10 improvements:**

1. Build dungeon 3 (and plan 4–5): the largest content gap (P1-04).
2. Fix the antidote / CleanseDebuff handler (P1-01).
3. Add dodge invulnerability frames (P1-03).
4. Make knockback work with velocity-driven movement (P1-02).
5. Unify the HUD across scenes, adding EXP and stamina to Level 2 (P1-06, P3-02).
6. Scale melee reach with player scale, or normalize the Level 2 scale (P1-05).
7. Combat juice: damage numbers, hit-stop, shake on hit, Level 2 hit and death VFX (P2-01..03).
8. Rebalance XP and unify the defense formula (P2-05, P2-06).
9. Title menu, loading screen and input-rebinding compliance (P2-08..10).
10. Engineering health: commit and rebuild, split `SteleServicePopupUI`, asmdefs and namespaces, validators as Unity tests (P2-12..14).
