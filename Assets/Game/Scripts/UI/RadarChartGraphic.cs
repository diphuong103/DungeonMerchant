using UnityEngine;
using UnityEngine.UI;

namespace DungeonMerchant.UI
{
    /// <summary>Procedural uGUI spider-web / radar chart for N-axis character stat allocations and pending previews.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class RadarChartGraphic : MaskableGraphic
    {
        [SerializeField, Range(3, 12)] private int axisCount = 6;
        [SerializeField, Range(2, 6)] private int ringCount = 4;
        [SerializeField, Range(0.05f, 0.35f)] private float minVisibleFraction = 0.14f;
        [SerializeField, Min(0.5f)] private float gridLineThickness = 1.6f;
        [SerializeField, Min(1f)] private float outlineThickness = 2.6f;
        [SerializeField, Min(2f)] private float vertexDotRadius = 4.5f;

        [SerializeField] private Color backgroundFillColor = new Color(0.06f, 0.10f, 0.15f, 0.55f);
        [SerializeField] private Color webLineColor = new Color(0.42f, 0.62f, 0.78f, 0.42f);
        [SerializeField] private Color outerRingColor = new Color(0.62f, 0.80f, 0.94f, 0.72f);
        [SerializeField] private Color currentFillColor = new Color(0.22f, 0.74f, 0.97f, 0.36f);
        [SerializeField] private Color currentOutlineColor = new Color(0.56f, 0.90f, 1.0f, 0.95f);
        [SerializeField] private Color previewFillColor = new Color(0.98f, 0.75f, 0.14f, 0.28f);
        [SerializeField] private Color previewOutlineColor = new Color(1.0f, 0.86f, 0.42f, 0.95f);

        private float[] targetCurrent = new float[6];
        private float[] targetPreview = new float[6];
        private float[] displayCurrent = new float[6];
        private float[] displayPreview = new float[6];
        private bool hasPreviewDelta;

        public int AxisCount
        {
            get => Mathf.Max(3, axisCount);
            set
            {
                int clamped = Mathf.Clamp(value, 3, 12);
                if (clamped == axisCount) return;
                axisCount = clamped;
                EnsureArrayLengths(clamped);
                SetVerticesDirty();
            }
        }

        public void SetValues(float[] normalizedCurrent, float[] normalizedPreview, bool immediate = false)
        {
            int count = Mathf.Max(3, axisCount);
            EnsureArrayLengths(count);

            hasPreviewDelta = false;
            for (int i = 0; i < count; i++)
            {
                float cur = normalizedCurrent != null && i < normalizedCurrent.Length ? Mathf.Clamp01(normalizedCurrent[i]) : 0f;
                float pre = normalizedPreview != null && i < normalizedPreview.Length ? Mathf.Clamp01(normalizedPreview[i]) : cur;
                targetCurrent[i] = cur;
                targetPreview[i] = Mathf.Max(cur, pre);
                if (targetPreview[i] > targetCurrent[i] + 0.0001f)
                    hasPreviewDelta = true;

                if (immediate)
                {
                    displayCurrent[i] = targetCurrent[i];
                    displayPreview[i] = targetPreview[i];
                }
            }

            SetVerticesDirty();
        }

        public Vector2 GetAxisDirection(int index)
        {
            int count = Mathf.Max(3, axisCount);
            // Start at top (90 deg) and move clockwise so index 0 = Top, 1 = Top-Right, ...
            float angleRad = (90f - (360f / count) * index) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad));
        }

        private void EnsureArrayLengths(int count)
        {
            if (targetCurrent == null || targetCurrent.Length != count) targetCurrent = new float[count];
            if (targetPreview == null || targetPreview.Length != count) targetPreview = new float[count];
            if (displayCurrent == null || displayCurrent.Length != count) displayCurrent = new float[count];
            if (displayPreview == null || displayPreview.Length != count) displayPreview = new float[count];
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            int count = Mathf.Max(3, axisCount);
            EnsureArrayLengths(count);
            bool dirty = false;
            float t = Mathf.Clamp01(Time.unscaledDeltaTime * 14f);

            for (int i = 0; i < count; i++)
            {
                if (!Mathf.Approximately(displayCurrent[i], targetCurrent[i]))
                {
                    displayCurrent[i] = Mathf.Lerp(displayCurrent[i], targetCurrent[i], t);
                    if (Mathf.Abs(displayCurrent[i] - targetCurrent[i]) < 0.001f)
                        displayCurrent[i] = targetCurrent[i];
                    dirty = true;
                }
                if (!Mathf.Approximately(displayPreview[i], targetPreview[i]))
                {
                    displayPreview[i] = Mathf.Lerp(displayPreview[i], targetPreview[i], t);
                    if (Mathf.Abs(displayPreview[i] - targetPreview[i]) < 0.001f)
                        displayPreview[i] = targetPreview[i];
                    dirty = true;
                }
            }

            if (dirty)
                SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();

            Rect r = rectTransform.rect;
            float maxRadius = Mathf.Min(r.width, r.height) * 0.46f;
            if (maxRadius <= 2f) return;

            Vector2 center = r.center;
            int count = Mathf.Max(3, axisCount);
            EnsureArrayLengths(count);

            Vector2[] dirs = new Vector2[count];
            Vector2[] outerVerts = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                dirs[i] = GetAxisDirection(i);
                outerVerts[i] = center + dirs[i] * maxRadius;
            }

            // 1. Background hexagon fill
            AddPolygonFill(vh, center, outerVerts, backgroundFillColor);

            // 2. Concentric spider-web rings
            int rings = Mathf.Max(2, ringCount);
            Vector2[] ringVerts = new Vector2[count];
            for (int ring = 1; ring <= rings; ring++)
            {
                float frac = (float)ring / rings;
                Color ringCol = ring == rings ? outerRingColor : webLineColor;
                float thickness = ring == rings ? gridLineThickness * 1.2f : gridLineThickness;
                for (int i = 0; i < count; i++)
                    ringVerts[i] = center + dirs[i] * (maxRadius * frac);
                AddPolygonOutline(vh, ringVerts, thickness, ringCol);
            }

            // 3. Radial spokes from center to vertices
            for (int i = 0; i < count; i++)
                AddLineSegment(vh, center, outerVerts[i], gridLineThickness, webLineColor);

            // 4. Preview stat polygon (gold) if player is staging points
            if (hasPreviewDelta)
            {
                Vector2[] previewVerts = new Vector2[count];
                for (int i = 0; i < count; i++)
                {
                    float frac = Mathf.Lerp(minVisibleFraction, 1f, Mathf.Clamp01(displayPreview[i]));
                    previewVerts[i] = center + dirs[i] * (maxRadius * frac);
                }
                AddPolygonFill(vh, center, previewVerts, previewFillColor);
                AddPolygonOutline(vh, previewVerts, outlineThickness, previewOutlineColor);
                for (int i = 0; i < count; i++)
                {
                    if (targetPreview[i] > targetCurrent[i] + 0.0001f)
                        AddDiamondDot(vh, previewVerts[i], vertexDotRadius, previewOutlineColor);
                }
            }

            // 5. Current stat polygon (cyan)
            Vector2[] currentVerts = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                float frac = Mathf.Lerp(minVisibleFraction, 1f, Mathf.Clamp01(displayCurrent[i]));
                currentVerts[i] = center + dirs[i] * (maxRadius * frac);
            }
            AddPolygonFill(vh, center, currentVerts, currentFillColor);
            AddPolygonOutline(vh, currentVerts, outlineThickness, currentOutlineColor);
            for (int i = 0; i < count; i++)
                AddDiamondDot(vh, currentVerts[i], vertexDotRadius, currentOutlineColor);
        }

        private static void AddPolygonFill(VertexHelper vh, Vector2 center, Vector2[] vertices, Color col)
        {
            int startIndex = vh.currentVertCount;
            UIVertex v = UIVertex.simpleVert;
            v.color = col;

            v.position = center;
            vh.AddVert(v);

            for (int i = 0; i < vertices.Length; i++)
            {
                v.position = vertices[i];
                vh.AddVert(v);
            }

            for (int i = 0; i < vertices.Length; i++)
            {
                int next = (i + 1) % vertices.Length;
                vh.AddTriangle(startIndex, startIndex + 1 + i, startIndex + 1 + next);
            }
        }

        private static void AddPolygonOutline(VertexHelper vh, Vector2[] vertices, float thickness, Color col)
        {
            for (int i = 0; i < vertices.Length; i++)
            {
                int next = (i + 1) % vertices.Length;
                AddLineSegment(vh, vertices[i], vertices[next], thickness, col);
            }
        }

        private static void AddLineSegment(VertexHelper vh, Vector2 a, Vector2 b, float thickness, Color col)
        {
            Vector2 dir = b - a;
            float len = dir.magnitude;
            if (len < 0.001f) return;
            Vector2 normal = new Vector2(-dir.y, dir.x) * (thickness * 0.5f / len);

            int idx = vh.currentVertCount;
            UIVertex v = UIVertex.simpleVert;
            v.color = col;

            v.position = a - normal; vh.AddVert(v);
            v.position = a + normal; vh.AddVert(v);
            v.position = b + normal; vh.AddVert(v);
            v.position = b - normal; vh.AddVert(v);

            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
        }

        private static void AddDiamondDot(VertexHelper vh, Vector2 center, float radius, Color col)
        {
            int idx = vh.currentVertCount;
            UIVertex v = UIVertex.simpleVert;
            v.color = col;

            v.position = center + new Vector2(0f, radius); vh.AddVert(v);
            v.position = center + new Vector2(radius, 0f); vh.AddVert(v);
            v.position = center + new Vector2(0f, -radius); vh.AddVert(v);
            v.position = center + new Vector2(-radius, 0f); vh.AddVert(v);

            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
        }
    }
}
