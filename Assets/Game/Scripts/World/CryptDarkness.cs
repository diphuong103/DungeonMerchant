using UnityEngine;
using UnityEngine.Rendering;

namespace DungeonMerchant.World
{
    // A multiplicative camera mask also darkens unlit sprites, enemy bars and world VFX.
    // Screen Space Overlay canvases render afterward, so HUD and menus stay readable.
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
        [SerializeField, Range(0f, 1f)] private float darkness = 1f;
        [SerializeField, Range(0f, 0.2f)] private float ambientVisibility;

        private readonly Vector4[] positions = new Vector4[MaxLights];
        private readonly Vector4[] colors = new Vector4[MaxLights];
        private readonly Vector4[] ends = new Vector4[MaxLights];
        private Camera view;
        private Material instanceMaterial;
        private Mesh mesh;
        private MeshRenderer maskRenderer;
        private GameObject mask;
        public float Darkness => darkness;
        public float PlayerRadius => playerRadius;
        public void SetDarkness(float amount) { darkness = Mathf.Clamp01(amount); }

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
        }

        private void OnPreCull()
        {
            if (instanceMaterial == null || maskRenderer == null) return;
            maskRenderer.enabled = darkness > 0f;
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
            AddSkillLights(ref count, halfWidth, halfHeight, true);
            AddSkillLights(ref count, halfWidth, halfHeight, false);
            instanceMaterial.SetInt("_LightCount", count);
            instanceMaterial.SetVectorArray("_LightPositions", positions);
            instanceMaterial.SetVectorArray("_LightColors", colors);
            instanceMaterial.SetVectorArray("_LightEnds", ends);
            instanceMaterial.SetFloat("_Darkness", darkness);
            instanceMaterial.SetFloat("_AmbientVisibility", ambientVisibility);
        }

        private void AddLight(ref int count, Vector2 position, float radius, Color color, float intensity, float softness)
        {
            positions[count] = new Vector4(position.x, position.y, radius, softness);
            colors[count] = new Vector4(color.r, color.g, color.b, intensity);
            ends[count] = new Vector4(position.x, position.y, 0f, 0f);
            count++;
        }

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

        private void OnDisable()
        {
            if (maskRenderer != null) maskRenderer.enabled = false;
            Release(mask); Release(mesh); Release(instanceMaterial);
            mask = null; mesh = null; instanceMaterial = null; maskRenderer = null;
        }

        private static void Release(Object resource)
        {
            if (resource == null) return;
            if (Application.isPlaying) Destroy(resource); else DestroyImmediate(resource);
        }
    }
}
