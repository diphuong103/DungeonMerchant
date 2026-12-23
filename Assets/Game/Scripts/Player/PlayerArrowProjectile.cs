using System.Collections.Generic;
using UnityEngine;
using DungeonMerchant.Combat;
using DungeonMerchant.World;

namespace DungeonMerchant.Player
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D), typeof(SpriteRenderer))]
    public sealed class PlayerArrowProjectile : MonoBehaviour
    {
        private static Sprite fallbackArrowSprite;

        private Vector2 direction;
        private float speed;
        private int damage;
        private float knockback;
        private int remainingHits = 1;
        private float lifetime = 3f;
        private float age;
        private Transform owner;
        private PlayerHealth ownerHealth;
        private bool hadOwner;
        private readonly HashSet<int> hitTargetIds = new HashSet<int>();
        private SpriteRenderer sr;
        private Sprite[] animFrames;
        private float animFps = 12f;
        private string impactVfxPath;
        private float impactVfxFps = 14f;
        private bool spawnImpactOnExpire;
        private bool decorative;
        private bool finished;
        private SkillPresentationProfile presentation;
        private SkillLightEmitter skillLight;
        private Transform waveVisual;
        private float waveScale, waveHitRadius, waveFadeOut, waveGhostInterval, waveGhostTimer;
        private Color waveGhostColor;
        private const float WaveGrowTime = 0.1f;

        // Mô tả: Dùng bộ hiển thị kỹ năng mới (SkillPresentationProfile) cho đạn: tạo sprite con chạy hoạt ảnh,
        //   chỉnh kích thước/độ lệch theo clip và gắn ánh sáng kỹ năng (sáng trong hầm tối).
        public void ConfigurePresentation(SkillPresentationProfile profile, bool alternate = false)
        {
            presentation = profile;
            spawnImpactOnExpire = profile.impactOnExpire;
            var clip = alternate && profile.alternateProjectile != null && profile.alternateProjectile.IsValid
                ? profile.alternateProjectile : profile.projectile;
            if (clip == null || !clip.IsValid) return;
            // Scale only the visual child: projectile collision and speed remain unchanged.
            GetComponent<SpriteRenderer>().sprite = null;
            var visual = new GameObject("Visual", typeof(SpriteRenderer));
            visual.transform.SetParent(transform, false);
            sr = visual.GetComponent<SpriteRenderer>();
            var original = GetComponent<SpriteRenderer>();
            sr.sortingLayerID = original.sortingLayerID; sr.sortingOrder = original.sortingOrder;
            animFrames = clip.frames; animFps = clip.fps; sr.sprite = animFrames[0]; sr.color = Color.white;
            visual.transform.localScale = Vector3.one * (clip.width > 0f ? clip.width / sr.sprite.bounds.size.x : 1f);
            visual.transform.localPosition = clip.offset;
            skillLight = SkillLightEmitter.Attach(sr, true);
        }

        // Mô tả: Cấu hình đạn thành sóng kiếm: sprite con phóng to dần, bán kính trúng rộng,
        //   mờ dần cuối đời và để lại bóng mờ (afterimage) theo nhịp.
        /// <summary>
        /// Large travelling wave (e.g. a sword crescent). The art lives on a child so its size never changes the
        /// wall-stop radius; enemies are hit with <paramref name="hitRadius"/>, walls with the narrow collider.
        /// </summary>
        public void ConfigureWave(Sprite[] frames, float fps, float visualScale, float hitRadius, float fadeOutSeconds,
            float ghostInterval, Color ghostColor)
        {
            if (frames == null || frames.Length == 0) return;
            var root = GetComponent<SpriteRenderer>();
            root.sprite = null;
            var visual = new GameObject("Wave Visual", typeof(SpriteRenderer));
            visual.transform.SetParent(transform, false);
            sr = visual.GetComponent<SpriteRenderer>();
            sr.sortingLayerID = root.sortingLayerID; sr.sortingOrder = root.sortingOrder;
            animFrames = frames; animFps = Mathf.Max(1f, fps);
            sr.sprite = frames[0]; sr.color = Color.white;
            waveVisual = visual.transform;
            waveScale = Mathf.Max(0.05f, visualScale);
            waveVisual.localScale = Vector3.one * waveScale * 0.55f;
            waveHitRadius = Mathf.Max(0f, hitRadius);
            waveFadeOut = Mathf.Max(0f, fadeOutSeconds);
            waveGhostInterval = Mathf.Max(0f, ghostInterval); waveGhostColor = ghostColor;
            skillLight = SkillLightEmitter.Attach(sr, true);
        }

        // Mô tả: Cập nhật sóng kiếm mỗi khung hình: phóng to trong 0.1s đầu, mờ dần cuối đời, sinh bóng mờ theo nhịp.
        private void UpdateWaveVisual()
        {
            if (waveVisual == null) return;
            float grow = Mathf.Clamp01(age / WaveGrowTime);
            waveVisual.localScale = Vector3.one * waveScale * Mathf.Lerp(0.55f, 1f, 1f - (1f - grow) * (1f - grow));
            float alpha = waveFadeOut > 0f ? Mathf.Clamp01((lifetime - age) / waveFadeOut) : 1f;
            sr.color = new Color(1f, 1f, 1f, alpha);
            if (waveGhostInterval <= 0f) return;
            waveGhostTimer += Time.deltaTime;
            if (waveGhostTimer < waveGhostInterval) return;
            waveGhostTimer = 0f;
            var ghost = waveGhostColor; ghost.a *= alpha;
            SkillVfxLibrary.SpawnAfterimage(sr.sprite, waveVisual.position, transform.eulerAngles.z, waveVisual.lossyScale.x,
                0.18f, ghost, sr.sortingLayerID, sr.sortingOrder - 1);
        }

        // Mô tả: Khi sóng kiếm biến mất thì để lại một bóng mờ cuối cho mượt.
        private void DissolveWave()
        {
            if (waveVisual == null || sr == null || sr.color.a <= 0.05f) return;
            SkillVfxLibrary.SpawnAfterimage(sr.sprite, waveVisual.position, transform.eulerAngles.z, waveVisual.lossyScale.x,
                0.15f, sr.color, sr.sortingLayerID, sr.sortingOrder);
        }

        // Mô tả: Biến đạn thành chỉ để trang trí: tắt collider và vật lý, không gây sát thương.
        public void MakeDecorative(bool impactOnExpire = false)
        {
            decorative = true;
            spawnImpactOnExpire = impactOnExpire || spawnImpactOnExpire;
            GetComponent<Collider2D>().enabled = false;
            GetComponent<Rigidbody2D>().simulated = false;
        }

        // Mô tả: Xóa các đạn trang trí thuộc một chủ.
        public static void ClearDecorativeOwned(Transform target)
        {
            foreach (var projectile in FindObjectsByType<PlayerArrowProjectile>(FindObjectsSortMode.None))
                if (projectile.decorative && projectile.owner == target) Destroy(projectile.gameObject);
        }

        // Mô tả: Xóa mọi đạn thuộc một chủ (vd khi người chơi chết hoặc đổi scene).
        public static void ClearOwned(Transform target)
        {
            foreach (var projectile in FindObjectsByType<PlayerArrowProjectile>(FindObjectsSortMode.None))
                if (projectile.owner == target)
                {
                    projectile.finished = true;
                    projectile.gameObject.SetActive(false);
                    Destroy(projectile.gameObject);
                }
        }

        // Mô tả: Cấu hình hoạt ảnh đạn kiểu cũ: dãy khung hình, tốc độ, hiệu ứng khi trúng,
        //   giữ thẳng đứng (không xoay theo hướng) và có nổ khi hết tầm hay không.
        public void ConfigureAnimation(Sprite[] frames, float fps, string impactPath = null, float impactFps = 14f, bool keepUpright = false, bool impactOnExpire = false)
        {
            sr = GetComponent<SpriteRenderer>();
            animFrames = frames;
            animFps = Mathf.Max(1f, fps);
            impactVfxPath = impactPath;
            impactVfxFps = Mathf.Max(1f, impactFps);
            spawnImpactOnExpire = impactOnExpire;
            if (sr != null && animFrames != null && animFrames.Length > 0)
            {
                sr.sprite = animFrames[0];
                sr.color = Color.white;
            }
            if (keepUpright)
                transform.rotation = Quaternion.identity;
            skillLight = SkillLightEmitter.Attach(sr, true);
        }

        // Mô tả: Tạo hiệu ứng va chạm tại vị trí đạn (theo profile mới hoặc đường dẫn hiệu ứng cũ).
        private void SpawnImpactEffect()
        {
            if (presentation != null)
            {
                if (decorative) SkillVfxLibrary.SpawnClip(presentation.impact, transform.position, sr, owner);
                else presentation.Impact(transform.position, sr, owner);
                return;
            }
            if (string.IsNullOrEmpty(impactVfxPath)) return;
            if (sr == null) sr = GetComponent<SpriteRenderer>();
            int layerId = sr != null ? sr.sortingLayerID : 0;
            int order = sr != null ? sr.sortingOrder + 1 : 2;
            SkillVfxLibrary.SpawnOneShot(impactVfxPath, transform.position, impactVfxFps, layerId, order);
        }

        // [TÌM] bắn tên | đạn của người chơi | sóng kiếm
        // [TIM] ban ten | dan cua nguoi choi | song kiem
        // [BC-SKILL][BC-PHYSICS] Tạo đạn/mũi tên/sóng kiếm của người chơi: bay thẳng, CircleCast để không xuyên tường, trúng IDamageable thì gây sát thương.
        // Mô tả: Tạo một viên đạn của người chơi (mũi tên/phép): sprite (hoặc mũi tên vẽ sẵn), Rigidbody2D Kinematic,
        //   CircleCollider2D trigger; lưu hướng, tốc độ, sát thương, đẩy lùi, số mục tiêu xuyên, thời gian sống và chủ bắn.
        public static PlayerArrowProjectile Spawn(
            Vector3 origin,
            Vector2 heading,
            float moveSpeed,
            int hitDamage,
            float hitKnockback,
            Transform shooter,
            Sprite customSprite,
            Color tint,
            int sortingLayerId,
            int sortingOrder,
            int maxHits = 1,
            float maxLifetime = 3f)
        {
            Vector2 dir = heading.sqrMagnitude > 0.0001f ? heading.normalized : Vector2.right;
            GameObject go = new GameObject("PlayerArrow");
            go.transform.position = origin;

            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            go.transform.rotation = Quaternion.Euler(0f, 0f, angle);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = customSprite != null ? customSprite : GetOrCreateFallbackArrowSprite();
            sr.color = customSprite != null ? Color.white : tint;
            sr.sortingLayerID = sortingLayerId;
            sr.sortingOrder = sortingOrder + 1;

            Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;

            CircleCollider2D col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.14f;

            PlayerArrowProjectile proj = go.AddComponent<PlayerArrowProjectile>();
            proj.direction = dir;
            proj.speed = Mathf.Max(1f, moveSpeed);
            proj.damage = Mathf.Max(0, hitDamage);
            proj.knockback = Mathf.Max(0f, hitKnockback);
            proj.remainingHits = Mathf.Max(1, maxHits);
            proj.lifetime = Mathf.Max(0.05f, maxLifetime);
            proj.owner = shooter;
            proj.hadOwner = shooter != null;
            proj.ownerHealth = shooter != null ? shooter.GetComponent<PlayerHealth>() : null;
            return proj;
        }

        // Mô tả: Mỗi khung hình: chủ chết/mất thì xóa đạn. Dùng CircleCast theo quãng bay để không xuyên qua mục tiêu
        //   khi bay nhanh (sóng kiếm quét bán kính rộng), xử lý va chạm theo thứ tự gần nhất.
        //   Di chuyển, chạy hoạt ảnh, hết thời gian sống thì tắt sáng, nổ (nếu bật) và tự hủy.
        private void Update()
        {
            if (finished) return;
            if (hadOwner && (owner == null || (ownerHealth != null && ownerHealth.IsDead)))
            { finished = true; Destroy(gameObject); return; }
            age += Time.deltaTime;
            Vector2 origin = transform.position;
            float distance = speed * Time.deltaTime;
            if (!decorative && distance > 0f && waveHitRadius > 0f)
            {
                // Wide sweep for enemies only; walls are still resolved by the narrow cast below.
                foreach (var hit in Physics2D.CircleCastAll(origin, waveHitRadius, direction, distance))
                {
                    if (hit.collider == null || hit.collider.gameObject == gameObject) continue;
                    TryDamage(hit.collider);
                    if (finished) return;
                }
            }
            if (!decorative && distance > 0f)
            {
                var hits = Physics2D.CircleCastAll(origin, GetComponent<CircleCollider2D>().radius, direction, distance);
                System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
                foreach (var hit in hits)
                {
                    if (hit.collider == null || hit.collider.gameObject == gameObject) continue;
                    transform.position = origin + direction * hit.distance;
                    OnTriggerEnter2D(hit.collider);
                    if (finished) return;
                }
            }
            transform.position = origin + direction * distance;
            if (animFrames != null && animFrames.Length > 0 && sr != null)
            {
                int idx = Mathf.FloorToInt(age * animFps) % animFrames.Length;
                sr.sprite = animFrames[idx];
            }
            UpdateWaveVisual();
            if (age >= lifetime)
            {
                finished = true;
                if (skillLight != null) skillLight.enabled = false;
                if (spawnImpactOnExpire) SpawnImpactEffect();
                Destroy(gameObject);
            }
        }

        // Mô tả: Va chạm: trúng mục tiêu nhận sát thương thì xử lý trong TryDamage; trúng vật rắn (tường) thì nổ và hủy đạn.
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other == null || decorative || finished)
                return;

            if (TryDamage(other))
                return;

            if (!other.isTrigger)
            {
                finished = true;
                if (skillLight != null) skillLight.enabled = false;
                SpawnImpactEffect();
                DissolveWave();
                Destroy(gameObject);
            }
        }

        // Mô tả: Gây sát thương lên đối tượng có IDamageable (quái, boss, thùng...): bỏ qua chính người bắn,
        //   mỗi mục tiêu chỉ trúng một lần, tạo hiệu ứng trúng, giảm số lần xuyên; hết lượt xuyên thì hủy đạn.
        /// <summary>Damages <paramref name="other"/> if it is a target; returns true when it was one.</summary>
        private bool TryDamage(Collider2D other)
        {
            if (other == null || decorative || finished)
                return false;
            if (owner != null && (other.transform == owner || other.transform.IsChildOf(owner)))
                return true;

            MonoBehaviour[] behaviours = other.GetComponentsInParent<MonoBehaviour>();
            for (int i = 0; i < behaviours.Length; i++)
            {
                if (behaviours[i] is IDamageable damageable)
                {
                    if (!hitTargetIds.Add(behaviours[i].GetInstanceID()))
                        return true;

                    damageable.TakeDamage(damage, direction, knockback);
                    SpawnImpactEffect();
                    remainingHits--;
                    if (remainingHits <= 0)
                    {
                        finished = true;
                        if (skillLight != null) skillLight.enabled = false;
                        DissolveWave();
                        Destroy(gameObject);
                    }
                    return true;
                }
            }
            return false;
        }

        // Mô tả: Vẽ (một lần) sprite mũi tên 16x5 pixel bằng code để dùng khi không có sprite riêng.
        private static Sprite GetOrCreateFallbackArrowSprite()
        {
            if (fallbackArrowSprite != null)
                return fallbackArrowSprite;

            const int w = 16;
            const int h = 5;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            Color clear = new Color(0f, 0f, 0f, 0f);
            Color shaft = new Color(0.92f, 0.85f, 0.72f, 1f);
            Color tip = Color.white;
            Color fletch = new Color(0.85f, 0.85f, 0.9f, 1f);

            Color[] pixels = new Color[w * h];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = clear;

            for (int x = 1; x <= 12; x++)
                pixels[2 * w + x] = shaft;

            pixels[1 * w + 0] = fletch;
            pixels[3 * w + 0] = fletch;
            pixels[1 * w + 1] = fletch;
            pixels[3 * w + 1] = fletch;

            pixels[1 * w + 12] = tip;
            pixels[3 * w + 12] = tip;
            pixels[1 * w + 13] = tip;
            pixels[2 * w + 13] = tip;
            pixels[3 * w + 13] = tip;
            pixels[2 * w + 14] = tip;
            pixels[2 * w + 15] = tip;

            tex.SetPixels(pixels);
            tex.Apply();

            fallbackArrowSprite = Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 32f);
            fallbackArrowSprite.name = "FallbackArrowSprite";
            return fallbackArrowSprite;
        }
    }
}
