using UnityEditor;

/// <summary>Compatibility menu entry for applying the expanded swamp map as an editable Tilemap.</summary>
public static class ExpandedSwampMapSetup
{
    [MenuItem("Dungeon Merchant/Levels/Apply Expanded Swamp Map")]
    public static void Apply() => SwampTilemapPaletteSetup.BuildLevel2();
}
