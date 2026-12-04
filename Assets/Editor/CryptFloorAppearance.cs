#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>Changes only floor rendering; authored cells and collision stay intact.</summary>
public static class CryptFloorAppearance
{
    public const string MaterialPath = "Assets/Game/Art/Material/MT Crypt Floor.mat";
    const string ShaderPath = "Assets/Game/Shaders/CryptFloor.shader";

    [MenuItem("Tools/Improve Map/Use Smaller Floor Stones")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode before changing floor appearance.");

        var scene = SceneManager.GetActiveScene();
        var root = Array.Find(scene.GetRootGameObjects(), go => go.name == "Dungeon Grid");
        var ground = root == null ? null : root.transform.Find("Ground");
        var grid = root == null ? null : root.GetComponent<Grid>();
        var renderer = ground == null ? null : ground.GetComponent<TilemapRenderer>();
        if (grid == null || renderer == null)
            throw new InvalidOperationException("Active scene needs Dungeon Grid/Ground.");

        var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
        if (shader == null || !shader.isSupported || ShaderUtil.ShaderHasError(shader))
            throw new InvalidOperationException("Crypt floor shader is missing or has compilation errors.");

        var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material == null)
        {
            material = new Material(shader) { name = "MT Crypt Floor" };
            AssetDatabase.CreateAsset(material, MaterialPath);
        }
        Undo.RecordObject(material, "Set smaller crypt floor stones");
        material.shader = shader;
        material.SetFloat("_StoneScale", 22f / 32f);
        material.SetFloat("_GroutContrast", 0.4f);
        material.SetVector("_GridOrigin", ground.position);
        Vector3 worldCell = Vector3.Scale(grid.cellSize, ground.lossyScale);
        material.SetVector("_GridCellSize", new Vector4(worldCell.x, worldCell.y, 0, 0));
        Undo.RecordObject(renderer, "Apply smaller crypt floor stones");
        renderer.sharedMaterial = material;
        EditorUtility.SetDirty(material);
        EditorUtility.SetDirty(renderer);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        SceneView.RepaintAll();
        Debug.Log("Crypt floor: stones at 68.75% with softer grout; grid and decorative slabs preserved.");
    }
}
#endif
