using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DungeonMerchant.World
{
    /// <summary>Coordinates authored Unity lights/particles; scene content stays editable in the Inspector.</summary>
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class MapAmbienceController : MonoBehaviour
    {
        public MapAmbienceProfile dayProfile, duskProfile;
        public MapTimePreset preset;
        public Camera worldCamera;
        public Transform player;
        public Light2D globalLight;
        public Volume volume;
        public Light2D[] localLights = Array.Empty<Light2D>();
        public SpriteRenderer[] lampEmissions = Array.Empty<SpriteRenderer>();
        public SpriteRenderer[] contactShadows = Array.Empty<SpriteRenderer>();
        public ParticleSystem[] leaves = Array.Empty<ParticleSystem>();
        public ParticleSystem[] fireflies = Array.Empty<ParticleSystem>();
        public ParticleSystem birds;
        [Min(1)] public int maxLights = 8;
        [Range(0, 2)] public int maxShadowLights = 2;
        [Min(0.05f)] public float fadeSeconds = 0.25f;
        [Min(0f)] public float cameraMargin = 3f;
        float[] weights = Array.Empty<float>();
        bool[] desired = Array.Empty<bool>();
        int[] ranking = Array.Empty<int>();
        float nextBirdAt;
        MapAmbienceProfile Profile => preset == MapTimePreset.Dusk ? duskProfile : dayProfile;
        public int ActiveLightCount { get; private set; }
        public int ActiveShadowCount { get; private set; }

        void OnEnable()
        {
            if (Application.isPlaying) preset = MapTimePreset.Day;
            Allocate(); ApplyPreset(preset);
            nextBirdAt = Time.time + UnityEngine.Random.Range(25f, 45f);
        }
        void Allocate()
        {
            if (weights.Length == localLights.Length) return;
            weights = new float[localLights.Length];
            desired = new bool[localLights.Length];
            ranking = new int[localLights.Length];
        }
        [ContextMenu("Preview Day")] public void PreviewDay() => ApplyPreset(MapTimePreset.Day);
        [ContextMenu("Preview Dusk")] public void PreviewDusk() => ApplyPreset(MapTimePreset.Dusk);
        public void ApplyPreset(MapTimePreset value)
        {
            preset = value;
            var p = Profile; if (p == null) return;
            if (globalLight != null) { globalLight.color = p.ambientColor; globalLight.intensity = p.ambientIntensity; }
            if (volume != null) volume.sharedProfile = p.postProcessing;
            foreach (var shadow in contactShadows)
                if (shadow != null) shadow.color = new Color(1f, 1f, 1f, p.contactShadowOpacity);
            Allocate(); UpdateLights(!Application.isPlaying);
            UpdateParticles();
        }
        void Update()
        {
            if (!Application.isPlaying || Time.timeScale <= 0f || Profile == null) return;
            UpdateLights(false); UpdateParticles();
            if (birds != null && worldCamera != null && Time.time >= nextBirdAt)
            {
                float halfWidth = worldCamera.orthographicSize * worldCamera.aspect;
                birds.transform.position = worldCamera.transform.position + new Vector3(-halfWidth - 2f, worldCamera.orthographicSize * 0.5f, 10f);
                if (!birds.isPlaying) birds.Play();
                birds.Emit(UnityEngine.Random.Range(1, 4));
                nextBirdAt = Time.time + UnityEngine.Random.Range(25f, 45f);
            }
        }
        bool NearCamera(Vector3 point, float margin)
        {
            if (worldCamera == null) return true;
            var delta = point - worldCamera.transform.position;
            return Mathf.Abs(delta.x) < worldCamera.orthographicSize * worldCamera.aspect + margin
                && Mathf.Abs(delta.y) < worldCamera.orthographicSize + margin;
        }
        float BaseIntensity(int index)
        {
            bool alwaysOn = localLights[index].name.IndexOf("Forge", StringComparison.OrdinalIgnoreCase) >= 0;
            return alwaysOn ? Profile.forgeIntensity : Profile.lampIntensity;
        }
        void UpdateLights(bool immediate)
        {
            var p = Profile; if (p == null) return;
            Vector3 focus = Application.isPlaying && player != null ? player.position : worldCamera != null ? worldCamera.transform.position : transform.position;
            for (int i = 0; i < ranking.Length; i++) { ranking[i] = i; desired[i] = false; }
            // Tiny authored list: insertion sort avoids per-frame allocations/delegates.
            for (int i = 1; i < ranking.Length; i++)
            {
                int key = ranking[i], j = i - 1;
                float distance = Distance(key, focus);
                while (j >= 0 && Distance(ranking[j], focus) > distance) { ranking[j + 1] = ranking[j]; j--; }
                ranking[j + 1] = key;
            }
            int selected = 0;
            foreach (int i in ranking)
                if (selected < maxLights && localLights[i] != null && BaseIntensity(i) > 0f
                    && NearCamera(localLights[i].transform.position, cameraMargin + localLights[i].pointLightOuterRadius))
                { desired[i] = true; selected++; }

            int occupied = 0;
            for (int i = 0; i < weights.Length; i++)
            {
                if (!desired[i]) weights[i] = immediate ? 0f : Mathf.MoveTowards(weights[i], 0f, Time.deltaTime / fadeSeconds);
                if (weights[i] > 0f) occupied++;
            }
            // Retiring lights release their slot only after fading completely out.
            foreach (int i in ranking)
                if (desired[i] && (weights[i] > 0f || occupied < maxLights))
                {
                    if (weights[i] <= 0f) occupied++;
                    weights[i] = immediate ? 1f : Mathf.MoveTowards(weights[i], 1f, Time.deltaTime / fadeSeconds);
                }
            ActiveLightCount = ActiveShadowCount = 0;
            // Retain shadow slots until their owning light has completely faded out.
            // Re-ranking nearby lamps must not switch a visible shadow off abruptly.
            for (int i = 0; i < localLights.Length; i++)
            {
                var light = localLights[i]; if (light == null) continue;
                if (weights[i] > 0f && light.shadowsEnabled && ActiveShadowCount < maxShadowLights) ActiveShadowCount++;
                else light.shadowsEnabled = false;
            }
            foreach (int i in ranking)
            {
                var light = localLights[i]; if (light == null) continue;
                bool active = weights[i] > 0f;
                light.enabled = active;
                light.intensity = BaseIntensity(i) * weights[i] * (Application.isPlaying ? 1f + Mathf.Sin(Time.time * 4f + i * 1.7f) * 0.018f : 1f);
                // Keep a shadow allocation for the whole light fade, preventing hard shadow swaps.
                if (active && !light.shadowsEnabled && ActiveShadowCount < maxShadowLights)
                { light.shadowsEnabled = true; ActiveShadowCount++; }
                if (active) ActiveLightCount++;
                if (i < lampEmissions.Length && lampEmissions[i] != null)
                    lampEmissions[i].color = new Color(1f, 1f, 1f, weights[i] * Mathf.Clamp01(BaseIntensity(i)));
            }
        }
        float Distance(int index, Vector3 focus) => localLights[index] == null ? float.MaxValue
            : (localLights[index].transform.position - focus).sqrMagnitude - (weights[index] > 0f ? 4f : 0f);
        void UpdateParticles()
        {
            int leafZones = 0, flyZones = 0;
            foreach (var system in leaves)
                if (system != null) SetEmission(system, NearCamera(system.transform.position, cameraMargin) && leafZones++ < 4);
            foreach (var system in fireflies)
                if (system != null) SetEmission(system, Profile != null && Profile.fireflies && NearCamera(system.transform.position, cameraMargin) && flyZones++ < 2);
        }
        static void SetEmission(ParticleSystem system, bool enabled)
        {
            var emission = system.emission;
            emission.enabled = enabled;
            if (Application.isPlaying && enabled && !system.isPlaying) system.Play();
            if (!enabled) system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        void OnDisable()
        {
            foreach (var system in leaves) if (system != null) system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            foreach (var system in fireflies) if (system != null) system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (birds != null) birds.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}
