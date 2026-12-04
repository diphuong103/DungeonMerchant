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

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetInput() { Active = null; escapeFrame = primaryFrame = -1; }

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

        public static float Radius(SpellDefinition def, int level)
        {
            float area = SpellCatalog.GetAreaRadius(def,level);
            if (area > 0f) return area;
            var profile = SkillPresentationCatalog.Current != null ? SkillPresentationCatalog.Current.Find(def.id) : null;
            // Nova's circle marks its burst center; its projectiles continue beyond the circle.
            return profile != null && profile.cast != null && profile.cast.IsValid ? profile.cast.width * 0.5f : 1.5f;
        }

        public void SetTarget(Vector2 point)
        {
            TargetPoint = point;
            TargetValid = CanPlaceAt(point,out string reason); InvalidReason = reason;
            if (indicator != null) indicator.Show(point,transform.position,CastRange,TargetValid);
        }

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

        public void Cancel()
        {
            SelectedSlot = -1; selected = null; TargetValid = false;
            if (indicator != null) indicator.gameObject.SetActive(false);
            if (Active == this) Active = null;
        }

        public void CancelFromInput(bool escape = false)
        {
            if (escape) escapeFrame = Time.frameCount;
            primaryFrame = Time.frameCount;
            Cancel();
        }

        private void OnDisable() { Cancel(); }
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

        public bool CanPlaceAt(Vector2 point, out string reason)
        {
            if (float.IsNaN(point.x) || float.IsNaN(point.y) || float.IsInfinity(point.x) || float.IsInfinity(point.y))
            { reason = "Vị trí không hợp lệ"; return false; }
            if (Vector2.Distance(transform.position,point) > CastRange + 0.001f)
            { reason = "Ngoài tầm tung chiêu"; return false; }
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

        private bool Obstructs(Collider2D collider)
        {
            if (collider == null || collider.isTrigger || collider.gameObject.scene != gameObject.scene || collider.transform == transform || collider.transform.IsChildOf(transform)) return false;
            if (collider.attachedRigidbody != null && collider.attachedRigidbody.bodyType != RigidbodyType2D.Static) return false;
            foreach (var behaviour in collider.GetComponentsInParent<MonoBehaviour>()) if (behaviour is IDamageable) return false;
            return true;
        }

        private void CacheFloors()
        {
            floorsCached = true; floors.Clear();
            var fallback = new List<Tilemap>();
            foreach (var map in FindObjectsByType<Tilemap>(FindObjectsSortMode.None))
            {
                if (!map.gameObject.activeInHierarchy || map.gameObject.scene != gameObject.scene) continue;
                string name = map.name;
                if (name.IndexOf("Wall",StringComparison.OrdinalIgnoreCase)>=0 || name.IndexOf("Cliff",StringComparison.OrdinalIgnoreCase)>=0 || name.IndexOf("Border",StringComparison.OrdinalIgnoreCase)>=0) continue;
                if (name.IndexOf("Grass",StringComparison.OrdinalIgnoreCase)>=0) floors.Add(map);
                else if (name.IndexOf("Floor",StringComparison.OrdinalIgnoreCase)>=0 || name.IndexOf("Ground",StringComparison.OrdinalIgnoreCase)>=0) fallback.Add(map);
            }
            if (floors.Count == 0) floors.AddRange(fallback);
        }

        public bool PointerOverUI()
        {
            if (EventSystem.current == null) return false;
            uiHits.Clear();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=MousePosition()},uiHits);
            return uiHits.Exists(hit => hit.module is UnityEngine.UI.GraphicRaycaster);
        }

        private Vector2 ReadMouseWorld()
        {
            var camera = Camera.main;
            if (camera == null) return transform.position;
            Vector3 mouse = MousePosition(); mouse.z = Mathf.Abs(camera.transform.position.z-transform.position.z);
            return camera.ScreenToWorldPoint(mouse);
        }
        private static Vector2 MousePosition()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
#else
            return Input.mousePosition;
#endif
        }
        private static bool LeftPressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetMouseButtonDown(0);
#else
            return false;
#endif
        }
        private static bool RightPressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
                return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetMouseButtonDown(1);
#else
            return false;
#endif
        }
        private static bool EscapePressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }
        private void OnGUI()
        {
            if (!IsTargeting || Time.timeScale <= 0f || HubMenuHotkeys.WorldInputBlocked) return;
            if (hintStyle == null) hintStyle = new GUIStyle(GUI.skin.box){fontSize=16,alignment=TextAnchor.MiddleCenter,richText=true};
            string title = selected.name + " · Chuột trái: tung chiêu | Chuột phải / Esc: hủy";
            string detail = TargetValid ? selected.castType == "RadialNova" ? "Chọn tâm phát nổ; cầu lửa tỏa ra ngoài vòng" : "Chọn vùng tác dụng" : "<color=#FF7777>"+InvalidReason+"</color>";
            float width = Mathf.Min(680f,Screen.width-20f);
            GUI.Box(new Rect((Screen.width-width)*0.5f,Screen.height-120f,width,55f),title+"\n"+detail,hintStyle);
        }
    }
}
