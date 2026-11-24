using UnityEngine;

static class EnemyProjectileVisual
{
    public const float SpeedScale = 0.68f;
    /// <summary>루트 Transform 기준 월드에 보이기 좋은 고정 크기(비균등 스케일 제거).</summary>
    public const float UniformWorldScale = 0.2f;
    static readonly Color ProjectileTint = new Color(1f, 0.18f, 0.14f, 1f);

    public static void ApplyUniformScale(Transform t)
    {
        if (t == null) return;
        t.localScale = new Vector3(UniformWorldScale, UniformWorldScale, 1f);
    }

    public static void ApplyTint(GameObject root)
    {
        if (root == null) return;
        var renderers = root.GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
                renderers[i].color = ProjectileTint;
        }
    }

    public static void ApplyPresentation(GameObject root)
    {
        if (root == null) return;
        ApplyUniformScale(root.transform);
        ApplyTint(root);
    }
}

public class EnemyProjectile : MonoBehaviour
{
    public int damage = 8;
    public float speed = 9f;
    public float lifeTime = 3f;
    public LayerMask playerLayer;
    /// <summary>true면 Init에서 공용 크기·색(EnemyProjectileVisual)을 덮어쓰지 않는다. 직접 그림을 만든 투사체용.</summary>
    public bool keepOwnVisual;

    Vector2 direction = Vector2.right;
    bool usePooling = false;

    public void Init(Vector2 dir, int projectileDamage, float projectileSpeed, LayerMask hitLayer)
    {
        direction = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right;
        damage = projectileDamage;
        speed = Mathf.Max(1.5f, projectileSpeed * EnemyProjectileVisual.SpeedScale);
        playerLayer = hitLayer;
        usePooling = false;
        if (!keepOwnVisual)
            EnemyProjectileVisual.ApplyPresentation(gameObject);
    }

    public void InitPooled(Vector2 dir, int projectileDamage, float projectileSpeed, LayerMask hitLayer, float pooledLifetime)
    {
        direction = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right;
        damage = projectileDamage;
        speed = Mathf.Max(1.5f, projectileSpeed * EnemyProjectileVisual.SpeedScale);
        playerLayer = hitLayer;
        lifeTime = pooledLifetime;
        usePooling = true;
        CancelInvoke();
        Invoke(nameof(ReleaseOrDestroy), Mathf.Max(0.01f, lifeTime));
        if (!keepOwnVisual)
            EnemyProjectileVisual.ApplyPresentation(gameObject);
    }

    void Start()
    {
        if (!usePooling)
            Destroy(gameObject, lifeTime);
    }

    void Update()
    {
        transform.position += (Vector3)(direction * speed * Time.deltaTime);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (((1 << other.gameObject.layer) & playerLayer.value) == 0) return;

        if (other.TryGetComponent<PlayerController>(out var pc))
        {
            // 저스트 회피로 피했으면 사라지지 않고 몸을 지나감(저스트회피 기획서 §2.3)
            var outcome = pc.TakeDamage(damage, HitKind.Projectile);
            if (outcome == DamageOutcome.JustDodged || pc.PassThroughProjectiles) return;
        }

        ReleaseOrDestroy();
    }

    void OnDisable()
    {
        CancelInvoke();
    }

    void ReleaseOrDestroy()
    {
        if (usePooling)
            EnemyProjectilePool.Release(gameObject);
        else
            Destroy(gameObject);
    }
}
