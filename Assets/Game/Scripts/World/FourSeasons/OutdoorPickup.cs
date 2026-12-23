using UnityEngine;

namespace FourSeasonsWorld
{
    public sealed class OutdoorPickup : MonoBehaviour
    {
        public string itemId;
        public int quantity;
        private OutdoorCampController world;
        private float expiresAt,nextMessage;
        private bool claimed;
        public static OutdoorPickup Create(OutdoorCampController world,Vector2 position,string id,int amount,float displaySeconds=120f)
        {
            var database=Resources.Load<PlayerSaveSettings>("PlayerSaveSettings")?.ItemDatabase;
            var item=database!=null?database.Get(id):null;if(item==null || amount<=0)return null;
            var go=new GameObject("Outdoor loot "+id);go.transform.SetParent(world.transform);go.transform.position=position;
            var sr=go.AddComponent<SpriteRenderer>();sr.sprite=item.Icon;sr.sortingLayerName="Layer 3";sr.sortingOrder=2;
            DungeonMerchant.World.GroundLootVisual.Apply(go,item,amount);
            var pickup=go.AddComponent<OutdoorPickup>();pickup.world=world;pickup.itemId=id;pickup.quantity=amount;pickup.expiresAt=Time.time+Mathf.Max(5f,displaySeconds);return pickup;
        }
        public bool TryCollect(PlayerInventory inventory)
        {
            if(claimed || inventory==null || !inventory.AddItem(itemId,quantity))return false;
            string itemName=inventory.Database!=null && inventory.Database.TryGet(itemId,out ItemData item)?item.ItemName:itemId;
            DungeonMerchant.Core.GameNotifications.Raise($"Đã nhặt {itemName} x{quantity} vào túi.");
            FSFloatingText.Spawn(transform.position+Vector3.up*.35f,"+"+quantity+" "+itemName,
                new Color(.72f,1f,.82f),SortingLayer.NameToID("Layer 3"));
            claimed=true;DungeonMerchant.Core.AudioService.Cue("pickup");DungeonMerchant.UI.FirstTimeHints.Show("pickup-item");Destroy(gameObject);return true;
        }
        void Update()
        {
            if(world==null){Destroy(gameObject);return;}
            if(world.Paused){expiresAt+=Time.deltaTime;return;}
            if(Time.time>=expiresAt){Destroy(gameObject);return;}
            if(world.Player==null || world.PlayerHealth.IsDead || Vector2.Distance(transform.position,world.Player.position)>1.1f)return;
            if(!world.HasSight(transform.position,world.Player.position))return;
            if(!TryCollect(world.Player.GetComponent<PlayerInventory>()) && Time.time>=nextMessage)
            {nextMessage=Time.time+3;FSFloatingText.Spawn(transform.position+Vector3.up,"Túi đồ đầy",Color.yellow,SortingLayer.NameToID("Layer 3"));}
        }
    }
}
