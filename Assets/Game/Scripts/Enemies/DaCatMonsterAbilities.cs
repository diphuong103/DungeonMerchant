using UnityEngine;
using UnityEngine.SceneManagement;
using DungeonMerchant.Enemies;
using DungeonMerchant.Player;

[DisallowMultipleComponent]
[RequireComponent(typeof(EnemyBrain))]
public sealed class DaCatMonsterAbilities : MonoBehaviour
{
    [SerializeField, Min(0f)] private float sporeRadius;
    [SerializeField, Min(0.1f)] private float sporeDuration = 4f;
    [SerializeField, Min(0.1f)] private float sporeCooldown = 7f;
    [SerializeField, Min(1)] private int sporeDamagePerTick = 3;
    [SerializeField] private float poisonDuration = 4f;
    [SerializeField, Min(0f)] private float deathBurstRadius;
    [SerializeField, Min(0)] private int deathBurstDamage;
    [SerializeField, Min(1)] private int deathBurstPoisonDamage = 4;
    [SerializeField] private float deathBurstPoisonDuration = 3f;
    [SerializeField] private Sprite cloudSprite;

    private EnemyBrain brain;
    private Transform player;
    private PlayerHealth health;
    private GameObject cloud;
    private float cloudExpiresAt;
    private float nextSporeAt;
    private bool cloudApplied;

    private void Awake() => brain = GetComponent<EnemyBrain>();
    private void OnEnable()
    {
        if (brain == null) brain = GetComponent<EnemyBrain>();
        brain.Died += OnMonsterDied;
        nextSporeAt = Time.time + 2f;
    }
    private void OnDisable()
    {
        if (brain != null) brain.Died -= OnMonsterDied;
        if (cloud != null) Destroy(cloud);
        cloud = null;
    }

    private void Update()
    {
        if (sporeRadius <= 0f || brain == null || brain.IsDead) return;
        if (cloud != null)
        {
            if (Time.time >= cloudExpiresAt) { Destroy(cloud); cloud = null; }
            else ApplyCloudIfPlayerEnters();
        }
        if (cloud != null || Time.time < nextSporeAt) return;
        ResolvePlayer();
        if (player == null || health == null || health.IsDead) return;
        if (Vector2.Distance(transform.position, player.position) > sporeRadius) return;
        SpawnSporeCloud();
        nextSporeAt = Time.time + Mathf.Max(0.1f, sporeCooldown);
    }

    private void ResolvePlayer()
    {
        if (player != null) return;
        GameObject target = GameObject.FindGameObjectWithTag("Player");
        if (target == null) return;
        player = target.transform;
        health = target.GetComponent<PlayerHealth>();
    }

    private void SpawnSporeCloud()
    {
        if (cloudSprite == null) return;
        cloud = new GameObject("Poisonous Spore Cloud");
        SceneManager.MoveGameObjectToScene(cloud, gameObject.scene);
        cloud.transform.position = transform.position;
        var renderer = cloud.AddComponent<SpriteRenderer>();
        renderer.sprite = cloudSprite;
        renderer.color = new Color(0.55f, 0.92f, 0.34f, 0.50f);
        renderer.sortingLayerName = "Obstacles";
        renderer.sortingOrder = 12;
        float spriteSize = Mathf.Max(cloudSprite.bounds.size.x, cloudSprite.bounds.size.y);
        cloud.transform.localScale = Vector3.one * (sporeRadius * 2f / Mathf.Max(0.01f, spriteSize));
        cloudExpiresAt = Time.time + sporeDuration;
        cloudApplied = false;
    }

    private void ApplyCloudIfPlayerEnters()
    {
        ResolvePlayer();
        if (cloudApplied || player == null || health == null || health.IsDead) return;
        if (Vector2.Distance(cloud.transform.position, player.position) > sporeRadius) return;
        DaCatPoisonEffect effect = player.GetComponent<DaCatPoisonEffect>();
        if (effect == null) effect = player.gameObject.AddComponent<DaCatPoisonEffect>();
        effect.Apply(sporeDamagePerTick, poisonDuration, 3);
        cloudApplied = true;
    }

    private void OnMonsterDied(EnemyBrain dead)
    {
        if (deathBurstRadius <= 0f || deathBurstDamage <= 0) return;
        ResolvePlayer();
        if (player == null || health == null || health.IsDead || Vector2.Distance(transform.position, player.position) > deathBurstRadius) return;
        Vector2 direction = (Vector2)(player.position - transform.position);
        health.TakeDamage(deathBurstDamage, direction.normalized);
        DaCatPoisonEffect effect = player.GetComponent<DaCatPoisonEffect>();
        if (effect == null) effect = player.gameObject.AddComponent<DaCatPoisonEffect>();
        effect.Apply(deathBurstPoisonDamage, deathBurstPoisonDuration, 3);
    }
}
