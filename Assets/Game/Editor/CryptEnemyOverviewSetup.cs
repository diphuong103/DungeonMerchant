using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using DungeonMerchant.Enemies;
using DungeonMerchant.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Builds a persistent visual overview, without changing the game's combat or wave rules.</summary>
public static class CryptEnemyOverviewSetup
{
    public const string RootName = "Level01_EnemyOverview";
    private const string ManifestPath = "Artifacts/EnemyOverview/overview-manifest.json";

    [Serializable] public sealed class Frame
    {
        public string name;
        public int x, y, w, h;
        public float pivotX, pivotY;
    }
    [Serializable] public sealed class Visual
    {
        public string id, displayName, role, assetPath;
        public bool existing;
        public int textureHeight;
        public float ppu, fps, scale;
        public Frame[] frames;
    }
    [Serializable] public sealed class Placement
    {
        public string enemyId, zone, wave, sourceMarker, instanceId;
        public float x, y;
    }
    [Serializable] public sealed class Manifest
    {
        public Visual[] visuals;
        public Placement[] placements;
    }

    [MenuItem("Dungeon Merchant/Enemies/Set Up Full Crypt Overview")]
    public static void SetUp()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Stop Play Mode before building the overview.");
        if (!File.Exists(ManifestPath)) throw new FileNotFoundException("Run Artifacts/EnemyOverview/prepare_overview.py first.", ManifestPath);
        var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(ManifestPath));
        if (manifest.visuals.Length != 14 || manifest.placements.Length != 29)
            throw new InvalidDataException("Overview must contain 14 enemy types and 29 actors.");
        var frameSets = new Dictionary<string, Sprite[]>();
        foreach (var visual in manifest.visuals)
        {
            if (!visual.existing) ImportIdle(visual);
            var allSprites = AssetDatabase.LoadAllAssetsAtPath(visual.assetPath).OfType<Sprite>().ToArray();
            frameSets[visual.id] = visual.frames.Select(f => allSprites.Single(s => s.name == f.name)).ToArray();
        }

        var scene = SceneManager.GetSceneByPath(CryptEnemyTestSetup.ScenePath);
        if (!scene.isLoaded) scene = EditorSceneManager.OpenScene(CryptEnemyTestSetup.ScenePath, OpenSceneMode.Additive);
        var previousScene = SceneManager.GetActiveScene();
        SceneManager.SetActiveScene(scene);
        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Set up full crypt enemy overview");
        try
        {
            var roots = scene.GetRootGameObjects();
            var existing = roots.FirstOrDefault(g => g.name == RootName);
            var legacy = roots.FirstOrDefault(g => g.name == "Area01_EnemyTest");
            bool legacyWasActive = legacy != null && legacy.activeSelf;
            if (existing != null)
            {
                var oldController = existing.GetComponent<CryptEnemyOverview>();
                if (oldController != null)
                    legacyWasActive = new SerializedObject(oldController).FindProperty("legacyTestWasActive").boolValue;
                Undo.DestroyObjectImmediate(existing);
            }
            var root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Create crypt overview");
            var actors = new GameObject("Actors"); actors.transform.SetParent(root.transform, false);
            var visuals = manifest.visuals.ToDictionary(v => v.id);
            foreach (var zone in manifest.placements.GroupBy(p => p.zone))
            {
                var group = new GameObject(zone.Key + "_" + zone.Count() + "_Enemies");
                group.transform.SetParent(actors.transform, false);
                foreach (var placement in zone)
                    CreateActor(group.transform, placement, visuals[placement.enemyId], frameSets[placement.enemyId]);
            }
            var controller = root.AddComponent<CryptEnemyOverview>();
            var data = new SerializedObject(controller);
            data.FindProperty("showAllEnemies").boolValue = true;
            data.FindProperty("previewActors").objectReferenceValue = actors;
            data.FindProperty("legacyEnemyTest").objectReferenceValue = legacy;
            data.FindProperty("legacyTestWasActive").boolValue = legacyWasActive;
            data.FindProperty("overviewCamera").objectReferenceValue = roots.SelectMany(g => g.GetComponentsInChildren<Camera>(true)).Single();
            data.ApplyModifiedPropertiesWithoutUndo();
            if (legacy != null) Undo.RecordObject(legacy, "Hide previous two-enemy test");
            controller.ApplyVisibility();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the enemy overview.");
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = root;
            Undo.CollapseUndoOperations(undoGroup);
            Debug.Log("[CryptEnemyOverview] 29 idle-only actors placed: Z1=7, Z2=6, Z3=6, Z4=7, Z5=3. Toggle Show All Enemies / Frame Whole Map in the root Inspector.");
        }
        catch
        {
            Undo.RevertAllDownToGroup(undoGroup);
            throw;
        }
        finally { SceneManager.SetActiveScene(previousScene); }
    }

    private static void ImportIdle(Visual visual)
    {
        AssetDatabase.ImportAsset(visual.assetPath, ImportAssetOptions.ForceSynchronousImport);
        var importer = AssetImporter.GetAtPath(visual.assetPath) as TextureImporter;
        if (importer == null) throw new InvalidDataException("Missing texture: " + visual.assetPath);
        string signature = "CryptOverview:" + JsonUtility.ToJson(visual);
        if (importer.userData == signature) return;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = visual.ppu;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.maxTextureSize = 4096;
        var factories = new SpriteDataProviderFactories(); factories.Init();
        var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();
        var rects = new List<SpriteRect>();
        var pairs = new List<SpriteNameFileIdPair>();
        foreach (var frame in visual.frames)
        {
            string id;
            using (var md5 = MD5.Create())
                id = BitConverter.ToString(md5.ComputeHash(Encoding.UTF8.GetBytes(visual.assetPath + "/" + frame.name))).Replace("-", "").ToLowerInvariant();
            var guid = new GUID(id);
            rects.Add(new SpriteRect { name = frame.name, spriteID = guid,
                rect = new Rect(frame.x, visual.textureHeight - frame.y - frame.h, frame.w, frame.h),
                alignment = SpriteAlignment.Custom, pivot = new Vector2(frame.pivotX, frame.pivotY) });
            pairs.Add(new SpriteNameFileIdPair(frame.name, guid));
        }
        provider.SetSpriteRects(rects.ToArray());
        provider.GetDataProvider<ISpriteNameFileIdDataProvider>()?.SetNameFileIdPairs(pairs);
        provider.Apply();
        importer.userData = signature;
        importer.SaveAndReimport();
    }

    private static void CreateActor(Transform parent, Placement p, Visual visual, Sprite[] frames)
    {
        var go = new GameObject(p.instanceId);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(p.x, p.y, 0f);
        go.transform.localScale = Vector3.one * visual.scale;
        go.AddComponent<SpriteRenderer>().sprite = frames[0];
        var animator = go.AddComponent<EnemySpriteAnimator>();
        var animation = new SerializedObject(animator);
        var idle = animation.FindProperty("idleDown"); idle.arraySize = frames.Length;
        for (int i = 0; i < frames.Length; i++) idle.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
        animation.FindProperty("idleFps").floatValue = visual.fps;
        animation.ApplyModifiedPropertiesWithoutUndo();
        go.AddComponent<CryptDepthSorting>().RefreshOrder();
        var actor = go.AddComponent<EnemyOverviewActor>();
        var data = new SerializedObject(actor);
        data.FindProperty("enemyId").stringValue = p.enemyId;
        data.FindProperty("displayName").stringValue = visual.displayName;
        data.FindProperty("role").stringValue = visual.role;
        data.FindProperty("zone").stringValue = p.zone;
        data.FindProperty("plannedWave").stringValue = p.wave;
        data.FindProperty("plannedMarker").stringValue = p.sourceMarker;
        data.ApplyModifiedPropertiesWithoutUndo();
    }
}
