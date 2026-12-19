# Level02 Dungeon Redesign — Structure Export

Updated scene: `Assets/Game/Scenes/Gameplay/Level02_Dungeon_Redesign.unity`  
Source scene preserved: `Assets/Game/Scenes/Gameplay/Level02_Dungeon.unity`  
Tile Palette: `Assets/Game/Art/Tile Palette/TP Dungeon Modular.prefab`

```text
Level02_Dungeon_Redesign
├── _Systems
│   ├── CheckpointManager [Level2CheckpointRespawn]
│   └── Level2Director [objective progression]
├── _Cameras
│   └── Main Camera [Camera, AudioListener, DungeonCameraController]
├── _Player
│   ├── Player [controller, health, inventory, save, skills]
│   │   └── World Health Bar [one]
│   └── PlayerSpawn
├── _World
│   └── Level02 Dungeon Tilemap [Grid, cell size 0.96]
│       ├── Dungeon Ground [Tilemap; no collider]
│       └── Dungeon Walls [TilemapCollider2D + CompositeCollider2D]
├── _Rooms
│   ├── R1_Entrance
│   │   ├── Enemies: Mushroom Critter [starts inactive; wakes on entry]
│   │   ├── Props: entrance stairs, urn, torch
│   │   ├── Loot
│   │   └── Encounter Trigger [Level2RoomController]
│   ├── R2_LowerCrypt
│   │   ├── Enemies
│   │   ├── Props: urn, torch
│   │   ├── Loot
│   │   └── Encounter Trigger [Level2RoomController]
│   ├── R3_SupplyRoom
│   │   ├── Enemies
│   │   ├── Props: barrel, crate, animated campfire
│   │   ├── Loot: gold pickup
│   │   └── Encounter Trigger [Level2RoomController]
│   ├── R4_FloodedHall
│   │   ├── Enemies: Water Leech [starts inactive; wakes on entry]
│   │   ├── Props: basin, water shimmer, torch, four spike triggers
│   │   ├── Loot
│   │   └── Encounter Trigger [Level2RoomController]
│   ├── R5_WesternReliquary
│   │   ├── Enemies: Bog Toad, Muck Elemental [start inactive; wake on entry]
│   │   ├── Props: arch, ancient stone, wood pile, glow mushroom
│   │   ├── Loot: Seal Key pickup (item I054)
│   │   └── Encounter Trigger [Level2RoomController]
│   └── R6_BossChamber
│       ├── Enemies: Cự Thần Đầm Lầy [starts inactive; wakes on entry]
│       ├── Props: rubble, torches, north lanterns
│       ├── Loot: boss treasure
│       └── Encounter Trigger [Level2RoomController]
└── _Interactables
    ├── Checkpoint_LowerCrypt [Level2CheckpointTrigger]
    ├── Checkpoint_BeforeBoss [Level2CheckpointTrigger]
    ├── Door_ReliquaryKey [I054 required; gate animation]
    ├── North Exit Iron Gate [opens after boss death]
    └── North Cliff Exit [returns to Gameplay after boss death]
```

## Route and objective order

```text
North
  R5 Western Reliquary ── R4 Flooded Hall ── [Seal Door] ── R6 Boss Chamber / Exit
             │                     │                                  ▲
             └── Seal Key I054     │                     Checkpoint Before Boss
                                   │
  R1 Entrance ── R2 Lower Crypt ── R3 Supply Room
South
```

The objective sequence is: find the Seal Key in R5 → use it at the passage door → defeat the boss → use the north exit to return to Gameplay. R1's single critter wakes when the player enters; encounters in R4–R6 wake on entering their room. R2 and R3 are safe rooms. The bridge water remains decorative; spike panels in R4 are the damage hazards.

## Logic checks and current status

- Removed four extra player health bars; the redesigned scene contains one.
- Added an existing item database key (`I054`) for the reliquary pickup. It uses `PlayerInventory` and `PlayerSaveAgent` pickup persistence; the door consumes one key before opening.
- Added two checkpoint triggers. The respawn manager stores the last activated checkpoint and restores health after death.
- Kept the existing north exit's boss reference and Gameplay return/progression path. Boss special and telegraph references are enabled in this scene.
- Removed unused swamp plants/rocks from the redesigned scene; campfire and north lanterns are active in their assigned rooms.
- Scene validation reported 0 missing scripts and 0 broken prefab references. Build Settings contains this scene at index 4; earlier scenes remain present.
- Play Mode smoke checks passed for spawn, R1 encounter activation, boss staying inactive before R6, one player health bar, collecting/persisting I054, opening the seal door and disabling its collider, and activating the Lower Crypt checkpoint.
- A .NET compile of the project assemblies completed with 0 errors (247 warnings, primarily existing Unity API obsolescence and unassigned serialized fields).
- The remaining death/respawn and boss-gate runtime checks are still unverified: Unity batch mode could not start because the Unity Licensing Client refused its IPC connection, and the prior Editor session closed before those results were captured. Boss death → north gate → exit return was not run end-to-end. Do not treat those flows as Play Mode verified.

The supplied ZIP is a design proposal; this export reflects what is in the rebuilt scene. The proposal's full three-phase boss, room combat lock doors, audio zones, 2D lighting, relic reward, and additional HUD/feel effects are not implemented in this version.
