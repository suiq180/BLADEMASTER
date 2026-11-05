using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 스테이지 1("어둠의 삼림") 전용 보스 변형. 기본 BossAI와 동일한 스프라이트·애니메이터(Walk/Attack1/Attack2/
/// TakeHit)를 그대로 쓰되, 체력 50% 이하에서 분노 페이즈(이동속도·공격 빈도 증가 + 붉은 펄스 틴트)와
/// 주기적 잡몹 소환(기존 CampaignSpawnTemplates 재사용)을 추가해 같은 스켈레톤이어도 다른 싸움이 되게 한다.
/// 새 아트·애니메이션 불필요 — 틴트·소환 링은 전부 코드로 생성.
/// </summary>
public class EnragedSkeletonBossAI : MonoBehaviour, IEnemyHealth
{
    [Header("Stats")]
    public int maxHealth = 220;
    [Tooltip("방어력(전투밸런스 기획서 §2). 피해 × (1 − DEF/(DEF+100)). 단계 1에서는 0")]
    public int defense = 0;
    public float moveSpeed = 2f;
    public float attackRange = 1.5f;
    public float attackCooldown = 2f;
    public float hurtStunDuration = 0.2f;
    public float hurtStunLockout = 1.0f;
    public int attack1Damage = 15;
    public int attack2Damage = 30;

    [Header("경험치")]
    public int xpReward = 220;

    [Header("Attack Point")]
    public Transform attackPoint;
    public float attackRadius = 1.2f;
    public LayerMask playerLayer;

    [Header("분노 페이즈 (체력 비율 이하에서 발동)")]
    [Range(0f, 1f)] public float enrageHealthRatio = 0.5f;
    public float enrageMoveSpeedMultiplier = 1.4f;
    public float enrageCooldownMultiplier = 0.7f;
    public Color enrageTintColor = new Color(1f, 0.15f, 0.1f, 1f);

    [Header("잡몹 소환")]
    public float summonInterval = 13f;
    public float firstSummonDelay = 6f;
    public int summonMinCount = 1;
    public int summonMaxCount = 2;
    public float summonOffsetX = 2.6f;
    public Color summonFlashColor = new Color(0.7f, 0.35f, 1f, 1f);

    [Header("References")]
    [SerializeField] private SpriteRenderer sr;

    int currentHealth;
    Transform player;
    Rigidbody2D rb;
    Animator animator;
    float lastAttackTime = -Mathf.Infinity;
    bool isAttacking;
    bool isDead;
    bool facingRight = true;
    float nextPlayerLookupTime;
    float hurtStunUntil = -999f;
    float lastStunTime = -999f;

    bool isEnraged;

    public bool IsDead => isDead;
    Color baseColor;
    float nextSummonTime;

    void Awake()
    {
        player = GameRefs.GetPlayerTransform();
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        if (playerLayer.value == 0) playerLayer = LayerMask.GetMask("PlayerLayers");
        currentHealth = maxHealth;
    }

    void OnEnable()
    {
        isDead = false;
        isAttacking = false;
        isEnraged = false;
        currentHealth = maxHealth;
        lastAttackTime = -Mathf.Infinity;
        hurtStunUntil = -999f;
        lastStunTime = -999f;
        nextSummonTime = Time.time + firstSummonDelay;
        if (sr != null) baseColor = sr.color;
        if (rb != null) { rb.linearVelocity = Vector2.zero; rb.bodyType = RigidbodyType2D.Dynamic; }
        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.enabled = true;
        if (animator != null) animator.enabled = true;
    }

    void FixedUpdate()
    {
        if (isDead) return;
        if (player == null && Time.time >= nextPlayerLookupTime)
        {
            player = GameRefs.GetPlayerTransform();
            nextPlayerLookupTime = Time.time + 0.5f;
        }
        if (player == null) return;

        CheckEnrage();
        TickSummon();

        if (Time.time < hurtStunUntil)
        {
            rb.linearVelocity = Vector2.zero;
            SetBoolIfPresent("Walk", false);
            return;
        }

        float distanceX = Mathf.Abs(player.position.x - transform.position.x);
        float effectiveSpeed = isEnraged ? moveSpeed * enrageMoveSpeedMultiplier : moveSpeed;
        float effectiveCooldown = isEnraged ? attackCooldown * enrageCooldownMultiplier : attackCooldown;

        if (isAttacking)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (distanceX <= attackRange)
        {
            rb.linearVelocity = Vector2.zero;

            if (Time.time >= lastAttackTime + effectiveCooldown)
            {
                SetBoolIfPresent("Walk", false);
                lastAttackTime = Time.time;
                isAttacking = true;

                if (Random.value > 0.5f)
                    SetTriggerIfExists("Attack1");
                else
                    SetTriggerIfExists("Attack2");

                StartCoroutine(AttackEndAfterAnim());
            }
        }
        else
        {
            float dir = Mathf.Sign(player.position.x - transform.position.x);
            rb.linearVelocity = new Vector2(dir * effectiveSpeed, rb.linearVelocity.y);
            SetBoolIfPresent("Walk", true);
        }

        FlipSprite();
    }

    void Update()
    {
        if (isDead || !isEnraged || sr == null) return;

        float pulse = 1f + 0.18f * Mathf.Sin(Time.time * 2.2f * Mathf.PI * 2f);
        float blend = Mathf.Clamp01(0.4f * pulse);
        sr.color = Color.Lerp(baseColor, enrageTintColor, blend);
    }

    void CheckEnrage()
    {
        if (isEnraged || isDead) return;
        if (currentHealth > maxHealth * enrageHealthRatio) return;

        isEnraged = true;
        StartCoroutine(EnrageFlash());
    }

    IEnumerator EnrageFlash()
    {
        if (sr == null) yield break;

        float t = 0f;
        const float flashDuration = 0.35f;
        while (t < flashDuration)
        {
            t += Time.deltaTime;
            sr.color = Color.Lerp(enrageTintColor, baseColor, t / flashDuration);
            yield return null;
        }
    }

    void TickSummon()
    {
        if (isDead) return;
        if (Time.time < nextSummonTime) return;

        nextSummonTime = Time.time + summonInterval;
        StartCoroutine(SummonRoutine());
    }

    IEnumerator SummonRoutine()
    {
        if (sr != null)
        {
            Color flashBase = sr.color;
            float t = 0f;
            const float flashDuration = 0.3f;
            while (t < flashDuration)
            {
                t += Time.deltaTime;
                float blend = Mathf.PingPong(t * 6f, 1f);
                sr.color = Color.Lerp(flashBase, summonFlashColor, blend);
                yield return null;
            }
            sr.color = flashBase;
        }

        int count = Random.Range(summonMinCount, summonMaxCount + 1);
        for (int i = 0; i < count; i++)
        {
            float side = (i % 2 == 0) ? 1f : -1f;
            Vector3 spawnPos = transform.position + new Vector3(side * summonOffsetX, 0f, 0f);
            SpawnSummonRing(spawnPos);
            SpawnAdd(spawnPos);
        }
    }

    void SpawnAdd(Vector3 pos)
    {
        GameObject template = Random.value > 0.5f ? CampaignSpawnTemplates.Skeleton : CampaignSpawnTemplates.Goblin;
        if (template == null) return;

        GameObject spawned = Instantiate(template, pos, Quaternion.identity);
        spawned.SetActive(true);

        if (spawned.TryGetComponent<Collider2D>(out var col)) col.enabled = true;
        if (spawned.TryGetComponent<Rigidbody2D>(out var srb) && srb.bodyType != RigidbodyType2D.Dynamic) srb.bodyType = RigidbodyType2D.Dynamic;
        if (spawned.TryGetComponent<Animator>(out var anim)) anim.enabled = true;
    }

    static void SpawnSummonRing(Vector3 pos)
    {
        var go = new GameObject("SummonRing");
        go.transform.position = pos;
        var ringSr = go.AddComponent<SpriteRenderer>();
        ringSr.sprite = GetRingSprite();
        ringSr.color = new Color(0.7f, 0.35f, 1f, 0.8f);
        ringSr.sortingOrder = -1;
        go.transform.localScale = Vector3.one * 0.4f;

        var runner = go.AddComponent<SummonRingFx>();
        runner.Begin(ringSr);
    }

    static Sprite s_ringSprite;
    static Sprite GetRingSprite()
    {
        if (s_ringSprite != null) return s_ringSprite;

        const int size = 96;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Color[] px = new Color[size * size];
        Vector2 center = new Vector2(size / 2f, size / 2f);
        float outer = size / 2f;
        float inner = outer * 0.62f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                float alpha;
                if (dist > outer) alpha = 0f;
                else if (dist < inner) alpha = 0f;
                else
                {
                    float band = (dist - inner) / (outer - inner);
                    alpha = 1f - Mathf.Abs(band - 0.5f) * 2f;
                }
                px[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
            }
        }

        tex.SetPixels(px);
        tex.Apply();

        s_ringSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        return s_ringSprite;
    }

    void FlipSprite()
    {
        float dirX = player.position.x - transform.position.x;
        bool shouldFaceRight = dirX > 0;
        if (shouldFaceRight == facingRight) return;

        facingRight = shouldFaceRight;
        sr.flipX = !facingRight;

        if (attackPoint != null)
        {
            Vector3 ap = attackPoint.localPosition;
            ap.x = Mathf.Abs(ap.x) * (facingRight ? 1 : -1);
            attackPoint.localPosition = ap;
        }
    }

    IEnumerator AttackEndAfterAnim()
    {
        yield return null;
        if (animator != null) animator.Update(0f);
        yield return null;

        float length = 0.6f;
        if (animator != null)
        {
            AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
            if (info.length > 0.05f && !info.loop)
                length = Mathf.Clamp(info.length, 0.15f, 2.5f);
        }

        yield return new WaitForSeconds(length);
        isAttacking = false;
    }

    public void AttackHit(int attackType)
    {
        if (isDead) return;

        int damage = (attackType == 1) ? attack1Damage : attack2Damage;

        Collider2D[] hits = Physics2D.OverlapCircleAll(attackPoint.position, attackRadius, playerLayer);
        foreach (Collider2D hit in hits)
        {
            if (hit.TryGetComponent<PlayerController>(out var playerController))
                playerController.TakeDamage(damage);
        }
    }

    public void AttackEnd()
    {
        isAttacking = false;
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
    public bool IsBoss => true;
    public bool IsEnraged => isEnraged;

    public void TakeDamage(int damage)
    {
        if (isDead) return;

        currentHealth -= damage;
        if (AudioManager.Instance != null) AudioManager.Instance.PlayEnemyHit();

        if (currentHealth <= 0)
        {
            Die();
            return;
        }

        if (Time.time < lastStunTime + Mathf.Max(0f, hurtStunLockout))
            return;

        lastStunTime = Time.time;
        hurtStunUntil = Time.time + Mathf.Max(0.02f, hurtStunDuration);
        isAttacking = false;
        rb.linearVelocity = Vector2.zero;
        SetBoolIfPresent("Walk", false);

        SetTriggerIfExists("TakeHit");
        SetTriggerIfExists("isHurt");
    }

    void Die()
    {
        if (isDead) return;
        isDead = true;
        isAttacking = false;

        if (AudioManager.Instance != null) AudioManager.Instance.PlayBossDeath();
        DropManager.TrySpawnAt(transform.position, true);

        StopAllCoroutines();
        if (sr != null) sr.color = baseColor;
        EnemyDeathAnimUtil.SetDeathTriggerOrPlay(animator);
        rb.linearVelocity = Vector2.zero;
        rb.bodyType = RigidbodyType2D.Static;

        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;

        StartCoroutine(FreezeBossDeathAnim());

        var stageManager = GameRefs.GetStageManager();
        if (stageManager != null) stageManager.AddKill(xpReward);
    }

    IEnumerator FreezeBossDeathAnim()
    {
        yield return EnemyDeathAnimUtil.RunDeathThenVanish(this, animator, 0.72f);
    }

    void SetTriggerIfExists(string param)
    {
        if (animator == null || string.IsNullOrEmpty(param)) return;
        foreach (var p in animator.parameters)
        {
            if (p.name == param && p.type == AnimatorControllerParameterType.Trigger)
            {
                animator.SetTrigger(param);
                return;
            }
        }
    }

    void SetBoolIfPresent(string param, bool value)
    {
        if (animator == null || string.IsNullOrEmpty(param)) return;
        foreach (var p in animator.parameters)
        {
            if (p.name == param && p.type == AnimatorControllerParameterType.Bool)
            {
                animator.SetBool(param, value);
                return;
            }
        }
    }

    void OnDrawGizmosSelected()
    {
        if (attackPoint != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(attackPoint.position, attackRadius);
        }
    }
}

/// <summary>소환 링이 커지며 옅어지다 사라지는 짧은 1회성 이펙트.</summary>
public class SummonRingFx : MonoBehaviour
{
    SpriteRenderer sr;
    Color baseColor;
    const float Duration = 0.5f;

    public void Begin(SpriteRenderer renderer)
    {
        sr = renderer;
        baseColor = sr.color;
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        float t = 0f;
        Vector3 startScale = transform.localScale;
        Vector3 endScale = startScale * 2.4f;
        while (t < Duration)
        {
            t += Time.deltaTime;
            float frac = t / Duration;
            transform.localScale = Vector3.Lerp(startScale, endScale, frac);
            Color c = baseColor;
            c.a = Mathf.Lerp(baseColor.a, 0f, frac);
            sr.color = c;
            yield return null;
        }
        Destroy(gameObject);
    }
}
