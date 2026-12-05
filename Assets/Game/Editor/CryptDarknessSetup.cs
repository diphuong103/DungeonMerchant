using System;
using System.Collections.Generic;
using System.Linq;
using Cainos.PixelArtTopDown_Basic;
using DungeonMerchant.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CryptDarknessSetup
{
    [MenuItem("Dungeon Merchant/Lighting/Set Up Crypt Darkness")]
    public static void Apply()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Stop Play mode before changing scene lighting.");
        var scene = SceneManager.GetSceneByPath(CryptEnemyTestSetup.ScenePath);
        if (!scene.isLoaded) scene = EditorSceneManager.OpenScene(CryptEnemyTestSetup.ScenePath, OpenSceneMode.Additive);
        var roots = scene.GetRootGameObjects();
        var player = roots.SelectMany(r => r.GetComponentsInChildren<TopDownCharacterController>(true)).Single();
        var camera = roots.SelectMany(r => r.GetComponentsInChildren<Camera>(true)).Single();
        var sources = new List<CryptLightSource>();
        foreach (var view in roots.SelectMany(r => r.GetComponentsInChildren<SpriteRenderer>(true)))
        {
            if (view.sprite == null) continue;
            string name = view.sprite.name;
            bool candle = name.StartsWith("Candle_", StringComparison.Ordinal);
            if (!candle && !name.StartsWith("Torch_Wall_", StringComparison.Ordinal)
                && !name.StartsWith("Brazier_", StringComparison.Ordinal) && !name.StartsWith("Lantern_", StringComparison.Ordinal)) continue;
            var source = view.GetComponent<CryptLightSource>() ?? Undo.AddComponent<CryptLightSource>(view.gameObject);
            var data = new SerializedObject(source);
            data.FindProperty("radius").floatValue = candle ? 1.35f : 2.2f;
            data.FindProperty("intensity").floatValue = candle ? 0.55f : 0.7f;
            data.FindProperty("edgeSoftness").floatValue = 0.65f;
            data.FindProperty("localOffset").vector2Value = new Vector2(0f, 0.25f);
            data.FindProperty("tint").colorValue = name.Contains("Blue") ? new Color(0.86f, 0.93f, 1f)
                : name.Contains("Purple") ? new Color(0.94f, 0.86f, 1f) : new Color(1f, 0.95f, 0.86f);
            data.ApplyModifiedProperties();
            sources.Add(source);
        }
        const string materialPath = "Assets/Game/Materials/CryptDarkness.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            var shader = Shader.Find("DungeonMerchant/Crypt Darkness");
            if (shader == null) throw new InvalidOperationException("Missing Crypt Darkness shader.");
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, materialPath);
        }
        var darkness = camera.GetComponent<CryptDarkness>() ?? Undo.AddComponent<CryptDarkness>(camera.gameObject);
        var settings = new SerializedObject(darkness);
        settings.FindProperty("darknessMaterial").objectReferenceValue = material;
        settings.FindProperty("player").objectReferenceValue = player.transform;
        settings.FindProperty("darkness").floatValue = 0.65f;
        settings.FindProperty("ambientVisibility").floatValue = 0f;
        var array = settings.FindProperty("lightSources"); array.arraySize = sources.Count;
        for (int i = 0; i < sources.Count; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = sources[i];
        settings.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save crypt lighting.");
        Debug.Log($"[CryptDarkness] Starts dark; player light plus {sources.Count} torch, brazier and candle lights.");
    }
}
