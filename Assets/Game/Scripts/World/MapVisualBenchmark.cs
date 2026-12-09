using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace DungeonMerchant.World
{
    // Attached only to the separate validation scene, never to gameplay or player saves.
    public sealed class MapVisualBenchmark : MonoBehaviour
    {
        public Camera benchmarkCamera;
        RenderTexture surface;
        Texture2D fence;
        bool measuring;
        public Vector3[] positions = { new Vector3(0.96f, 6.94f, -10f), new Vector3(-9.88f, -9.29f, -10f), new Vector3(10.52f, 18.49f, -10f) };
        [Serializable] public sealed class Result
        {
            public string pipeline, device, preset;
            public int width, height, sampleCount;
            public float medianMs, p95Ms;
        }
        IEnumerator Start()
        {
            string[] args = Environment.GetCommandLineArgs();
            int argument = Array.IndexOf(args, "--map-benchmark");
            if (argument < 0) { enabled = false; yield break; }
            string folder = argument + 1 < args.Length ? args[argument + 1] : "MapBenchmark";
            Directory.CreateDirectory(folder);
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
            Screen.SetResolution(1920, 1080, false);
            // Hidden/batch players skip normal screen rendering. Render and read one pixel
            // explicitly so every measured frame includes completed 1080p GPU work.
            surface = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGBHalf);
            surface.Create(); benchmarkCamera.targetTexture = surface;
            fence = new Texture2D(1, 1, TextureFormat.RGB24, false);
            measuring = true;
            yield return null;
            var ambience = FindFirstObjectByType<MapAmbienceController>();
            int dusk = Array.IndexOf(args, "--dusk");
            if (ambience != null) ambience.ApplyPreset(dusk >= 0 ? MapTimePreset.Dusk : MapTimePreset.Day);
            for (int trial = 0; trial < 3; trial++)
            {
                var samples = new List<float>(12000);
                foreach (var position in positions)
                {
                    benchmarkCamera.transform.position = position;
                    float warm = Time.realtimeSinceStartup + (samples.Count == 0 ? 10f : 2f);
                    while (Time.realtimeSinceStartup < warm) yield return null;
                    float until = Time.realtimeSinceStartup + 20f;
                    while (Time.realtimeSinceStartup < until) { samples.Add(Time.unscaledDeltaTime * 1000f); yield return null; }
                }
                samples.Sort();
                var result = new Result { pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null ? UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline.name : "Built-in", device = SystemInfo.graphicsDeviceName, preset = dusk >= 0 ? "Dusk" : "Day", width = Screen.width, height = Screen.height, sampleCount = samples.Count, medianMs = samples[samples.Count / 2], p95Ms = samples[Mathf.Min(samples.Count - 1, Mathf.FloorToInt(samples.Count * 0.95f))] };
                File.WriteAllText(Path.Combine(folder, "trial-" + trial + ".json"), JsonUtility.ToJson(result, true));
            }
            File.WriteAllText(Path.Combine(folder, "complete.txt"), "Three matched 1080p camera trials completed.");
            Application.Quit();
        }
        void LateUpdate()
        {
            if (!measuring) return;
            benchmarkCamera.Render();
            var active = RenderTexture.active; RenderTexture.active = surface;
            fence.ReadPixels(new Rect(0, 0, 1, 1), 0, 0, false);
            RenderTexture.active = active;
        }
        void OnDestroy()
        {
            if (benchmarkCamera != null) benchmarkCamera.targetTexture = null;
            if (surface != null) { surface.Release(); Destroy(surface); }
            if (fence != null) Destroy(fence);
        }
    }
}
