using System.Collections;
using UnityEngine;

public class EnemyDashAI : MonoBehaviour, IEnemyHealth
{
    [Header("Stats")]
    public int maxHealth = 60;
    [Tooltip("방어력(전투밸런스 기획서 §2). 피해 × (1 − DEF/(DEF+100)). 단계 1에서는 0")]
    public int defense = 0;
    public int contactDamage = 14;
    public float moveSpeed = 2.4f;
    public float chaseRange = 7f;
    public float attackRange = 1.1f;
    public float hurtStunDuration = 0.16f;

    [Header("경험치")]
    [Tooltip("이 적을 처치할 때 플레이어가 얻는 XP. 정예 프리팹은 인스펙터에서 상향.")]
    public int xpReward = 11;

    [Header("Contact strike")]
    public Transform strikeOrigin;
    public float strikeRadius = 0.72f;
    public float meleeAttackCooldown = 1.05f;

    [Header("Dash")]
    public float dashRange = 3.8f;
    public float dashSpeed = 12f;
    public float dashDuration = 0.18f;
    public float dashCooldown = 2.0f;
    [Tooltip("true면 돌진 중 공격 판정/공격 모션을 사용합니다. 기본은 false(접근은 걷기 중심).")]
    public bool dashDealsDamage = false;

    [Header("Target")]
    public LayerMask playerLayer;

    static RuntimeAnimatorController sBmGoblinAnimator;

    Rigidbody2D rb;
    Animator animator;
    SpriteRenderer spriteRenderer;
    Collider2D selfCollider;
    float flipBaseScaleAbsX = 1f;
    Transform player;

    int currentHealth;
    bool isDead;
    bool isDashing;
    bool isAttacking;
    float lastDashTime = -999f;
    float nextPlayerLookupTime = 0f;
    float lastMeleeAttackTime = -999f;
    float hurtStunUntil = -999f;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        selfCollider = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>(true);
        flipBaseScaleAbsX = Mathf.Max(0.0001f, Mathf.Abs(transform.localScale.x));
        TrySwapMegaclipAnimator();
        player = GameRefs.GetPlayerTransform();
        currentHealth = maxHealth;
        playerLayer = LayerMask.GetMask("PlayerLayers");
    }

    void Start() => TrySwapMegaclipAnimator();

    /// <summary>스폰 직후 스탯 적용(스테이지 매니저가 EnemyAI 대신 붙일 때 Awake 이후 값 보정).</summary>
    public void ApplySpawnTemplateStats(int maxHp, int damage, float moveSpeedMul, float atkRange, float meleeCd)
    {
        maxHealth = maxHp;
        contactDamage = damage;
        moveSpeed = moveSpeedMul;
        attackRange = atkRange;
        meleeAttackCooldown = meleeCd;
        currentHealth = maxHealth;
    }

    /// <summary>메가클립(파라미터 0)뿐 아니라, 스켈레톤 복제본은 파라미터는 있어도 클립이 고블린 스프라이트와 불일치 → BM 고블린 FSM으로 통일.</summary>
    void TrySwapMegaclipAnimator()
    {
        if (animator == null) return;

        if (sBmGoblinAnimator == null)
            sBmGoblinAnimator = Resources.Load<RuntimeAnimatorController>("BM/BM_Goblin");
        if (sBmGoblinAnimator == null) return;
        if (animator.runtimeAnimatorController == sBmGoblinAnimator) return;

        var c = animator.runtimeAnimatorController;
        bool useBm =
            c == null
            || animator.parameterCount == 0
            || string.Equals(c.name, "Idle_0", System.StringComparison.Ordinal);

        if (!useBm && c.animationClips != null && c.animationClips.Length > 0)
        {
            string clip0 = c.animationClips[0].name ?? string.Empty;
            if (clip0.IndexOf("Goblin", System.StringComparison.OrdinalIgnoreCase) < 0
                && clip0.IndexOf("BM_Goblin", System.StringComparison.OrdinalIgnoreCase) < 0)
                useBm = true;
        }

        if (useBm)
            animator.runtimeAnimatorController = sBmGoblinAnimator;
    }

    void FixedUpdate()
    {
        if (isDead || rb == null) return;

        // 자가 복구(2026-09-30): 실플레이 중 죽은 채로 있던 개체가 스크립트 재컴파일(도메인 리로드)을
        // 겪으면, 콜라이더 꺼짐·Rigidbody Static처럼 엔진에 직렬화된 "진짜 죽음" 상태는 남는데
        // 직렬화 안 되는 private isDead 필드만 기본값(false)으로 리셋되는 디싱크가 관측됨 —
        // "죽은 것처럼 보이는데 여전히 걷고 공격하는" 유령 몬스터의 원인. 물리 상태를 역으로 검사해
        // 즉시 자가 재정합.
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
        if (isDashing) return;
        if (isAttacking)
        {
            if (rb != null)
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            return;
        }

        if (Time.time < hurtStunUntil)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            SetWalkAnim(false);
            return;
        }

        float distanceX = Mathf.Abs(player.position.x - transform.position.x);
        float dir = Mathf.Sign(player.position.x - transform.position.x);
        Flip(dir);

        if (distanceX <= attackRange)
        {
            if (IsPlayerInStrikeReach())
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                SetWalkAnim(false);
                if (Time.time - lastMeleeAttackTime >= meleeAttackCooldown)
                {
                    StartCoroutine(MeleeAttackRoutine());
                }
            }
            else
            {
                rb.linearVelocity = new Vector2(dir * moveSpeed * 0.85f, rb.linearVelocity.y);
                SetWalkAnim(true);
            }
            return;
        }

        if (distanceX <= dashRange && Time.time - lastDashTime >= dashCooldown)
        {
            StartCoroutine(DashRoutine(dir));
            return;
        }

        if (distanceX <= chaseRange)
        {
            rb.linearVelocity = new Vector2(dir * moveSpeed, rb.linearVelocity.y);
            SetWalkAnim(true);
        }
        else
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            SetWalkAnim(false);
        }
    }

    IEnumerator DashRoutine(float dir)
    {
        isDashing = true;
        lastDashTime = Time.time;
        SetWalkAnim(true);

        float endTime = Time.time + dashDuration;
        while (Time.time < endTime && !isDead)
        {
            rb.linearVelocity = new Vector2(dir * dashSpeed, rb.linearVelocity.y);
            if (dashDealsDamage)
                TryHitPlayer();
            yield return null;
        }

        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        isDashing = false;
        SetWalkAnim(false);
    }

    IEnumerator MeleeAttackRoutine()
    {
        isAttacking = true;
        lastMeleeAttackTime = Time.time;
        if (rb != null)
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        SetWalkAnim(false);
        PlayAttackAnimation();
        yield return new WaitForSeconds(0.08f);
        if (!isDead) TryHitPlayer();
        yield return new WaitForSeconds(0.55f);
        isAttacking = false;
    }

    Vector2 StrikeWorldPosition =>
        strikeOrigin != null ? (Vector2)strikeOrigin.position : (Vector2)transform.position;

    bool IsPlayerInStrikeReach()
    {
        if (player == null) return false;

        Vector2 origin = StrikeWorldPosition;
        float rad = Mathf.Max(0.05f, strikeRadius + 0.04f);
        float maxVerticalGap = Mathf.Max(0.45f, strikeRadius * 1.05f);

        if (Mathf.Abs(player.position.y - origin.y) > maxVerticalGap) return false;

        Collider2D playerCollider = player.GetComponent<Collider2D>();
        Vector2 targetPoint = playerCollider != null
            ? playerCollider.ClosestPoint(origin)
            : (Vector2)player.position;

        return (targetPoint - origin).sqrMagnitude <= rad * rad;
    }

    void TryHitPlayer()
    {
        // 방어적 가드(2026-09-30): 호출부는 이미 !isDead를 체크하지만, 죽은 뒤에도 접근하면 맞는다는
        // 신고가 있어 이 메서드 자체에도 이중으로 걸어둠.
        if (isDead) return;
        Collider2D hit = Physics2D.OverlapCircle(StrikeWorldPosition, Mathf.Max(0.05f, strikeRadius), playerLayer);
        if (hit != null && hit.TryGetComponent<PlayerController>(out var pc))
            pc.TakeDamage(contactDamage);
    }

    void Flip(float dir)
    {
        if (Mathf.Abs(dir) < 0.01f) return;
        if (spriteRenderer != null)
        {
            spriteRenderer.flipX = dir < 0f;
            Vector3 s = transform.localScale;
            s.x = flipBaseScaleAbsX;
            transform.localScale = s;
            return;
        }

        Vector3 sc = transform.localScale;
        sc.x = dir > 0f ? flipBaseScaleAbsX : -flipBaseScaleAbsX;
        transform.localScale = sc;
    }

    void SetWalkAnim(bool on)
    {
        if (animator == null) return;
        if (HasBool("isWalking"))
        {
            animator.SetBool("isWalking", on);
            return;
        }
        if (HasBool("Walk"))
            animator.SetBool("Walk", on);
    }

    bool HasBool(string param)
    {
        if (animator == null) return false;
        foreach (var p in animator.parameters)
            if (p.name == param && p.type == AnimatorControllerParameterType.Bool) return true;
        return false;
    }

    void SetTriggerIfExists(string param)
    {
        if (animator == null) return;
        foreach (var p in animator.parameters)
        {
            if (p.name == param && p.type == AnimatorControllerParameterType.Trigger)
            {
                animator.SetTrigger(param);
                return;
            }
        }
    }

    void PlayAttackAnimation()
    {
        if (animator == null) return;
        if (SetTriggerIfExistsAndReturn("isAttacking")) return;
        if (SetTriggerIfExistsAndReturn("Attack1")) return;
        if (SetTriggerIfExistsAndReturn("Attack2")) return;
        if (TryPlayState("Attack1")) return;
        if (TryPlayState("Attack2")) return;
        TryPlayState("isAttacking");
    }

    bool SetTriggerIfExistsAndReturn(string param)
    {
        if (string.IsNullOrEmpty(param) || animator == null) return false;
        foreach (var p in animator.parameters)
        {
            if (p.name == param && p.type == AnimatorControllerParameterType.Trigger)
            {
                animator.SetTrigger(param);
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
        isDashing = false;
        isAttacking = false;
        currentHealth -= damage;
        if (AudioManager.Instance != null) AudioManager.Instance.PlayEnemyHit();
        hurtStunUntil = Time.time + Mathf.Max(0.02f, hurtStunDuration);
        if (rb != null) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        SetWalkAnim(false);
        SetTriggerIfExists("isHurt");
        SetTriggerIfExists("TakeHit");
        if (currentHealth <= 0) Die();
    }

    void Die()
    {
        if (isDead) return;
        isDead = true;
        StopAllCoroutines();
        isDashing = false;
        isAttacking = false;

        if (AudioManager.Instance != null) AudioManager.Instance.PlayEnemyDeath();
        DropManager.TrySpawnAt(transform.position);
        rb.linearVelocity = Vector2.zero;
        rb.bodyType = RigidbodyType2D.Static;

        var col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;

        EnemyDeathAnimUtil.SetDeathTriggerOrPlay(animator);
        StartCoroutine(CoDashDeathFreeze());

        var stage = GameRefs.GetStageManager();
        if (stage != null) stage.AddKill(xpReward);
    }

    IEnumerator CoDashDeathFreeze()
    {
        yield return EnemyDeathAnimUtil.RunDeathThenVanish(this, animator, 0.3f);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.25f, 0.25f, 1f);
        Vector3 o = StrikeWorldPosition;
        Gizmos.DrawWireSphere(o, strikeRadius);
        Gizmos.color = new Color(1f, 0.65f, 0.35f, 1f);
        Gizmos.DrawWireSphere(transform.position, attackRange);
        Gizmos.color = new Color(1f, 0.7f, 0.2f, 1f);
        Gizmos.DrawWireSphere(transform.position, dashRange);
    }
}
