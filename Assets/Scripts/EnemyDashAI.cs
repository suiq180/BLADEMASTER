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
    [Tooltip("공격 모션 시작 → 판정까지(초). 고블린 0.08. 버섯은 팔이 뻗는 7번째 프레임(0.5초) — 그 전까지가 예고")]
    public float meleeHitDelay = 0.08f;
    [Tooltip("보완목록 FX-2: 공격 모션 전에 머리 위 \"!\"를 띄우고 기다리는 시간. 버섯처럼 모션 자체가 느린 적은 0(모션 중에 \"!\")")]
    public float meleeTelegraph = EnemyAttackTelegraph.DefaultDuration;

    [Header("Charge (Attack2 들이받기 — 버섯 괴물, 보완목록 §4.1)")]
    [Tooltip("켜면 거리 chargeMinRange~chargeMaxRange에서 예고 후 짧게 돌진하며 접촉 피해")]
    public bool chargeEnabled = false;
    public float chargeMinRange = 2.5f;
    public float chargeMaxRange = 5f;
    [Tooltip("돌진 거리(유닛)")]
    public float chargeDistance = 2.5f;
    public float chargeSpeed = 9f;
    public float chargeCooldown = 4f;
    [Tooltip("예고 시간: 몸을 낮춘 첫 프레임에서 멈추고 붉게 깜빡임")]
    public float chargeTelegraph = 0.4f;
    [Tooltip("돌진 피해 = contactDamage × 이 값(버섯 18/14). 웨이브·스테이지 배율이 contactDamage에 들어가므로 비율로 둠")]
    public float chargeDamageMul = 18f / 14f;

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
    bool isCharging;
    Color chargeRestoreColor = Color.white;
    float lastChargeTime = -999f;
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
        // BM_ 전용 컨트롤러(버섯 괴물 BM_Mushroom 등)는 그대로 둠 — 고블린으로 바꾸면 그림이 고블린이 됨
        if (c != null && c.name.StartsWith("BM_", System.StringComparison.Ordinal)) return;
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
        if (isDashing || isCharging) return;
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
                    // 보완목록 ST-8: 정예·크림슨 고블린은 쿨이 돌면 2연타(Attack2). 버섯(돌진형)은 제외
                    if (!chargeEnabled && IsElite && Time.time - lastEliteComboTime >= EliteComboCooldown)
                        StartCoroutine(EliteComboRoutine());
                    else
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

        if (chargeEnabled && distanceX >= chargeMinRange && distanceX <= chargeMaxRange
            && Time.time - lastChargeTime >= chargeCooldown && IsPlayerAtSameHeight())
        {
            StartCoroutine(ChargeRoutine(dir));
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
        float hitDelay = Mathf.Max(0.02f, meleeHitDelay);
        // 예고: 대기 시간이 있으면 "!" 후 모션, 없으면 모션 시작부터 판정까지 "!"
        EnemyAttackTelegraph.Show(gameObject, meleeTelegraph > 0f ? meleeTelegraph : hitDelay);
        if (meleeTelegraph > 0f)
        {
            yield return new WaitForSeconds(meleeTelegraph);
            if (isDead) yield break;
        }
        PlayAttackAnimation();
        yield return new WaitForSeconds(hitDelay);
        if (!isDead) TryHitPlayer();
        yield return new WaitForSeconds(Mathf.Max(0.15f, 0.63f - hitDelay));
        isAttacking = false;
    }

    const float EliteComboCooldown = 5f, EliteComboDamageMul = 0.7f;
    // Attack2 8프레임 중 3·7번째 베기. 플레이어 피격 무적(0.35초)보다 간격을 넓혀 두 번째도 들어가게
    static readonly float[] EliteComboHitTimes = { 0.17f, 0.55f };
    float lastEliteComboTime = -999f;
    bool? isEliteCached;
    bool IsElite => isEliteCached ??= GetComponent<EliteMarker>() != null;

    /// <summary>정예 2연타: "!" 예고 → Attack2 모션, 베기마다 공격력의 70%.</summary>
    IEnumerator EliteComboRoutine()
    {
        isAttacking = true;
        lastMeleeAttackTime = Time.time;
        lastEliteComboTime = Time.time;
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        SetWalkAnim(false);

        EnemyAttackTelegraph.Show(gameObject, EnemyAttackTelegraph.DefaultDuration);
        yield return new WaitForSeconds(EnemyAttackTelegraph.DefaultDuration);
        if (isDead) yield break;

        if (!SetTriggerIfExistsAndReturn("Attack2")) TryPlayState("Attack2");
        int dmg = Mathf.Max(1, Mathf.RoundToInt(contactDamage * EliteComboDamageMul));
        float elapsed = 0f;
        foreach (float hitAt in EliteComboHitTimes)
        {
            yield return new WaitForSeconds(hitAt - elapsed);
            elapsed = hitAt;
            if (isDead) yield break;
            TryHitPlayer(dmg);
        }
        yield return new WaitForSeconds(0.3f);
        isAttacking = false;
    }

    /// <summary>들이받기: 예고(첫 프레임 정지 + 깜빡임) → chargeDistance만큼 돌진, 한 번만 피해. 막히면 거기서 멈춤.</summary>
    IEnumerator ChargeRoutine(float dir)
    {
        isCharging = true;
        lastChargeTime = Time.time;
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        SetWalkAnim(false);
        SetTriggerIfExists("Attack2");

        // 예고: 애니메이터를 멈춰 몸을 낮춘 첫 프레임을 유지하고 흰색으로 깜빡임
        yield return null;
        float savedSpeed = animator != null ? animator.speed : 1f;
        if (animator != null) animator.speed = 0f;
        Color baseColor = spriteRenderer != null ? spriteRenderer.color : Color.white;
        chargeRestoreColor = baseColor;
        EnemyAttackTelegraph.Show(gameObject, chargeTelegraph);
        float telegraphEnd = Time.time + Mathf.Max(0f, chargeTelegraph);
        while (Time.time < telegraphEnd && !isDead)
        {
            if (spriteRenderer != null)
                spriteRenderer.color = Mathf.Repeat(Time.time, 0.12f) < 0.06f ? baseColor * new Color(1f, 0.45f, 0.45f, 1f) : baseColor;   // 기본 스프라이트 셰이더는 1 이상으로 밝아지지 않아 붉게 깜빡임
            yield return null;
        }
        if (spriteRenderer != null) spriteRenderer.color = baseColor;
        if (animator != null) animator.speed = savedSpeed;
        if (isDead) yield break;

        bool hit = false;
        int chargeDamage = Mathf.Max(1, Mathf.RoundToInt(contactDamage * chargeDamageMul));
        float startX = transform.position.x;
        float maxTime = chargeDistance / Mathf.Max(0.1f, chargeSpeed) + 0.1f;
        float endTime = Time.time + maxTime;
        while (Time.time < endTime && !isDead && Mathf.Abs(transform.position.x - startX) < chargeDistance)
        {
            rb.linearVelocity = new Vector2(dir * chargeSpeed, rb.linearVelocity.y);
            if (!hit) hit = TryHitPlayer(chargeDamage);
            yield return new WaitForFixedUpdate();
            // 벽·화면 끝에 막혀 거의 안 움직이면 멈춤
            if (Mathf.Abs(rb.linearVelocity.x) < chargeSpeed * 0.2f) break;
        }

        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        yield return new WaitForSeconds(0.25f);
        isCharging = false;
    }

    /// <summary>돌진 코루틴이 피격·사망으로 끊겼을 때 예고 중 멈춘 애니메이터·깜빡임 색을 되돌림.</summary>
    void CancelCharge()
    {
        EnemyAttackTelegraph.Hide(gameObject);
        if (!isCharging) return;
        isCharging = false;
        if (animator != null && animator.speed == 0f) animator.speed = 1f;
        if (spriteRenderer != null) spriteRenderer.color = chargeRestoreColor;   // 독버섯 보라 틴트 유지
    }

    bool IsPlayerAtSameHeight() =>
        player != null && Mathf.Abs(player.position.y - transform.position.y) <= 1.2f;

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

    void TryHitPlayer() => TryHitPlayer(contactDamage);

    bool TryHitPlayer(int damage)
    {
        // 방어적 가드(2026-09-30): 호출부는 이미 !isDead를 체크하지만, 죽은 뒤에도 접근하면 맞는다는
        // 신고가 있어 이 메서드 자체에도 이중으로 걸어둠.
        if (isDead) return false;
        Collider2D hit = Physics2D.OverlapCircle(StrikeWorldPosition, Mathf.Max(0.05f, strikeRadius), playerLayer);
        if (hit != null && hit.TryGetComponent<PlayerController>(out var pc))
        {
            pc.TakeDamage(damage);
            return true;
        }
        return false;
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
        CancelCharge();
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
        CancelCharge();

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
