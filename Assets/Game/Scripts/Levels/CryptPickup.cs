using UnityEngine;
using Cainos.PixelArtTopDown_Basic;

namespace DungeonMerchant.Levels
{
    public enum CryptPickupKind { Seal, Item, Light, Rest, Chest, Exit, Gold }
    public sealed class CryptPickup : MonoBehaviour
    {
        public bool AutoPickup = true;
        private CryptLevelController run;
        private CryptPickupKind kind;
        private string item;
        private int index;
        private int amount = 1;
        private bool taken;
        private float promptAt;
        public void Initialize(CryptLevelController owner, CryptPickupKind type, string itemId, int number)
        { run = owner; kind = type; item = itemId; index = number; AutoPickup = type == CryptPickupKind.Seal || type == CryptPickupKind.Item || type == CryptPickupKind.Light || type == CryptPickupKind.Gold; }
        public void SetAmount(int value) => amount = Mathf.Max(1, value);
        private void Update()
        {
            if (taken || run == null || run.Player == null || run.Failed || Time.timeScale <= 0f) return;
            float range = AutoPickup ? 1.2f : 2f;
            if (Vector2.Distance(transform.position, run.Player.position) > range) return;
            if (!AutoPickup)
            {
                if (kind != CryptPickupKind.Exit && run.InEncounter) return;
                if (kind == CryptPickupKind.Exit && !run.Victory) return;
                if (!DungeonMerchant.Core.GameplayInput.InteractionPressed || HubMenuHotkeys.WorldInputBlocked)
                {
                    if (Time.time >= promptAt)
                    { run.Notify(DungeonMerchant.Core.GameplayInput.InteractionLabel + " " + (kind == CryptPickupKind.Rest ? "Dùng đài nghỉ" : kind == CryptPickupKind.Chest ? "Mở rương cổ" : "Trở về Hub"), 1f); promptAt = Time.time + 1.2f; }
                    return;
                }
            }
            bool success = false;
            switch (kind)
            {
                case CryptPickupKind.Seal: success = run.TakeSeal(index); break;
                case CryptPickupKind.Item:
                    success = run.Inventory.AddItem(item, amount);
                    if (success) run.Notify("Đã nhặt " + name + ".", 2f);
                    if (!success && Time.time >= promptAt) { run.Notify("Túi đầy. Sắp xếp túi để nhặt " + name + ".", 2f); promptAt = Time.time + 3f; }
                    break;
                case CryptPickupKind.Gold:
                    success = run.Inventory.AddGold(amount);
                    if (success) run.Notify("Đã nhận " + amount + " vàng.", 2f);
                    break;
                case CryptPickupKind.Light: run.RechargeLight(); success = true; break;
                case CryptPickupKind.Rest: success = run.UseRest(index); break;
                case CryptPickupKind.Chest: success = run.OpenChest(); break;
                case CryptPickupKind.Exit: run.ReturnToHub(); return;
            }
            if (!success) return;
            taken = true;
            DungeonMerchant.Core.AudioService.Cue(kind == CryptPickupKind.Rest ? "service" : "pickup");
            if (kind == CryptPickupKind.Rest || kind == CryptPickupKind.Chest)
                GetComponent<SpriteRenderer>().color *= 0.5f;
            else Destroy(gameObject);
        }
    }
}
