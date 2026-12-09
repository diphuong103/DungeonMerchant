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

        public void HideVisuals()
        {
            visualsHidden = true;
            line.enabled = false;
            foreach (var light in lights) light.gameObject.SetActive(false);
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

        public void SetActiveColor(Color color) { line.startColor = line.endColor = color; line.widthMultiplier = 0.16f; }
    }
}
