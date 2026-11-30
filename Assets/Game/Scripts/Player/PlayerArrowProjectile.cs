using System.Collections.Generic;
using UnityEngine;
using DungeonMerchant.Combat;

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
        private readonly HashSet<int> hitTargetIds = new HashSet<int>();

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
            return proj;
        }

        private void Update()
        {
            age += Time.deltaTime;
            transform.position += (Vector3)(direction * (speed * Time.deltaTime));
            if (age >= lifetime)
                Destroy(gameObject);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other == null)
                return;

            if (owner != null && (other.transform == owner || other.transform.IsChildOf(owner)))
                return;

            MonoBehaviour[] behaviours = other.GetComponentsInParent<MonoBehaviour>();
            for (int i = 0; i < behaviours.Length; i++)
            {
                if (behaviours[i] is IDamageable damageable)
                {
                    if (!hitTargetIds.Add(behaviours[i].GetInstanceID()))
                        return;

                    damageable.TakeDamage(damage, direction, knockback);
                    remainingHits--;
                    if (remainingHits <= 0)
                        Destroy(gameObject);
                    return;
                }
            }

            if (!other.isTrigger)
                Destroy(gameObject);
        }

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
