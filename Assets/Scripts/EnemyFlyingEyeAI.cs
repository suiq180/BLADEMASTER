using System.Collections;
using UnityEngine;

public class EnemyFlyingEyeAI : MonoBehaviour, IEnemyHealth
{
    [Header("Stats")]
    public int maxHealth = 35;
    [Tooltip("방어력(전투밸런스 기획서 §2). 피해 × (1 − DEF/(DEF+100)). 단계 1에서는 0")]
    public int defense = 0;
    public int projectileDamage = 9;
    public float moveSpeed = 2.4f;
    public float detectRange = 10f;
    public float preferredRange = 5.5f;
    [Tooltip("이 거리 안에 들어와야 공격 모션/발사를 합니다.")]
    public float attackRange = 5.5f;
    public float attackCooldown = 1.4f;
    public float hurtStunDuration = 0.12f;

    [Header("경험치")]
    [Tooltip("이 적을 처치할 때 플레이어가 얻는 XP. 정예 프리팹은 인스펙터에서 상향.")]
    public int xpReward = 9;

    [Header("Flight Motion")]
    public float floatAmplitude = 0.22f;
    public float floatFrequency = 2.5f;
    public float hoverHeightOffset = 1.8f;

    [Header("Shot")]
    public Transform shotPoint;
    public float projectileSpeed = 5.5f;
    public float projectileScaleMultiplier = 3f;
    public GameObject projectileEffectPrefab;
    public LayerMask playerLayer;
    public string attackTriggerName = "isAttacking";

    static RuntimeAnimatorController sBmFlyingEyeAnimator;

    Rigidbody2D rb;
    Animator animator;
    Transform player;
    SpriteRenderer spriteRenderer;
    Collider2D selfCollider;

    float spawnY;
    float lastAttackTime = -999f;
    int currentHealth;
    bool isDead;
    bool isAttacking;
    float nextPlayerLookupTime = 0f;
    float hurtStunUntil = -999f;

    public bool IsAliveForSpawner => !isDead;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        TrySwapMegaclipAnimator();
        spriteRenderer = GetComponent<SpriteRenderer>();
        selfCollider = GetComponent<Collider2D>();
        player = GameRefs.GetPlayerTransform();
        playerLayer = LayerMask.GetMask("PlayerLayers");
        currentHealth = maxHealth;
        spawnY = transform.position.y;
    }

    void TrySwapMegaclipAnimator()
    {
        if (animator == null) return;
        if (animator.runtimeAnimatorController == null) return;
        if (animator.parameterCount > 0) return;

        if (sBmFlyingEyeAnimator == null)
            sBmFlyingEyeAnimator = Resources.Load<RuntimeAnimatorController>("BM/BM_FlyingEye");
        if (sBmFlyingEyeAnimator != null)
            animator.runtimeAnimatorController = sBmFlyingEyeAnimator;
    }

    void FixedUpdate()
    {
        if (isDead || rb == null) return;

        // 자가 복구(2026-09-30): EnemyAI/EnemyDashAI와 동일한 도메인 리로드 디싱크 방지.
        if (rb.bodyType == RigidbodyType2D.Static || (selfCollider != null && !selfCollider.enabled))
        {
            isDead = true;
            return;
        }

        if (player == null && Time.time >= nextPlayerLookupTime)
        {
            player = GameRefs.GetPlayerTransform();
            nextPlayerLookupTime = Time.time + 0.5f;
        }
        if (player == null) return;
        if (isAttacking) return;
        if (Time.time < hurtStunUntil)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 pos = rb.position;
        float targetY = spawnY + hoverHeightOffset + Mathf.Sin(Time.time * floatFrequency) * floatAmplitude;

        float dx = player.position.x - pos.x;
        float absDx = Mathf.Abs(dx);
        float dirX = Mathf.Sign(dx);

        // 2026-09-30 버그수정: absDx <= detectRange 조건 때문에 스폰 위치가 detectRange(10)보다
        // 멀면 플레이어에게 영원히 접근하지 않고 제자리에 떠있기만 해 웨이브가 막히는 문제가
        // 실플레이에서 재현됨(플레이어와 38유닛 이상 떨어진 채 방치). 지상 적(EnemyAI)처럼
        // 거리 제한 없이 항상 접근하도록 수정 — detectRange는 더 이상 이동 게이팅에 쓰지 않음.
        float xVel = 0f;
        if (absDx > preferredRange + 0.6f)
            xVel = dirX * moveSpeed;
        else if (absDx < preferredRange - 0.6f)
            xVel = -dirX * moveSpeed * 0.8f;

        float yVel = (targetY - pos.y) * 3.5f;
        rb.linearVelocity = new Vector2(xVel, yVel);

        if (spriteRenderer != null && Mathf.Abs(dx) > 0.01f)
            spriteRenderer.flipX = dx < 0f;

        if (absDx <= attackRange && Time.time - lastAttackTime >= attackCooldown)
            StartCoroutine(ShootRoutine());
    }

    IEnumerator ShootRoutine()
    {
        isAttacking = true;
        lastAttackTime = Time.time;
        PlayAttackAnimation();
        yield return new WaitForSeconds(0.08f);

        Transform firePoint = shotPoint != null ? shotPoint : transform;
        Vector2 dir = player != null ? ((Vector2)(player.position - firePoint.position)).normalized : Vector2.right;
        SpawnProjectile(firePoint.position, dir);
        yield return new WaitForSeconds(0.1f);
        isAttacking = false;
    }

    void SpawnProjectile(Vector3 pos, Vector2 dir)
    {
        GameObject bullet;
        bool pooled = false;
        if (projectileEffectPrefab != null)
        {
            bullet = EnemyProjectilePool.Spawn(projectileEffectPrefab, pos, Quaternion.identity);
            pooled = bullet != null;
        }
        else
        {
            bullet = new GameObject("FlyingEyeProjectile");
            bullet.transform.position = pos;
            var sr = bullet.AddComponent<SpriteRenderer>();
            sr.sprite = CreateFallbackSprite();
            sr.color = new Color(1f, 0.2f, 0.15f, 1f);
            sr.sortingOrder = 220;
            bullet.transform.localScale = new Vector3(0.35f, 0.35f, 1f);
            bullet.AddComponent<CircleCollider2D>().isTrigger = true;
        }

        EnemyProjectile projectile = bullet.GetComponent<EnemyProjectile>();
        if (projectile == null)
            projectile = bullet.AddComponent<EnemyProjectile>();
        if (pooled)
            projectile.InitPooled(dir, projectileDamage, projectileSpeed, playerLayer, 3f);
        else
            projectile.Init(dir, projectileDamage, projectileSpeed, playerLayer);
    }

    Sprite CreateFallbackSprite()
    {
        Texture2D texture = Texture2D.whiteTexture;
        Rect rect = new Rect(0f, 0f, texture.width, texture.height);
        return Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), 100f);
    }

    void SetTriggerIfExists(string triggerName)
    {
        if (animator == null) return;
        foreach (var parameter in animator.parameters)
        {
            if (parameter.name == triggerName && parameter.type == AnimatorControllerParameterType.Trigger)
            {
                animator.SetTrigger(triggerName);
                return;
            }
        }
    }

    void PlayAttackAnimation()
    {
        if (animator == null) return;

        if (SetTriggerIfExistsAndReturn(attackTriggerName)) return;
        if (SetTriggerIfExistsAndReturn("Attack1")) return;
        if (SetTriggerIfExistsAndReturn("Attack2")) return;

        // Monsters Creatures Fantasy controllers often expose Attack1/Attack2 states.
        if (TryPlayState("Attack1")) return;
        if (TryPlayState("Attack2")) return;
        TryPlayState("isAttacking");
    }

    bool SetTriggerIfExistsAndReturn(string triggerName)
    {
        if (string.IsNullOrEmpty(triggerName) || animator == null) return false;
        foreach (var parameter in animator.parameters)
        {
            if (parameter.name == triggerName && parameter.type == AnimatorControllerParameterType.Trigger)
            {
                animator.SetTrigger(triggerName);
                return true;
            }
        }
        return false;
    }

    bool TryPlayState(string stateName)
    {
        if (string.IsNullOrEmpty(stateName) || animator == null) return false;
        int stateHash = Animator.StringToHash(stateName);
        if (!animator.HasState(0, stateHash)) return false;
        animator.Play(stateHash, 0, 0f);
        return true;
    }

    // IEnemyHealth — 피해는 EnemyDamageBridge를 거쳐 들어옴
    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public void SetMaxHealth(int max, bool refill)
    {
        maxHealth = Mathf.Max(1, max);
        currentHealth = refill ? maxHealth : Mathf.Min(currentHealth, maxHealth);
    }
    public int Defense => defense;
    public bool IsDead => isDead;
    public bool IsBoss => false;

    public void TakeDamage(int damage)
    {
        if (isDead) return;
        StopAllCoroutines();
        isAttacking = false;
        currentHealth -= damage;
        if (AudioManager.Instance != null) AudioManager.Instance.PlayEnemyHit();
        hurtStunUntil = Time.time + Mathf.Max(0.02f, hurtStunDuration);
        rb.linearVelocity = Vector2.zero;
        SetTriggerIfExists("isHurt");
        SetTriggerIfExists("TakeHit");
        if (currentHealth <= 0) Die();
    }

    void Die()
    {
        if (isDead) return;
        isDead = true;
        StopAllCoroutines();
        isAttacking = false;
        if (AudioManager.Instance != null) AudioManager.Instance.PlayEnemyDeath();
        DropManager.TrySpawnAt(transform.position);

        EnemyDeathAnimUtil.SetDeathTriggerOrPlay(animator);
        StartCoroutine(CoFlyingDeathVanish());

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.gravityScale = 0f;
            rb.bodyType = RigidbodyType2D.Static;
            rb.freezeRotation = true;
        }

        Collider2D colHit = GetComponent<Collider2D>();
        if (colHit != null) colHit.enabled = false;

        EnemyDeathAnimUtil.SnapUprightFacingScale(transform);

        StageManager stageManager = GameRefs.GetStageManager();
        if (stageManager != null)
            stageManager.AddKill(xpReward);
    }

    IEnumerator CoFlyingDeathVanish()
    {
        yield return EnemyDeathAnimUtil.RunDeathThenVanish(this, animator, 0.24f);
    }
}
