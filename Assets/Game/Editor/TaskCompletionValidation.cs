using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DungeonMerchant.Player;
using FourSeasonsWorld;
using UnityEditor;
using UnityEngine;

public static class TaskCompletionValidation
{
    [Serializable] public sealed class Report { public bool passed; public string error; public List<string> checks=new List<string>(); }
    private static Report report;
    static void Check(bool condition,string message) {if(!condition)throw new InvalidOperationException(message);report.checks.Add(message);}
    static void Awake(Component component) => component.GetType().GetMethod("Awake",BindingFlags.Instance|BindingFlags.NonPublic)?.Invoke(component,null);
    [MenuItem("Dungeon Merchant/Validation/Validate Pending Task Implementation")]
    public static void Run()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Run in Edit Mode");
        report=new Report();
        var db=Resources.Load<PlayerSaveSettings>("PlayerSaveSettings").ItemDatabase;
        var intKeys=new List<string>{"DungeonMerchant.Player.TotalExperience.v1","DungeonMerchant.Player.SpentSkillPoints.v1"};
        foreach(var item in db.Items){intKeys.Add("DungeonMerchant.Durability."+item.ItemId);intKeys.Add("DungeonMerchant.MaxDurability."+item.ItemId);}
        var oldInts=intKeys.ToDictionary(k=>k,k=>new KeyValuePair<bool,int>(PlayerPrefs.HasKey(k),PlayerPrefs.GetInt(k)));
        const string allocationKey="DungeonMerchant.Player.StatAllocations.v1";
        bool hadAllocation=PlayerPrefs.HasKey(allocationKey);string allocation=PlayerPrefs.GetString(allocationKey);
        var fixture=new GameObject("Pending tasks validation fixture");GameObject forageObject=null;
        var playerField=typeof(FSForageable).GetField("playerT",BindingFlags.Static|BindingFlags.NonPublic);
        object oldPlayer=playerField.GetValue(null);
        try
        {
            var inv=fixture.AddComponent<PlayerInventory>();inv.Initialize();inv.EnsureCapacity(100);
            var stats=fixture.AddComponent<PlayerStats>();stats.Initialize();
            var eq=fixture.GetComponent<PlayerEquipment>();Awake(eq);
            stats.RestoreSavedState(0,0,100,50);
            inv.RestoreStacks(new List<InventoryStack>());inv.AddGold(100000);
            for(int n=101;n<=110;n++)inv.AddItem("I"+n,100);
            for(int n=142;n<=149;n++)inv.AddItem("I"+n,100);
            var recipes=CraftingRecipeCatalog.Recipes;
            Check(recipes.Count==38,"38 recipes including thirteen accessories");
            Check(recipes.Select(r=>r.outputItemId).Distinct().Count()==38,"Recipe outputs are unique");
            foreach(var r in recipes){Check(db.Get(r.outputItemId)!=null,"Output exists: "+r.outputItemId);foreach(var ingredient in r.ingredients)Check(db.Get(ingredient.itemId)!=null,"Material exists: "+ingredient.itemId);}
            var high=recipes.First(r=>r.outputItemId=="I114");int gold=inv.Gold, wood=inv.CountOf("I101");
            Check(!CraftingRecipeCatalog.TryCraft(high,inv,null,out _) && inv.Gold==gold && inv.CountOf("I101")==wood,"Locked craft consumes no resources");
            Check(CraftingRecipeCatalog.GetMaxCraftable(high,inv)==0,"Locked recipe max quantity is zero");
            var basic=recipes.First(r=>r.outputItemId=="I111");
            Check(CraftingRecipeCatalog.TryCraft(basic,inv,null,2,out _) && inv.CountOf("I111")==2,"Level one batch crafting works");
            var progression=JsonUtility.FromJson<PlayerProgressionTable>(Resources.Load<TextAsset>("PlayerProgression").text);
            var row=progression.levels.Last();stats.RestoreSavedState(row.TotalEXP,0,row.MaxHP,row.MaxMana);
            foreach(var r in recipes.Where(r=>int.Parse(r.outputItemId.Substring(1))>=136))Check(CraftingRecipeCatalog.TryCraft(r,inv,null,out _),"Craft accessory "+r.outputItemId);
            var book=fixture.AddComponent<PlayerSpellbook>();book.Initialize();
            Check(SpellCatalog.Spells.Count(s=>book.IsLearned(s.id))==4,"Fresh spellbook has only four starter spells");
            Check(!book.IsLearned("shadow_bolt") && book.TryLearnOrUpgrade("shadow_bolt",inv,stats,null,out _),"Learn locked spell using materials and gold");
            Check(book.TryLearnOrUpgrade("shadow_bolt",inv,stats,null,out _) && book.GetSpellLevel("shadow_bolt")==2,"Upgrade learned spell");
            var armor=db.Get("I119");inv.AddItem(armor);Check(eq.TryEquip(armor.ItemId),"Equip armor");
            eq.RestoreFullMaxDurability(armor);eq.ConsumeArmorDurability(20);
            int maxBefore=eq.GetMaxDurability(armor);
            Check(ForgeEnhancementCatalog.TryRepair(armor,inv,eq,out _,null),"Repair worn armor");
            Check(eq.GetMaxDurability(armor)<maxBefore && eq.GetDurability(armor)==eq.GetMaxDurability(armor),"Repair lowers maximum and fills current durability");
            Check(ForgeEnhancementCatalog.TryEnhance(armor,inv,eq,null,out _),"Enhance repaired armor");
            Check(eq.GetMaxDurability(armor)==armor.Durability && eq.GetDurability(armor)==armor.Durability,"Enhancement restores original maximum durability");
            eq.ConsumeArmorDurability(armor.Durability);
            Check(eq.GetDurability(armor)==0 && eq.DefenseBonus==0,"Broken armor contributes no equipment stats");
            Check(ForgeEnhancementCatalog.TryRepair(armor,inv,eq,out _,null) && eq.DefenseBonus>0,"Broken armor can be repaired and regains its stats");
            var discovery=fixture.AddComponent<SeasonalDiscoveryProgress>();
            discovery.Restore(new List<string>{"Spring","Winter","Spring","bad-id"});
            Check(discovery.Capture().Count==2,"Discovery filters duplicate and unknown IDs");
            var data=new PlayerSaveData { discoveredRegions=discovery.Capture(),spells=book.CaptureSpells(),equippedSpells=book.CaptureEquippedSlots(),enhancements=eq.CaptureEnhancements(),durabilities=eq.CaptureDurabilities() };
            var restored=JsonUtility.FromJson<PlayerSaveData>(JsonUtility.ToJson(data));
            discovery.Restore(restored.discoveredRegions);book.Restore(restored.spells,restored.equippedSpells);eq.RestoreEnhancements(restored.enhancements);eq.RestoreDurabilities(restored.durabilities);
            Check(discovery.Contains("Winter") && book.GetSpellLevel("shadow_bolt")==2 && eq.GetEnhancementLevel(armor)==1,"Save schema roundtrip preserves discovery, spells and forge state");
            discovery.Restore(JsonUtility.FromJson<PlayerSaveData>("{\"version\":1}").discoveredRegions);
            Check(discovery.Capture().Count==0,"Old v1 saves accept missing discovery field");
            discovery.Restore(new List<string>{"Spring","Summer","Autumn","Winter"});
            var quests=fixture.AddComponent<PlayerQuestLog>();Awake(quests);
            Check(quests.IsReady && quests.Definitions.Count==27,"27 quest definitions load");
            Check(quests.Accept("side_four_seasons") && quests.AreAllObjectivesComplete("side_four_seasons"),"Exploration quest recognizes previously discovered regions");
            forageObject=new GameObject("Test forage");var forage=forageObject.AddComponent<FSForageable>();forage.itemId="crimberry";forage.amount=3;forage.showPopup=false;
            playerField.SetValue(null,fixture.transform);fixture.transform.position=forageObject.transform.position=Vector3.zero;
            var full=new List<InventoryStack>();var potion=db.Get("I127");for(int i=0;i<inv.Capacity;i++)full.Add(new InventoryStack(potion,potion.MaxStack));inv.RestoreStacks(full);
            Check(!forage.Harvest() && forage.CanHarvest,"Full bag does not consume forage node");
            inv.RestoreStacks(new List<InventoryStack>());
            Check(forage.Harvest() && inv.CountOf("I107")==3 && !forage.CanHarvest,"Forage adds authored item exactly once");
            Check(!forage.Harvest() && inv.CountOf("I107")==3,"Depleted forage cannot duplicate rewards");
            var map=fixture.AddComponent<SeasonalMinimap>();
            Check(map.WorldToUV(new Vector2(-101,-97))==Vector2.zero && map.WorldToUV(new Vector2(99,103))==Vector2.one,"Minimap corners match actual 200-unit scene bounds");
            Check(SeasonalDiscoveryProgress.InSafeHub(Vector2.zero) && !SeasonalDiscoveryProgress.InSafeHub(new Vector2(50,50)),"Safe Hub boundaries exclude outdoor regions");
            var layout=SeasonalPackPlacer.GetLayout();SeasonalPackPlacer.ResolveAndValidate(layout,false);
            Check(layout.placements.Count==177,"All 177 seasonal placements validate");
            Check(Directory.GetFiles(SeasonalPackSetupTool.PrefabRoot,"*.prefab",SearchOption.AllDirectories).Length==69,"All 69 seasonal prefabs exist");
            report.passed=true;
        }
        catch(Exception e){report.error=e.ToString();Debug.LogError(e);}
        finally
        {
            if(forageObject!=null)UnityEngine.Object.DestroyImmediate(forageObject);UnityEngine.Object.DestroyImmediate(fixture);
            playerField.SetValue(null,oldPlayer);
            foreach(var entry in oldInts){if(entry.Value.Key)PlayerPrefs.SetInt(entry.Key,entry.Value.Value);else PlayerPrefs.DeleteKey(entry.Key);}
            if(hadAllocation)PlayerPrefs.SetString(allocationKey,allocation);else PlayerPrefs.DeleteKey(allocationKey);PlayerPrefs.Save();
            Directory.CreateDirectory("Artifacts/TaskCompletion");File.WriteAllText("Artifacts/TaskCompletion/validation.json",JsonUtility.ToJson(report,true));
        }
        Debug.Log("Pending task validation: "+report.passed+"; checks: "+report.checks.Count);
    }
}
