using UnityEngine;
using UnityEngine.Rendering;

namespace DungeonMerchant.World
{
    // A multiplicative camera mask also darkens unlit sprites, enemy bars and world VFX.
    // Screen Space Overlay canvases render afterward, so HUD and menus stay readable.
    // [TÌM] bóng tối màn 1 | ánh sáng màn 1
    // [TIM] bong toi man 1 | anh sang man 1
    // [BC-LIGHT] Bóng tối Hầm mộ: lớp phủ tối có vùng sáng quanh người chơi và các nguồn sáng; bán kính sáng giảm dần, nhặt đốm sáng để nới rộng.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class CryptDarkness : MonoBehaviour
    {
        private const int MaxLights = 64;
        [SerializeField] private Material darknessMaterial;
        [SerializeField] private Transform player;
        [SerializeField] private CryptLightSource[] lightSources;
        [SerializeField, Min(0.1f)] private float playerRadius = 3.4f;
        [SerializeField] private Vector2 playerOffset = new Vector2(0f, 0.25f);
        [SerializeField, Range(0.05f, 0.8f)] private float edgeSoftness = 0.24f;
        [SerializeField, Range(0f, 1f), Tooltip("Dark overlay opacity; 0.65 keeps the unlit map faintly visible.")]
        private float darkness = 0.65f;
        [SerializeField, Range(0f, 0.2f)] private float ambientVisibility;

        [Header("Testing")]
        [SerializeField, Tooltip("Show the map at full brightness while testing. Uncheck to restore the configured darkness. Takes effect in Play Mode.")]
        private bool fullBrightForTesting;

        private readonly Vector4[] positions = new Vector4[MaxLights];
        private readonly Vector4[] colors = new Vector4[MaxLights];
        private readonly Vector4[] ends = new Vector4[MaxLights];
        private Camera view;
        private Material instanceMaterial;
        private Mesh mesh;
        private MeshRenderer maskRenderer;
        private GameObject mask;
        private Texture2D sightTexture;
        private readonly Color[] sightSamples = new Color[256];
        private float nextSightUpdate;
        // Mô tả: Độ tối hiện tại của màn hầm mộ (0 = sáng, 1 = tối hoàn toàn).
        public float Darkness => darkness;
        // Mô tả: Bán kính vùng sáng quanh người chơi.
        public float PlayerRadius => playerRadius;
        // Mô tả: Đặt độ tối (kẹp 0..1).
        public void SetDarkness(float amount) { darkness = Mathf.Clamp01(amount); }
        // Mô tả: Đặt bán kính sáng quanh người chơi (tối thiểu 0.1); CryptLevelController gọi khi đèn hao dần/được nạp.
        public void SetPlayerRadius(float radius) { playerRadius = Mathf.Max(0.1f, radius); }

        // Mô tả: Chỉ chạy khi Play: yêu cầu material bóng tối và camera orthographic.
        //   Tạo bản sao material, mesh quad và GameObject mặt nạ con của camera, đặt ở sorting layer cuối/order cao nhất để phủ toàn màn hình.
        //   Đăng ký sự kiện beginCameraRendering để cập nhật mặt nạ mỗi khung hình (URP).
        private void OnEnable()
        {
            if (!Application.isPlaying) return;
            view = GetComponent<Camera>();
            if (darknessMaterial == null || !view.orthographic)
            {
                Debug.LogError("Crypt darkness requires its material and an orthographic camera.", this);
                return;
            }
            instanceMaterial = new Material(darknessMaterial) { hideFlags = HideFlags.HideAndDontSave };
            mesh = new Mesh { name = "Crypt darkness quad", hideFlags = HideFlags.HideAndDontSave };
            mesh.vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();
            mask = new GameObject("Crypt Darkness Mask", typeof(MeshFilter), typeof(MeshRenderer))
                { hideFlags = HideFlags.HideAndDontSave, layer = gameObject.layer };
            mask.transform.SetParent(transform, false);
            mask.GetComponent<MeshFilter>().sharedMesh = mesh;
            maskRenderer = mask.GetComponent<MeshRenderer>();
            maskRenderer.sharedMaterial = instanceMaterial;
            maskRenderer.shadowCastingMode = ShadowCastingMode.Off;
            maskRenderer.receiveShadows = false;
            var layers = SortingLayer.layers;
            maskRenderer.sortingLayerID = layers[layers.Length - 1].id;
            maskRenderer.sortingOrder = short.MaxValue;
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
        }

        // Mô tả: Với Built-in pipeline (không có SRP): cập nhật mặt nạ bóng tối trước khi camera vẽ.
        private void OnPreCull()
        {
            if (GraphicsSettings.currentRenderPipeline == null) UpdateMask();
        }

        // Mô tả: Với URP/SRP: chỉ cập nhật mặt nạ khi đúng camera này bắt đầu render.
        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            if (camera == view && GraphicsSettings.currentRenderPipeline != null) UpdateMask();
        }

        // Mô tả: Cập nhật mặt nạ bóng tối mỗi khung hình: phóng quad phủ kín khung nhìn camera.
        //   Gom tối đa 64 nguồn sáng: quanh người chơi, đuốc/đèn trong cảnh (CryptLightSource), điểm dễ nhìn (CryptReadability), ánh sáng kỹ năng/đạn phép.
        //   Bỏ qua nguồn sáng ngoài màn hình; đẩy mảng vị trí/màu/đuôi sáng, độ tối, tầm nhìn môi trường vào shader rồi cập nhật mặt nạ tầm nhìn.
        private void UpdateMask()
        {
            if (instanceMaterial == null || maskRenderer == null) return;
            bool showFullBright = false;
#if UNITY_EDITOR
            showFullBright = fullBrightForTesting;
#endif
            maskRenderer.enabled = !showFullBright && darkness > 0f;
            if (!maskRenderer.enabled) return;
            float halfHeight = view.orthographicSize, halfWidth = halfHeight * view.aspect;
            mask.transform.localPosition = new Vector3(0f, 0f, view.nearClipPlane + 0.1f);
            mask.transform.localScale = new Vector3(halfWidth * 2.01f, halfHeight * 2.01f, 1f);
            int count = 0;
            if (player != null && player.gameObject.activeInHierarchy)
                AddLight(ref count, (Vector2)player.position + playerOffset, playerRadius, Color.white, 1f, edgeSoftness);
            if (lightSources != null)
                foreach (var light in lightSources)
                {
                    if (light == null || !light.isActiveAndEnabled || light.gameObject.scene != gameObject.scene) continue;
                    Vector2 p = light.Position;
                    if (Mathf.Abs(p.x - view.transform.position.x) > halfWidth + light.Radius
                        || Mathf.Abs(p.y - view.transform.position.y) > halfHeight + light.Radius) continue;
                    if (count >= MaxLights) break;
                    AddLight(ref count, p, light.Radius, light.Tint, light.Intensity, light.EdgeSoftness);
                }
            // Keep fixtures stable during dense casts, then prioritize flight over impact lights.
            foreach (var light in DungeonMerchant.Levels.CryptReadability.Active)
            {
                if (count >= MaxLights) break;
                if (light == null || !light.isActiveAndEnabled || light.gameObject.scene != gameObject.scene) continue;
                Vector2 p = light.transform.position;
                if (Mathf.Abs(p.x - view.transform.position.x) <= halfWidth + light.Radius
                    && Mathf.Abs(p.y - view.transform.position.y) <= halfHeight + light.Radius)
                    AddLight(ref count, p, light.Radius, Color.white, 1f, 0.35f);
            }
            AddSkillLights(ref count, halfWidth, halfHeight, true);
            AddSkillLights(ref count, halfWidth, halfHeight, false);
            instanceMaterial.SetInt("_LightCount", count);
            instanceMaterial.SetVectorArray("_LightPositions", positions);
            instanceMaterial.SetVectorArray("_LightColors", colors);
            instanceMaterial.SetVectorArray("_LightEnds", ends);
            instanceMaterial.SetFloat("_Darkness", darkness);
            instanceMaterial.SetFloat("_AmbientVisibility", ambientVisibility);
            UpdateSight();
        }

        // Mô tả: Tạo mặt nạ tầm nhìn (chặn sáng sau tường): cứ 0.075s bắn 256 tia quanh người chơi.
        //   Độ dài mỗi tia lấy từ CryptLevelController.LightSightLength (tối đa 50), ghi vào texture 256x1 cho shader dùng.
        private void UpdateSight()
        {
            var run = DungeonMerchant.Levels.CryptLevelController.Instance;
            if (run == null || run.Player == null) { instanceMaterial.SetFloat("_HasSightMask", 0f); return; }
            if (sightTexture == null)
            {
                sightTexture = new Texture2D(256, 1, TextureFormat.RFloat, false, true)
                    { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat, hideFlags = HideFlags.HideAndDontSave };
                instanceMaterial.SetTexture("_SightDistances", sightTexture);
            }
            if (Time.unscaledTime >= nextSightUpdate)
            {
                nextSightUpdate = Time.unscaledTime + 0.075f;
                Vector2 origin = run.Player.position;
                for (int i = 0; i < sightSamples.Length; i++)
                {
                    float angle = i * Mathf.PI * 2f / sightSamples.Length;
                    float length = run.LightSightLength(origin, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), 50f);
                    sightSamples[i] = new Color(length, 0f, 0f, 1f);
                }
                sightTexture.SetPixels(sightSamples); sightTexture.Apply(false);
                instanceMaterial.SetVector("_SightOrigin", new Vector4(origin.x, origin.y, 0f, 0f));
            }
            instanceMaterial.SetFloat("_HasSightMask", 1f);
        }

        // Mô tả: Thêm một nguồn sáng vào mảng gửi shader: vị trí + bán kính + độ mềm viền, màu + cường độ, điểm cuối (mặc định trùng vị trí).
        private void AddLight(ref int count, Vector2 position, float radius, Color color, float intensity, float softness)
        {
            positions[count] = new Vector4(position.x, position.y, radius, softness);
            colors[count] = new Vector4(color.r, color.g, color.b, intensity);
            ends[count] = new Vector4(position.x, position.y, 0f, 0f);
            count++;
        }

        // Mô tả: Thêm ánh sáng của kỹ năng (SkillLightEmitter) đang hoạt động, lọc theo loại đạn hoặc không phải đạn.
        //   Đạn phép có vệt sáng: điểm cuối (TrailEnd) được ghi vào mảng ends để shader vẽ thành dải sáng.
        private void AddSkillLights(ref int count, float halfWidth, float halfHeight, bool projectiles)
        {
            foreach (var light in SkillLightEmitter.Active)
            {
                if (count >= MaxLights) break;
                if (light == null || !light.isActiveAndEnabled || light.IsProjectile != projectiles
                    || light.gameObject.scene != gameObject.scene || light.Intensity <= 0f) continue;
                Vector2 head = light.Position, tail = light.TrailEnd;
                float margin = light.Radius + Vector2.Distance(head, tail);
                if (Mathf.Abs(head.x - view.transform.position.x) > halfWidth + margin
                    || Mathf.Abs(head.y - view.transform.position.y) > halfHeight + margin) continue;
                AddLight(ref count, head, light.Radius, light.Tint, light.Intensity, 0.65f);
                ends[count - 1] = new Vector4(tail.x, tail.y, 0f, 0f);
            }
        }

        // Mô tả: Hủy đăng ký sự kiện render, tắt và giải phóng mặt nạ, mesh, material, texture tầm nhìn đã tạo.
        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
            if (maskRenderer != null) maskRenderer.enabled = false;
            Release(mask); Release(mesh); Release(instanceMaterial); Release(sightTexture);
            sightTexture = null;
            mask = null; mesh = null; instanceMaterial = null; maskRenderer = null;
        }

        // Mô tả: Hủy một tài nguyên Unity: Destroy khi đang Play, DestroyImmediate khi ở Editor.
        private static void Release(Object resource)
        {
            if (resource == null) return;
            if (Application.isPlaying) Destroy(resource); else DestroyImmediate(resource);
        }
    }
}
