# Seasonal Illustrated Pack

Imported source images from `C:\Users\Admin\Downloads\sprites` for project review and future use.

- Buildings: 36 standalone sprites, 9 per season.
- Plants: 32 seasonal props plus `FS_L_SakuraAncient.png`.
- Terrain: 28 seasonal textures/props.
- Sheets: four combined `world_*_sheet.png` reference sheets.
- Reference: `overview_v2.png` visual index.

The artwork uses outlined, softly shaded illustration with glow accents. The active Hub map uses hard-edged pixel art, and the pack is now integrated into Gameplay under MAP_CANVAS/05_SEASONAL_LANDMARKS (32 buildings and 145 plant instances). Four bridge prefabs remain unplaced to retain the existing walkable tilemap bridges. Prefer the standalone PNGs; combined sheets need slicing before they can be used as separate sprites. Current Unity import settings will use Sprite/Single, 32 pixels per unit, Point filtering, and no compression for standalone assets; combined sheets and overview remain reference textures.
