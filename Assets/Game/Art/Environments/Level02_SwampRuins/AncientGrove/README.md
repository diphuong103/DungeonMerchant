# Ancient Grove environment props

The source image is sliced into transparent, single-sprite files under Sprites/. Unity imports them at 50 pixels per unit with Point filtering and bottom-center pivots.

Run Dungeon Merchant > Environment > Build Ancient Grove Props to rebuild the reusable prefabs, palette tiles, and Assets/Game/Art/Tile Palette/TP Ancient Grove Props.prefab.

- Assets/Game/Prefabs/Props/AncientGrove/ contains the 43 ready-to-place prop prefabs.
- The tree prefabs keep a small trunk collider on the base sprite and render a separate, collider-free canopy on the Overhead sorting layer.
- Cliff and rock prefabs use compact polygon footprints. Camp props use small ground-level colliders. Stairs have no blocking collider.
- The Tile Palette is a visual catalog with no tile colliders. Place the prefabs from the corresponding folder when physical collision is needed.
- The project already uses custom transparency sorting with axis (0, 1, 0). Prop bases sort on Obstacles; canopy sprites sort on Overhead.
- AncientGroveAssets.json is the source catalog; the workbook copy in Assets/Game/Data/Items/ has a matching Environment Assets sheet.

These assets are reusable and have not been placed into or used to replace the Level 2 scene.
