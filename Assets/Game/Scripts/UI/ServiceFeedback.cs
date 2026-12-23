using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Local, original service/skill cues. No resources are consumed here.</summary>
public sealed class ServiceFeedback : MonoBehaviour
{
    private AudioSource source;
    private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

    public static void Play(GameObject owner, string cue, bool flash = false)
    {
        if (owner == null || !Application.isPlaying) return;
        var feedback = owner.GetComponent<ServiceFeedback>();
        if (feedback == null) feedback = owner.AddComponent<ServiceFeedback>();
        feedback.Emit(cue);
        if (flash) feedback.StartCoroutine(feedback.Flash());
    }

    private static string AuthoredCue(string cue)
    {
        if (cue.StartsWith("outdoor_")) return "enemy-swing";
        SpellDefinition spell = SpellCatalog.Get(cue);
        if (spell == null) return "service";
        if (spell.RequiresBow) return "bow-skill";
        return spell.IsPhysical ? "weapon-skill" : "magic-skill";
    }

    private void Emit(string cue)
    {
        // A skill may own a dedicated cue ("skill-<id>"); otherwise it shares its category's cue.
        if (SpellCatalog.Get(cue) != null && DungeonMerchant.Core.AudioService.Cue("skill-" + cue)) return;
        if (DungeonMerchant.Core.AudioService.Cue(AuthoredCue(cue))) return;
        if (source == null) { source = gameObject.AddComponent<AudioSource>(); source.playOnAwake = false; source.spatialBlend = 0; source.volume = .18f; }
        if (!clips.TryGetValue(cue, out var clip))
        {
            int hash = 0; foreach (char c in cue) hash = (hash * 31 + c) & 32767;
            float frequency = 250 + hash % 600;
            const int rate = 22050, count = 6615;
            var samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)rate;
                float envelope = Mathf.Min(1, t * 100) * Mathf.Exp(-t * 14);
                samples[i] = envelope * (.55f * Mathf.Sin(2 * Mathf.PI * frequency * t) + .2f * Mathf.Sin(2 * Mathf.PI * frequency * 2.73f * t));
            }
            clip = AudioClip.Create("Service " + cue, count, 1, rate, false);
            clip.SetData(samples, 0); clips[cue] = clip;
        }
        source.PlayOneShot(clip);
    }

    private IEnumerator Flash()
    {
        var canvas = GetComponentInChildren<Canvas>();
        if (canvas == null) yield break;
        var go = new GameObject("Success Flash", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(canvas.transform, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
        var image = go.GetComponent<Image>(); image.raycastTarget = false;
        for (float t = 0; t < .3f; t += Time.unscaledDeltaTime)
        {
            image.color = new Color(1, .8f, .35f, .16f * (1 - t / .3f));
            yield return null;
        }
        Destroy(go);
    }

    private void OnDestroy() { foreach (var clip in clips.Values) if (clip != null) Destroy(clip); }
}
