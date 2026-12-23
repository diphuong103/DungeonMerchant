using System;
using System.Collections.Generic;
using System.IO;
using DungeonMerchant.Enemies;
using DungeonMerchant.Levels;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FourSeasonsWorld
{
    [Serializable] public sealed class SeasonalMaterialRow {public string id,name,region,iconSource,description;public int buyPrice,sellPrice;}
    [Serializable] public sealed class SeasonalMaterialTable {public SeasonalMaterialRow[] materials;}
    public static class OutdoorWorldSetup
    {
        const string DataPath="Assets/Game/Settings/OutdoorWorld.asset";
        static void Set(SerializedObject so,string name,string value)=>so.FindProperty(name).stringValue=value;
        [MenuItem("Tools/Four Seasons/Build Outdoor Gameplay")]
        public static void Build()
        {
            if(EditorApplication.isPlaying || UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="Gameplay")throw new InvalidOperationException("Open Gameplay in Edit Mode");
            var db=Resources.Load<PlayerSaveSettings>("PlayerSaveSettings").ItemDatabase;
            var rows=JsonUtility.FromJson<SeasonalMaterialTable>(Resources.Load<TextAsset>("SeasonalMaterials").text).materials;
            var database=new SerializedObject(db);var items=database.FindProperty("items");
            foreach(var row in rows)
            {
                string path="Assets/Game/Data/Items/Generated/"+row.id+"_Seasonal.asset";
                var item=AssetDatabase.LoadAssetAtPath<ItemData>(path);
                if(item==null){if(db.Get(row.id)!=null)throw new InvalidOperationException("Reserved item ID collision: "+row.id);item=ScriptableObject.CreateInstance<ItemData>();AssetDatabase.CreateAsset(item,path);}
                var so=new SerializedObject(item);Set(so,"itemId",row.id);Set(so,"itemName",row.name);Set(so,"description",row.description);
                so.FindProperty("icon").objectReferenceValue=db.Get(row.iconSource).Icon;
                so.FindProperty("category").enumValueIndex=(int)ItemCategory.Material;so.FindProperty("rarity").enumValueIndex=(int)ItemRarity.Uncommon;
                so.FindProperty("maxStack").intValue=30;so.FindProperty("requiredLevel").intValue=1;so.FindProperty("buyPrice").intValue=row.buyPrice;so.FindProperty("sellPrice").intValue=row.sellPrice;
                so.FindProperty("runtimeEnabled").boolValue=true;so.FindProperty("isTradable").boolValue=true;so.ApplyModifiedPropertiesWithoutUndo();
                bool found=false;for(int i=0;i<items.arraySize;i++)if(items.GetArrayElementAtIndex(i).objectReferenceValue==item)found=true;
                if(!found){items.InsertArrayElementAtIndex(items.arraySize);items.GetArrayElementAtIndex(items.arraySize-1).objectReferenceValue=item;}
            }
            database.ApplyModifiedPropertiesWithoutUndo();db.RebuildLookup();
            var world=AssetDatabase.LoadAssetAtPath<OutdoorWorldDefinition>(DataPath);
            if(world==null){world=ScriptableObject.CreateInstance<OutdoorWorldDefinition>();AssetDatabase.CreateAsset(world,DataPath);}
            world.enemies=new[]
            {
                Enemy("spring_woodling","Mộc Linh","Spring","I142","crypt_acolyte",OutdoorAttack.Melee,false),
                Enemy("spring_bee","Ong Rừng","Spring","I143","bat_mage",OutdoorAttack.Charge,false),
                Enemy("spring_guardian","Cổ Mộc Hộ Lâm","Spring","I142","chain_executioner",OutdoorAttack.Area,true),
                Enemy("summer_boar","Lợn Rừng","Summer","I144","hellhound",OutdoorAttack.Charge,false),
                Enemy("summer_beetle","Bọ Giáp","Summer","I145","blood_spider",OutdoorAttack.Melee,false),
                Enemy("summer_sun_beetle","Bọ Giáp Thái Dương","Summer","I145","four_armed_demon",OutdoorAttack.Charge,true),
                Enemy("autumn_spore","Nấm Độc","Autumn","I146","poison_toad",OutdoorAttack.Projectile,false),
                Enemy("autumn_crow","Quạ Yêu","Autumn","I147","crow_archer",OutdoorAttack.Charge,false),
                Enemy("autumn_spore_king","Nấm Chúa Lá Đồng","Autumn","I146","venom_serpent_priestess",OutdoorAttack.Area,true),
                Enemy("winter_wolf","Sói Tuyết","Winter","I148","hellhound",OutdoorAttack.Melee,false),
                Enemy("winter_spirit","Linh Thể Băng","Winter","I149","evil_eye",OutdoorAttack.Projectile,false),
                Enemy("winter_spirit_king","Linh Vương Sương Giá","Winter","I149","night_witch",OutdoorAttack.Area,true)
            };
            world.camps=new[]{
                Camp("spring_near","Spring",-58,44,0,1,0,0,1),Camp("spring_deep","Spring",-48,78,1,0,1,1,0),Camp("spring_grove","Spring",-75,56,0,1,0,1,0),Camp("spring_elite","Spring",-87,81,2),
                Camp("summer_near","Summer",42,64,3,4,3,3,4),Camp("summer_deep","Summer",82,64,4,3,4,4,3),Camp("summer_oasis","Summer",59,42,3,4,3,4,3),Camp("summer_elite","Summer",84,93,5),
                Camp("autumn_near","Autumn",44,-30,6,7,6,6,7),Camp("autumn_deep","Autumn",56,-61,7,6,7,7,6),Camp("autumn_grove","Autumn",72,-51,6,7,6,7,6),Camp("autumn_elite","Autumn",84,-86,8),
                Camp("winter_near","Winter",-47,-31,9,10,9,9,10),Camp("winter_deep","Winter",-76,-49,10,9,10,10,9),Camp("winter_glacier","Winter",-56,-65,9,10,9,10,9),Camp("winter_elite","Winter",-72,-81,11)};
            EditorUtility.SetDirty(world);AssetDatabase.SaveAssets();
            var go=GameObject.Find("Outdoor Gameplay");if(go==null){go=new GameObject("Outdoor Gameplay");Undo.RegisterCreatedObjectUndo(go,"Create outdoor gameplay");}
            var controller=go.GetComponent<OutdoorCampController>();if(controller==null)controller=Undo.AddComponent<OutdoorCampController>(go);Undo.RecordObject(controller,"Configure outdoor world");controller.definition=world;
            EditorSceneManager.MarkSceneDirty(go.scene);AssetDatabase.SaveAssets();
        }
        static OutdoorCampDefinition Camp(string id,string region,float x,float y,params int[] enemies)
            =>new OutdoorCampDefinition{id=id,region=region,center=new Vector2(x,y),enemies=enemies,respawnSeconds=enemies.Length==1?180:45};
        static OutdoorEnemyDefinition Enemy(string id,string name,string region,string material,string source,OutdoorAttack attack,bool elite)
        {
            const string folder="Assets/Game/Prefabs/Enemies/Outdoor";Directory.CreateDirectory(folder);
            string path=folder+"/"+id+".prefab";
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            {
                string original=prefab==null?"Assets/Game/Prefabs/Enemies/Level01_Crypt/Combat/"+source+".prefab":path;
                var instance=PrefabUtility.LoadPrefabContents(original);
                try
                {
                    foreach(var c in instance.GetComponentsInChildren<CryptEnemyCombat>(true))UnityEngine.Object.DestroyImmediate(c);
                    foreach(var c in instance.GetComponentsInChildren<CryptReadability>(true))UnityEngine.Object.DestroyImmediate(c);
                    foreach(var c in instance.GetComponentsInChildren<DungeonMerchant.World.CryptDepthSorting>(true))UnityEngine.Object.DestroyImmediate(c);
                    foreach(var group in instance.GetComponentsInChildren<UnityEngine.Rendering.SortingGroup>(true)){group.sortingLayerName="Layer 3";group.sortingOrder=0;}
                    foreach(var renderer in instance.GetComponentsInChildren<SpriteRenderer>(true)){renderer.sortingLayerName="Layer 3";renderer.spriteSortPoint=SpriteSortPoint.Pivot;}
                    var brain=instance.GetComponent<EnemyBrain>();var so=new SerializedObject(brain);
                    so.FindProperty("lootPrefab").objectReferenceValue=null;so.FindProperty("isBoss").boolValue=false;
                    so.FindProperty("deathEffectPrefab").objectReferenceValue=null;so.ApplyModifiedPropertiesWithoutUndo();
                    prefab=PrefabUtility.SaveAsPrefabAsset(instance,path);
                }
                finally{PrefabUtility.UnloadPrefabContents(instance);}
            }
            Color color=region=="Spring"?new Color(.7f,1,.7f):region=="Summer"?new Color(1,.85f,.55f):region=="Autumn"?new Color(1,.6f,.8f):new Color(.6f,.85f,1);
            return new OutdoorEnemyDefinition{id="outdoor_"+id,displayName=name,region=region,materialId=material,prefab=prefab.GetComponent<EnemyBrain>(),attack=attack,elite=elite,
                health=elite?180:attack==OutdoorAttack.Melee?42:30,damage=elite?16:7,experience=elite?35:6,gold=elite?18:4,lootQuantity=elite?5:2,
                range=attack==OutdoorAttack.Melee?1.35f:attack==OutdoorAttack.Projectile?7:6,windup=elite?1.05f:.75f,cooldown=elite?3:2.4f,speed=attack==OutdoorAttack.Charge?2.2f:1.8f,color=color};
        }
    }
}
