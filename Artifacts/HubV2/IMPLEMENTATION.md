# Central Hub V2 — 14/12/2026

Project: D:/projects/DungeonMerchant. Scene: Assets/Game/Scenes/Gameplay/Gameplay.unity.

Implemented new paving, grass/earth transitions, low walls with four open seasonal approaches, pavilion, columns, benches and vegetation from D:/updatemainmap/hub_v2. Imported 138 sprite slices across four sheets at 16 PPU with Point filtering. Existing seven interactable objects retain their coordinates and components. Old paving and replaced decoration are disabled; the outdoor world remains active. Seasonal minimap rebaked from the scene.

Tools: Tools/Central Hub/Import Sheets and Tools/Central Hub/Build Hub V2. Build creates an Undo group and refuses to duplicate an existing Central Hub V2. Tile assets and sprite IDs are retained across imports. Scene backup: Gameplay-before.unity in this folder. Do not delete the imported art folder to reimport; that would break references.

Validation on this implementation:
- Unity compilation: no Console errors observed.
- Outdoor Play Mode validation: 67 checks passed, separate existing validation fixture.
- Collider navigation: 34,148 reachable cells; all 12 camps have accessible approaches.
- Seven interactable names and positions checked after reopening the saved scene.
- overview-final.png visually reviewed; corrected pavilion roof to share the base origin.
- Gameplay reopened in Edit Mode with the Scene view framed on the hub.

Limits: automatic Play Mode tests are not a manual walk-through of every service or Day/Dusk visual acceptance. No new gameplay, economy, enemy or save format changes were made. Source preview was adapted to the existing hub layout; new interactive prop art was imported but the current service art was retained.
