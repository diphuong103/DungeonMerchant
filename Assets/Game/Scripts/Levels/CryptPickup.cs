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
        // Mô tả: Khởi tạo vật phẩm/đối tượng trong màn 1: loại (Ấn, vật phẩm, hạt sáng, đài nghỉ, rương, lối ra, vàng), id vật phẩm, số thứ tự.
        //   Ấn, vật phẩm, hạt sáng, vàng được nhặt tự động khi đi qua; đài nghỉ, rương, lối ra phải bấm phím Tương tác.
        public void Initialize(CryptLevelController owner, CryptPickupKind type, string itemId, int number)
        { run = owner; kind = type; item = itemId; index = number; AutoPickup = type == CryptPickupKind.Seal || type == CryptPickupKind.Item || type == CryptPickupKind.Light || type == CryptPickupKind.Gold; }
        // Mô tả: Đặt số lượng (vật phẩm hoặc vàng) nhận được khi nhặt, tối thiểu 1.
        public void SetAmount(int value) => amount = Mathf.Max(1, value);
        // Mô tả: Mỗi frame kiểm tra người chơi có ở gần không (1.2 ô nếu tự nhặt, 2 ô nếu cần bấm phím).
        //   Đối tượng cần tương tác: không dùng được khi đang giao tranh; lối ra chỉ dùng được sau khi thắng; chưa bấm phím thì hiện nhắc phím.
        //   Thực hiện theo loại: nhặt Ấn, thêm vật phẩm/vàng vào túi, hồi ánh sáng, dùng đài nghỉ, mở rương hoặc về Sảnh.
        //   Thành công thì phát âm thanh, hiện gợi ý lần đầu; đài nghỉ/rương bị làm tối đi, các loại khác bị xóa khỏi map.
        private void Update()
        {
            if (taken || run == null || run.Player == null || run.Failed || Time.timeScale <= 0f) return;
            float range = AutoPickup ? 1.2f : 2f;
            if (Vector2.Distance(transform.position, run.Player.position) > range) return;
            if (!AutoPickup)
            {
                if (kind != CryptPickupKind.Exit && run.InEncounter) return;
                if (kind == CryptPickupKind.Exit && !run.Victory) return;
                if (!DungeonMerchant.Core.GameplayInput.InteractionPressed || DungeonMerchant.Core.WorldInputGate.Blocked)
                {
                    if (Time.time >= promptAt)
                    { run.Notify(DungeonMerchant.Core.GameplayInput.InteractionLabel + " " + (kind == CryptPickupKind.Rest ? "Dùng đài nghỉ" : kind == CryptPickupKind.Chest ? "Mở rương cổ" : "Về trang chủ"), 1f); promptAt = Time.time + 1.2f; }
                    return;
                }
            }
            // [TÌM] nhặt vật phẩm màn 1 | mở rương màn 1 | đài nghỉ màn 1
            // [TIM] nhat vat pham man 1 | mo ruong man 1 | dai nghi man 1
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
            DungeonMerchant.UI.FirstTimeHints.Show(kind == CryptPickupKind.Seal ? "crypt-seal" : kind == CryptPickupKind.Light ? "crypt-light"
                : kind == CryptPickupKind.Rest ? "crypt-rest" : kind == CryptPickupKind.Chest ? "chest"
                : kind == CryptPickupKind.Gold ? "pickup-gold" : "pickup-item");
            if (kind == CryptPickupKind.Rest || kind == CryptPickupKind.Chest)
                GetComponent<SpriteRenderer>().color *= 0.5f;
            else Destroy(gameObject);
        }
    }
}
