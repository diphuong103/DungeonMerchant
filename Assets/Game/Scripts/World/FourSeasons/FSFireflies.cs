// ============================================================================
//  FSFireflies.cs  –  Đom đóm lập lòe khi camera ở trong vùng DarkForest / Swamp.
//  Đặt NGOÀI thư mục Editor. Tool Build tự gắn lên "FourSeasons World".
//  Cần FSZone (tool tự tạo). Hạt sinh quanh vùng nhìn thấy của camera, mượt, không tốn object.
// ============================================================================
using UnityEngine;

namespace FourSeasonsWorld
{
    public class FSFireflies : MonoBehaviour
    {
        public Camera cam;
        public float maxRatePerSecond = 14f;
        public Color color = new Color(0.86f, 1f, 0.47f, 1f);
        public int sortingOrder = 4;

        // Module structs (EmissionModule, ShapeModule...) are NOT cached as fields: after a
        // domain reload they come back default (no ParticleSystem bound) and every setter throws
        // "Do not create your own module instances". Always fetch them from ps when used.
        ParticleSystem ps;

        void Start()
        {
            if (cam == null) cam = Camera.main;
            var go = new GameObject("FS Fireflies");
            go.transform.SetParent(transform, false);
            ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true; main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 7f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.12f);
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 160;

            var emission = ps.emission; emission.rateOverTime = 0f;
            var shape = ps.shape; shape.enabled = true; shape.shapeType = ParticleSystemShapeType.Box;

            var noise = ps.noise; noise.enabled = true; noise.strength = 0.5f; noise.frequency = 0.35f; noise.scrollSpeed = 0.2f;

            // nhấp nháy: alpha 0 -> 1 -> 0.3 -> 1 -> 0
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.25f, 0.4f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            var r = go.GetComponent<ParticleSystemRenderer>();
            Shader sh = Shader.Find("Sprites/Default");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (sh != null) r.material = new Material(sh);
            r.sortingOrder = sortingOrder;
            var anySr = GetComponentInChildren<SpriteRenderer>(true);
            if (anySr != null) r.sortingLayerID = anySr.sortingLayerID;
        }

        void LateUpdate()
        {
            if (ps == null) return;
            if (cam == null) { cam = Camera.main; if (cam == null) return; }
            Vector2 c = cam.transform.position;
            float s = Mathf.Max(FSZone.StrengthAt("Swamp", c), FSZone.StrengthAt("DarkForest", c) * 0.7f);
            var emission = ps.emission;
            emission.rateOverTime = s * maxRatePerSecond;
            float hh = cam.orthographic ? cam.orthographicSize : 8f, hw = hh * cam.aspect;
            ps.transform.position = new Vector3(c.x, c.y, 0f);
            var shape = ps.shape;
            shape.scale = new Vector3(hw * 2f, hh * 2f, 0.1f);
        }
    }
}
