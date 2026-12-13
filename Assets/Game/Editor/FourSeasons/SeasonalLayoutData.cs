using System;
using System.Collections.Generic;
using UnityEngine;

namespace FourSeasonsWorld
{
    [Serializable]
    public sealed class SeasonalPlacement
    {
        public string assetName, season, group;
        public Vector2 position;
        public float scale = 1, clearRadius;
        public bool flipX;
    }

    [CreateAssetMenu(menuName = "Dungeon Merchant/Seasonal Layout")]
    public sealed class SeasonalLayoutData : ScriptableObject
    {
        public List<SeasonalPlacement> placements = new List<SeasonalPlacement>();

        public void PopulateDefaults()
        {
            placements.Clear();
            Buildings("Spring", new[] {"hero_dai_hoa","pavilion","wishing_well","cottage_a","cottage_b","greenhouse","windmill","mushroom_house"},
                new[] {new Vector2(-69,89),new Vector2(-31,72),new Vector2(-36,65),new Vector2(-75,36),new Vector2(-64,37),new Vector2(-71,29),new Vector2(-81,41),new Vector2(-89,54)});
            Buildings("Summer", new[] {"pier_boat","herb_hut","treehouse","stone_circle","watchtower","cottage_a","cottage_b","hero_sun_temple"},
                new[] {new Vector2(41,45),new Vector2(56,33),new Vector2(65,72),new Vector2(17,66),new Vector2(36,51),new Vector2(64,27),new Vector2(73,25),new Vector2(66,86)});
            Buildings("Autumn", new[] {"windmill","granary","forge","bell_tower","cottage_a","cottage_b","witch_house","hero_harvest_altar"},
                new[] {new Vector2(50,-11),new Vector2(61,-13),new Vector2(20,-44),new Vector2(26,-40),new Vector2(31,-48),new Vector2(22,-52),new Vector2(13,-75),new Vector2(68,-68)});
            Buildings("Winter", new[] {"fishing_hut","beacon","cabin_a","cabin_b","wind_shrine","ice_cave","ice_tower","hero_observatory"},
                new[] {new Vector2(-26,-44),new Vector2(-34,-22),new Vector2(-80,-10),new Vector2(-72,-16),new Vector2(-77,-5),new Vector2(-84,-64),new Vector2(-82,-39),new Vector2(-51,-54)});
            placements.Add(new SeasonalPlacement { assetName="FS_L_SakuraAncient", season="Spring",group="Plants",position=new Vector2(-34,94),clearRadius=3 });
            Plants("Spring", new[]{"moon_cherry","cherry_large","cherry_medium","cherry_sapling","wisteria","bellflowers","dandelion","glass_rose"});
            Plants("Summer", new[]{"elder_tree","sun_oak","sun_fruit_tree","giant_fern","sunflower","jade_bamboo","lake_reeds","firefly_mushroom"});
            Plants("Autumn", new[]{"ginkgo","maple_red","maple_gold","oak_amber","haunted_tree","persimmon_lantern","wheat","pumpkin_vine"});
            Plants("Winter", new[]{"pine_large","pine_small","ice_pine","frost_tree","star_tree","holly_bush","snowdrop","ice_crystals"});
        }
        void Buildings(string season, string[] names, Vector2[] points)
        {
            for(int i=0;i<names.Length;i++) placements.Add(new SeasonalPlacement { assetName=season.ToLowerInvariant()+"_building_"+names[i],season=season,group="Buildings",position=points[i],clearRadius=4 });
        }
        void Plants(string season,string[] names)
        {
            var buildings=placements.FindAll(p=>p.season==season && p.group=="Buildings");
            for(int i=0;i<buildings.Count;i++)
                for(int j=0;j<4;j++)
                    placements.Add(new SeasonalPlacement {assetName=season.ToLowerInvariant()+"_plant_"+names[(i*4+j)%names.Length],season=season,group="Plants",
                        position=buildings[i].position+new Vector2(j%2==0 ? -4.2f : 4.4f, j<2 ? 3.3f : -.8f),flipX=j%2==0,clearRadius=1.2f});
            if(season=="Autumn") for(int i=0;i<16;i++) placements.Add(new SeasonalPlacement {assetName="autumn_plant_wheat",season=season,group="Plants",position=new Vector2(55+i%4*1.4f,-18-i/4*1.3f)});
        }
    }
}
