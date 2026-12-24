using System;
using System.Collections.Generic;
using Cainos.PixelArtTopDown_Basic;
using DungeonMerchant.Combat;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Tilemaps;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DungeonMerchant.Player
{
    // [TÌM] chọn vùng kỹ năng
    // [TIM] chon vung ky nang
    // [BC-SKILL] Chọn vị trí trên mặt đất cho kỹ năng vùng (hiện vòng ngắm, xác nhận bằng chuột).
    [DefaultExecutionOrder(-200)]
    public sealed class PlayerGroundTargeting : MonoBehaviour
    {
        public const float CastRange = 6.5f;
        public static PlayerGroundTargeting Active { get; private set; }
        private static int escapeFrame = -1, primaryFrame = -1;
        public static bool EscapeConsumedThisFrame => escapeFrame == Time.frameCount;
        public static bool BlocksPrimaryAttack => Active != null && Active.IsTargeting || primaryFrame == Time.frameCount;
        public static bool BlocksSecondaryAttack => BlocksPrimaryAttack;
        public bool IsTargeting => SelectedSlot >= 0;
        public int SelectedSlot { get; private set; } = -1;
        public Vector2 TargetPoint { get; private set; }
        public bool TargetValid { get; private set; }
        public string InvalidReason { get; private set; }
        private PlayerSkillCaster caster;
        private SpellDefinition selected;
        private int selectedLevel;
        private SkillTargetIndicator indicator;
        private readonly List<Tilemap> floors = new List<Tilemap>();
        private readonly List<RaycastResult> uiHits = new List<RaycastResult>();
        private bool floorsCached;
        private GUIStyle hintStyle;

        // Mô tả: Reset trạng thái tĩnh khi vào Play (hỗ trợ tắt Domain Reload): bỏ phiên ngắm hiện tại và các cờ khung hình.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetInput() { Active = null; escapeFrame = primaryFrame = -1; }

        // Mô tả: Bắt đầu chế độ ngắm mặt đất cho kỹ năng ở ô 'slot' (chỉ áp dụng kỹ năng chọn vị trí).
        //   Hủy phiên ngắm khác nếu có, tạo/bật vòng chỉ thị (SkillTargetIndicator) theo bán kính và màu kỹ năng, đặt mục tiêu theo chuột.
        public bool Begin(int slot, SpellDefinition def, int level)
        {
            if (!SpellCatalog.IsGroundTargeted(def)) return false;
            if (Active != null && Active != this) Active.Cancel();
            caster = GetComponent<PlayerSkillCaster>();
            selected = def; selectedLevel = level; SelectedSlot = slot; Active = this;
            if (indicator == null)
            {
                var go = new GameObject("Skill Target Indicator"); go.transform.SetParent(transform,false);
                indicator = go.AddComponent<SkillTargetIndicator>();
            }
            indicator.gameObject.SetActive(true);
            indicator.Configure(Radius(def,level),def.GetAccentColor(),GetComponent<SpriteRenderer>());
            SetTarget(ReadMouseWorld());
            return true;
        }

        // Mô tả: Bán kính vùng tác dụng của kỹ năng theo cấp; nếu không có thì lấy nửa bề rộng hiệu ứng cast, mặc định 1.5.
        public static float Radius(SpellDefinition def, int level)
        {
            float area = SpellCatalog.GetAreaRadius(def,level);
            if (area > 0f) return area;
            var profile = SkillPresentationCatalog.Current != null ? SkillPresentationCatalog.Current.Find(def.id) : null;
            // Nova's circle marks its burst center; its projectiles continue beyond the circle.
            return profile != null && profile.cast != null && profile.cast.IsValid ? profile.cast.width * 0.5f : 1.5f;
        }

        // Mô tả: Đặt điểm ngắm, kiểm tra hợp lệ (CanPlaceAt) và cập nhật vòng chỉ thị (xanh/đỏ) cùng tầm tung chiêu.
        public void SetTarget(Vector2 point)
        {
            TargetPoint = point;
            TargetValid = CanPlaceAt(point,out string reason); InvalidReason = reason;
            if (indicator != null) indicator.Show(point,transform.position,CastRange,TargetValid);
        }

        // Mô tả: Xác nhận tung chiêu tại điểm: kiểm tra kỹ năng ở ô vẫn là kỹ năng đang ngắm và cùng cấp (nếu khác thì hủy).
        //   Điểm hợp lệ thì gọi PlayerSkillCaster.TryCastSkillAt rồi thoát chế độ ngắm.
        //   Đánh dấu primaryFrame để cú click này không kích hoạt đòn đánh thường.
        public bool ConfirmAt(Vector2 point)
        {
            if (!IsTargeting || caster == null) return false;
            primaryFrame = Time.frameCount;
            if (!caster.CanPrepareSkill(SelectedSlot,out var current,out int level) || current.id != selected.id || level != selectedLevel)
            { Cancel(); return false; }
            SetTarget(point);
            if (!TargetValid || !caster.TryCastSkillAt(SelectedSlot,point)) return false;
            Cancel(); return true;
        }

        // Mô tả: Thoát chế độ ngắm: bỏ ô kỹ năng đang chọn, ẩn vòng chỉ thị, xóa Active.
        public void Cancel()
        {
            SelectedSlot = -1; selected = null; TargetValid = false;
            if (indicator != null) indicator.gameObject.SetActive(false);
            if (Active == this) Active = null;
        }

        // Mô tả: Hủy ngắm do người chơi bấm phím; đánh dấu khung hình để Esc không mở menu tạm dừng và chuột không ra đòn đánh.
        public void CancelFromInput(bool escape = false)
        {
            if (escape) escapeFrame = Time.frameCount;
            primaryFrame = Time.frameCount;
            Cancel();
        }

        // Mô tả: Khi component bị tắt thì hủy chế độ ngắm.
        private void OnDisable() { Cancel(); }
        // Mô tả: Mỗi khung hình khi đang ngắm: Esc/chuột phải → hủy.
        //   Game tạm dừng, mất focus hoặc kỹ năng không còn dùng được → hủy.
        //   Cập nhật điểm ngắm theo chuột; bấm xác nhận (không đè lên UI) thì tung chiêu.
        private void Update()
        {
            if (!IsTargeting) return;
            if (EscapePressed() || RightPressed())
            {
                CancelFromInput(EscapePressed()); return;
            }
            if (Time.timeScale <= 0f || !Application.isFocused || caster == null ||
                !caster.CanPrepareSkill(SelectedSlot,out var def,out int level) || def.id != selected.id || level != selectedLevel)
            { Cancel(); return; }
            SetTarget(ReadMouseWorld());
            if (LeftPressed())
            {
                primaryFrame = Time.frameCount;
                if (!PointerOverUI()) ConfirmAt(TargetPoint);
            }
        }

        // Mô tả: Kiểm tra điểm có đặt được kỹ năng không, trả lý do bằng tiếng Việt nếu không:
        //   số không hợp lệ, ngoài tầm 6.5, không phải ô sàn/cỏ, bị vật cản đè lên, hoặc đường từ người chơi tới điểm bị tường chắn.
        public bool CanPlaceAt(Vector2 point, out string reason)
        {
            if (float.IsNaN(point.x) || float.IsNaN(point.y) || float.IsInfinity(point.x) || float.IsInfinity(point.y))
            { reason = "Vị trí không hợp lệ"; return false; }
            if (Vector2.Distance(transform.position,point) > CastRange + 0.001f)
            { reason = "Ngoài tầm tung chiêu"; return false; }
            // Re-scan after a scene change (cached tilemaps destroyed) - stale lists rejected every point.
            if (floorsCached && floors.Exists(f => f == null)) floorsCached = false;
            if (!floorsCached) CacheFloors();
            if (floors.Count > 0 && !floors.Exists(f => f != null && f.HasTile(f.WorldToCell(point))))
            { reason = "Chọn vị trí trên mặt đất"; return false; }
            int mask = Physics2D.GetLayerCollisionMask(gameObject.layer);
            foreach (var hit in Physics2D.OverlapCircleAll(point,0.06f,mask))
                if (Obstructs(hit)) { reason = "Vị trí bị vật cản che chắn"; return false; }
            foreach (var hit in Physics2D.LinecastAll(transform.position,point,mask))
                if (Obstructs(hit.collider)) { reason = "Không thể tung chiêu xuyên vật cản"; return false; }
            reason = null; return true;
        }

        // Mô tả: Collider có tính là vật cản không: bỏ qua trigger, cảnh khác, chính người chơi, vật thể động (Rigidbody không Static) và đối tượng nhận sát thương (IDamageable).
        private bool Obstructs(Collider2D collider)
        {
            if (collider == null || collider.isTrigger || collider.gameObject.scene != gameObject.scene || collider.transform == transform || collider.transform.IsChildOf(transform)) return false;
            if (collider.attachedRigidbody != null && collider.attachedRigidbody.bodyType != RigidbodyType2D.Static) return false;
            foreach (var behaviour in collider.GetComponentsInParent<MonoBehaviour>()) if (behaviour is IDamageable) return false;
            return true;
        }

        // [TÌM] không tung được chiêu vùng | kiểm tra mặt đất
        // [TIM] khong tung duoc chieu vung | kiem tra mat dat
        // Mô tả: Tìm các Tilemap nền trong cảnh: mọi lớp đi được (Grass, Ground, Floor, Paths, Paving, Bridges, Earth…),
        //   bỏ qua tường/vách/viền/va chạm/nước. Trước đây chỉ lấy lớp tên 'Grass' nên đường đi, nền vùng mùa thu… bị báo
        //   "Chọn vị trí trên mặt đất" và không tung được chiêu.
        private void CacheFloors()
        {
            floorsCached = true; floors.Clear();
            string[] blocked = { "Wall", "Cliff", "Border", "Collision", "Water", "Shadow", "Roof" };
            foreach (var map in FindObjectsByType<Tilemap>(FindObjectsSortMode.None))
            {
                if (!map.gameObject.activeInHierarchy || map.gameObject.scene != gameObject.scene) continue;
                string name = map.name; bool skip = false;
                foreach (string word in blocked)
                    if (name.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0) { skip = true; break; }
                var renderer = map.GetComponent<TilemapRenderer>();
                if (!skip && renderer != null && renderer.enabled) floors.Add(map);
            }
        }

        // Mô tả: Chuột có đang nằm trên UI (GraphicRaycaster) không, để click vào nút không bị hiểu là tung chiêu.
        public bool PointerOverUI()
        {
            if (EventSystem.current == null) return false;
            uiHits.Clear();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=MousePosition()},uiHits);
            return uiHits.Exists(hit => hit.module is UnityEngine.UI.GraphicRaycaster);
        }

        // Mô tả: Đổi vị trí chuột trên màn hình sang tọa độ thế giới qua Camera.main (không có camera thì trả vị trí người chơi).
        private Vector2 ReadMouseWorld()
        {
            var camera = Camera.main;
            if (camera == null) return transform.position;
            Vector3 mouse = MousePosition(); mouse.z = Mathf.Abs(camera.transform.position.z-transform.position.z);
            return camera.ScreenToWorldPoint(mouse);
        }
        // Mô tả: Vị trí con trỏ trên màn hình lấy từ GameInputService (Input System mới).
        private static Vector2 MousePosition()
        {
            return DungeonMerchant.Core.GameInputService.Pointer;
        }
        // Mô tả: Phím/nút xác nhận mục tiêu (action UI 'ConfirmTarget') vừa được bấm.
        private static bool LeftPressed()
        {
            return DungeonMerchant.Core.GameInputService.UIPressed("ConfirmTarget");
        }
        // Mô tả: Phím/nút hủy mục tiêu (action UI 'CancelTarget') vừa được bấm.
        private static bool RightPressed()
        {
            return DungeonMerchant.Core.GameInputService.UIPressed("CancelTarget");
        }
        // Mô tả: Phím Cancel (Esc) vừa được bấm.
        private static bool EscapePressed()
        {
            return DungeonMerchant.Core.GameInputService.UIPressed("Cancel");
        }
        // Mô tả: Vẽ hộp hướng dẫn cuối màn hình khi đang ngắm: tên kỹ năng, phím tung/hủy theo binding hiện tại,
        //   và mô tả vùng tác dụng hoặc lý do không hợp lệ (chữ đỏ).
        private void OnGUI()
        {
            if (!IsTargeting || Time.timeScale <= 0f || DungeonMerchant.Core.WorldInputGate.Blocked) return;
            // [TÌM] khung gợi ý chọn vùng đè lên hotbar | [TIM] khung goi y chon vung de len hotbar
            // Scaled to the 1080p HUD and drawn above the skill/item hotbar (its top is ~200 px of 1080), never over it.
            float scale = Screen.height / 1080f;
            if (hintStyle == null)
            {
                hintStyle = new GUIStyle(GUI.skin.box){alignment=TextAnchor.MiddleCenter,richText=true};
                var background = new Texture2D(1,1){hideFlags=HideFlags.HideAndDontSave};
                background.SetPixel(0,0,new Color(0.05f,0.04f,0.08f,0.86f)); background.Apply();
                hintStyle.normal.background = background;
                hintStyle.normal.textColor = new Color(1f,0.9f,0.7f,1f);
            }
            hintStyle.fontSize = Mathf.Max(12, Mathf.RoundToInt(19f*scale));
            string title = selected.name + " · " + DungeonMerchant.Core.GameInputService.Label("Gameplay/Attack") + ": tung chiêu | " + DungeonMerchant.Core.GameInputService.Label("Gameplay/WeaponSkill") + " / Esc: hủy";
            string detail = TargetValid ? selected.castType == "RadialNova" ? "Chọn tâm phát nổ; cầu lửa tỏa ra ngoài vòng" : "Chọn vùng tác dụng" : "<color=#FF7777>"+InvalidReason+"</color>";
            float width = Mathf.Min(700f*scale,Screen.width-20f), height = 62f*scale;
            float top = Screen.height - 222f*scale - height;
            GUI.Box(new Rect((Screen.width-width)*0.5f,top,width,height),title+"\n"+detail,hintStyle);
        }
    }
}
