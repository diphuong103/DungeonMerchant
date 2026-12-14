# Central Hub asset pack (16x16 base, PPU 16)

Run `python tools/generate_hub.py` (needs `pip install pillow`) to rebuild everything. Output is deterministic.

## Sizes
Ground tiles 16x16 (one square slab per tile). Walls 16x24, diagonal 16x40, posts 16x40. Gates 64x80 (diagonal 64x108, split into 3 pieces).
Gazebo 80x112. Shrine 64x80. Portal 64x80. Columns 24x40-72. Trees 48x64, gnarled 64x80, dead 48x80. Pedestals 40x48 on a 64x64 plaza_frame.

## Unity setup
1. Copy `sheets/` and `assets_manifest.json` to `Assets/Game/Art/Environments/CentralHubV2/`, and the .cs to `Assets/Editor/`.
2. Tools > Central Hub > Import Sheets.
3. Y-sort: Transparency Sort Mode = Custom Axis (0,1,0). Built-in: Project Settings > Graphics. URP: the 2D Renderer asset.
   Entities layer: SpriteRenderer Sprite Sort Point = Pivot; Tilemap Renderer Mode = Individual.
4. Sorting layers, back to front: Ground, GroundOverlay, GroundDecal, Entities (same as Player), WallDecal, AbovePlayer.
   Ivy (WallDecal) must sit just above the wall it hangs on; if it covers the player, move it into Entities under a Sorting Group with that wall.

## Transitions
`trans_dirt_XX` / `trans_grass_XX` are transparent overlays; XX = corner mask (TL=8 TR=4 BL=2 BR=1).
Put them on a second Tilemap offset by (0.5, 0.5) for dual-grid autotiling, or paint by hand. 15 = full.

## Colliders (manifest `collider`)
Manifest values are hints; the importer does not create colliders. Cover only the base of tall sprites
(a box about 1 tile high). Gates: use the pier_left / top / pier_right pieces (top goes on AbovePlayer). Gazebo: gazebo_base + gazebo_roof.
`footprint` is [width, depth] in tiles. Animation frames share an id prefix (suffix 0-3), about 8 fps.

Project integration: preserve this folder and its .meta files when reimporting. Import Sheets reuses sprite IDs. See Artifacts/HubV2/IMPLEMENTATION.md for the installed scene and validation results.
