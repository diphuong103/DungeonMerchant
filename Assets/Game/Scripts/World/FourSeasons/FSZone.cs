// ============================================================================
//  FSZone.cs  –  Đánh dấu vùng đặc biệt (DarkForest / Swamp / Meadow) trên map.
//  Dùng để bật đom đóm, âm thanh nền, đổi Global Volume... theo vị trí người chơi.
//  Đặt NGOÀI thư mục Editor. Tool Build tự tạo các FSZone dưới "FourSeasons World/Zones".
// ============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace FourSeasonsWorld
{
    public class FSZone : MonoBehaviour
    {
        public string zoneType = "DarkForest";   // DarkForest | Swamp | Meadow
        public float radiusX = 20f, radiusY = 14f;

        public static readonly List<FSZone> All = new List<FSZone>();
        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() { All.Remove(this); }

        /// <summary>0 = ngoài vùng, 1 = giữa vùng (mép mềm 45%).</summary>
        public float Strength(Vector2 p)
        {
            float dx = (p.x - transform.position.x) / Mathf.Max(0.01f, radiusX);
            float dy = (p.y - transform.position.y) / Mathf.Max(0.01f, radiusY);
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            return Mathf.Clamp01((1f - d) / 0.45f);
        }

        /// <summary>Độ mạnh lớn nhất của một loại vùng tại vị trí p.</summary>
        public static float StrengthAt(string type, Vector2 p)
        {
            float best = 0f;
            for (int i = 0; i < All.Count; i++)
                if (All[i].zoneType == type) best = Mathf.Max(best, All[i].Strength(p));
            return best;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = zoneType == "Swamp" ? new Color(0.3f, 0.8f, 0.4f, 0.6f) : (zoneType == "Meadow" ? new Color(0.9f, 0.8f, 0.3f, 0.6f) : new Color(0.2f, 0.5f, 0.9f, 0.6f));
            Vector3 c = transform.position; Vector3 prev = c + new Vector3(radiusX, 0, 0);
            for (int i = 1; i <= 48; i++)
            {
                float a = i / 48f * Mathf.PI * 2f; Vector3 p = c + new Vector3(Mathf.Cos(a) * radiusX, Mathf.Sin(a) * radiusY, 0);
                Gizmos.DrawLine(prev, p); prev = p;
            }
        }
    }
}
