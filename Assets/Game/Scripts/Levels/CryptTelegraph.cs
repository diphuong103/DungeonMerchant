using System.Collections.Generic;
using UnityEngine;

namespace DungeonMerchant.Levels
{
    public enum CryptThreatShape { Circle, Arc, Line }

    public sealed class CryptTelegraph : MonoBehaviour
    {
        private static Material material;
        private readonly List<Transform> lights = new List<Transform>();
        private LineRenderer line;
        private MeshRenderer fillRenderer;
        private Mesh fillMesh;
        private Color fillColor;
        private CryptThreatShape shape;
        private Vector2 origin, direction;
        private float radius, angle, width;
        private bool visualsHidden;
        public static CryptTelegraph Create(Transform parent, Vector2 center, Vector2 heading,
            CryptThreatShape shape, float radius, float angle, float width, Color color)
        {
            var go = new GameObject("Combat telegraph");
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            var tell = go.AddComponent<CryptTelegraph>();
            tell.shape = shape; tell.radius = radius; tell.angle = angle; tell.width = width;
            tell.line = go.AddComponent<LineRenderer>();
            if (material == null) material = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave };
            tell.line.sharedMaterial = material;
            tell.line.useWorldSpace = true; tell.line.widthMultiplier = 0.09f;
            tell.line.startColor = tell.line.endColor = color;
            tell.line.sortingOrder = 30000;
            // A translucent floor fill makes the danger area readable, not just its outline.
            tell.fillMesh = new Mesh { name = "Telegraph fill" };
            go.AddComponent<MeshFilter>().sharedMesh = tell.fillMesh;
            tell.fillRenderer = go.AddComponent<MeshRenderer>();
            tell.fillRenderer.sharedMaterial = material;
            tell.fillRenderer.sortingOrder = 29999;
            tell.SetFill(color, 0.22f);
            tell.Set(center, heading);
            return tell;
        }

        public void Set(Vector2 center, Vector2 heading, float length = -1f)
        {
            if (length >= 0f) radius = length;
            transform.position = center;
            origin = center; direction = heading.sqrMagnitude > 0.01f ? heading.normalized : Vector2.down;
            var points = new List<Vector3>();
            if (shape == CryptThreatShape.Line)
            {
                var side = new Vector2(-direction.y, direction.x) * width * 0.5f;
                points.Add(origin + side); points.Add(origin + direction * radius + side);
                points.Add(origin + direction * radius - side); points.Add(origin - side); points.Add(origin + side);
            }
            else
            {
                float sweep = shape == CryptThreatShape.Circle ? 360f : angle;
                float start = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - sweep * 0.5f;
                if (shape == CryptThreatShape.Arc) points.Add(origin);
                for (int i = 0; i <= 40; i++)
                {
                    float a = (start + sweep * i / 40f) * Mathf.Deg2Rad;
                    points.Add(origin + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius);
                }
                if (shape == CryptThreatShape.Arc) points.Add(origin);
            }
            line.positionCount = points.Count; line.SetPositions(points.ToArray());
            if (visualsHidden) return;
            BuildFill(points);
            int count = shape == CryptThreatShape.Line ? Mathf.CeilToInt(radius / 1.7f) + 1 : 8;
            while (lights.Count < count)
            {
                var go = new GameObject("Tell visibility"); go.transform.SetParent(transform, false);
                go.AddComponent<CryptReadability>().Radius = 1.4f; lights.Add(go.transform);
            }
            for (int i = count; i < lights.Count; i++) lights[i].gameObject.SetActive(false);
            for (int i = 0; i < count; i++)
            {
                lights[i].gameObject.SetActive(true);
                if (shape == CryptThreatShape.Line) lights[i].position = origin + direction * radius * i / Mathf.Max(1, count - 1);
                else
                {
                    float a = (Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - angle * 0.5f + (shape == CryptThreatShape.Circle ? 360f : angle) * i / Mathf.Max(1, count - 1)) * Mathf.Deg2Rad;
                    lights[i].position = origin + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
                }
            }
        }

        private void BuildFill(List<Vector3> points)
        {
            // Fan from the shape's centre (the origin for arcs, the middle of the rectangle for lines).
            Vector3 centre = shape == CryptThreatShape.Line ? (Vector3)(origin + direction * radius * 0.5f) : (Vector3)origin;
            var vertices = new Vector3[points.Count + 1]; var colors = new Color[vertices.Length];
            vertices[0] = transform.InverseTransformPoint(centre); colors[0] = fillColor;
            for (int i = 0; i < points.Count; i++) { vertices[i + 1] = transform.InverseTransformPoint(points[i]); colors[i + 1] = fillColor; }
            var triangles = new int[points.Count * 3];
            for (int i = 0; i < points.Count; i++)
            {
                triangles[i * 3] = 0; triangles[i * 3 + 1] = i + 1; triangles[i * 3 + 2] = i + 1 < points.Count ? i + 2 : 1;
            }
            fillMesh.Clear(); fillMesh.vertices = vertices; fillMesh.colors = colors; fillMesh.triangles = triangles;
        }
        private void SetFill(Color color, float alpha)
        {
            fillColor = new Color(color.r, color.g, color.b, alpha);
            if (fillMesh != null && fillMesh.vertexCount > 0)
            {
                var colors = new Color[fillMesh.vertexCount];
                for (int i = 0; i < colors.Length; i++) colors[i] = fillColor;
                fillMesh.colors = colors;
            }
        }
        private void OnDestroy() { if (fillMesh != null) Destroy(fillMesh); }

        public void HideVisuals()
        {
            visualsHidden = true;
            line.enabled = false;
            if (fillRenderer != null) fillRenderer.enabled = false;
            foreach (var light in lights) light.gameObject.SetActive(false);
        }

        /// <summary>Shows a hidden shape again, e.g. a warning that has become a lingering hazard on the floor.</summary>
        public void ShowVisuals()
        {
            if (!visualsHidden) return;
            visualsHidden = false;
            line.enabled = true;
            if (fillRenderer != null) fillRenderer.enabled = true;
            Set(origin, direction);
        }

        public bool Contains(Vector2 point)
        {
            Vector2 delta = point - origin;
            if (shape == CryptThreatShape.Line)
            {
                float along = Vector2.Dot(delta, direction);
                return along >= 0f && along <= radius && Mathf.Abs(Vector2.Dot(delta, new Vector2(-direction.y, direction.x))) <= width * 0.5f;
            }
            return delta.magnitude <= radius && (shape == CryptThreatShape.Circle || Vector2.Angle(direction, delta) <= angle * 0.5f);
        }

        public void SetActiveColor(Color color)
        {
            line.startColor = line.endColor = color; line.widthMultiplier = 0.16f;
            SetFill(color, 0.45f);
        }
    }
}
