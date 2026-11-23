using UnityEngine;
using System.Collections;

public class EnemyAI : MonoBehaviour, IEnemyHealth
{
    [Header("Stats")]
    public int maxHealth = 50;
    [Tooltip("방어력(전투밸런스 기획서 §2). 피해 × (1 − DEF/(DEF+100)). 단계 1에서는 0")]
    public int defense = 0;
    public int attackDamage = 10;
    public float moveSpeed = 3f;
    public float attackRange = 1.0f;
    public float attackCooldown = 1.0f;

    [Header("경험치")]
    [Tooltip("이 적을 처치할 때 플레이어가 얻는 XP. 정예 프리팹은 인스펙터에서 상향.")]
    public int xpReward = 8;

    [Header("튜토리얼")]
    [Tooltip("켜면 이동·공격하지 않는 연습용 더미(TutorialWaveController가 런타임에 세팅). 피격·처치는 그대로.")]
    public bool isTrainingDummy;

    [Header("Attack Point")]
    public Transform attackPoint;
    public float attackRadius = 0.8f;
    public LayerMask playerLayer;

    [Header("Hurt")]
    public float hurtStunDuration = 0.12f;
    public float hitFlashDuration = 0.15f;

    private int currentHealth;
    private Transform player;
    private Rigidbody2D rb;
    private Animator animator;
    private SpriteRenderer sr;
    private Collider2D selfCollider;
    private float lastAttackTime = -999f;
    private float attackStartedAt = -999f;
    private bool isAttacking = false;
    private bool isDead = false;
    private float nextPlayerLookupTime = 0f;
    private float hurtStunUntil = -999f;
    private Coroutine hitFlashRoutine;
    private Color baseColor = Color.white;

    /// 다른 컴포넌트(개구리 방패병 막기 등)가 잠시 이동·공격을 멈추게 할 때 켬. 바라보는 방향은 계속 갱신.
    [System.NonSerialized] public bool holdPosition;
    public bool IsAttacking => isAttacking;

    void Awake()
    {
        player = GameRefs.GetPlayerTransform();
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();
        if (sr == null) sr = GetComponentInChildren<SpriteRenderer>();
        if (sr != null) baseColor = sr.color;
        selfCollider = GetComponent<Collider2D>();
        currentHealth = maxHealth;
        playerLayer = LayerMask.GetMask("PlayerLayers");
    }

    void FixedUpdate()
    {
        if (isDead) return;

        // 자가 복구(2026-09-30): 스크립트 재컴파일(도메인 리로드) 중 죽은 개체가 있으면, 콜라이더
        // 꺼짐·Rigidbody Static 같은 엔진 직렬화 상태는 남는데 비직렬화 private isDead 필드만
        // false로 리셋되는 디싱크가 관측됨 — "죽은 것처럼 보이는데 계속 공격하는" 원인. 물리 상태로
        // 역추적해 즉시 자가 재정합.
        if ((rb != null && rb.bodyType == RigidbodyType2D.Static) || (selfCollider != null && !selfCollider.enabled))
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

        if (rb == null) return;

        if (Time.time < hurtStunUntil)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (isTrainingDummy)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            SetAnim("isWalking", false);
            FlipSprite();
            return;
        }

        // safety: auto-exit attack state if animation event never fires
        if (isAttacking && Time.time > attackStartedAt + attackCooldown + 1.5f)
            isAttacking = false;

        if (isAttacking)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (holdPosition)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            SetAnim("isWalking", false);
            FlipSprite();
            return;
        }

        float distanceX = Mathf.Abs(player.position.x - transform.position.x);

        if (distanceX <= attackRange)
        {
            rb.linearVelocity = Vector2.zero;
            SetAnim("isWalking", false);

            if (Time.time >= lastAttackTime + attackCooldown)
            {
                // 보완목록 FX-2: 바로 휘두르지 않고 "!" 예고 후 공격 모션
                isAttacking = true;
                attackStartedAt = Time.time;
                lastAttackTime = Time.time;
                StartCoroutine(TelegraphThenAttack());
            }
        }
        else
        {
            MoveTowardsPlayerX();
        }

        FlipSprite();
    }

    IEnumerator TelegraphThenAttack()
    {
        EnemyAttackTelegraph.Show(gameObject, EnemyAttackTelegraph.DefaultDuration);
        yield return new WaitForSeconds(EnemyAttackTelegraph.DefaultDuration);
        if (isDead) yield break;
        TriggerAnim("isAttacking");   // 판정은 애니메이션 이벤트 AttackHit
    }

    void MoveTowardsPlayerX()
    {
        float direction = Mathf.Sign(player.position.x - transform.position.x);
        rb.linearVelocity = new Vector2(direction * moveSpeed, rb.linearVelocity.y);
        SetAnim("isWalking", true);
    }

    void FlipSprite()
    {
        float dirX = player.position.x - transform.position.x;
        Vector3 scale = transform.localScale;
        scale.x = (dirX > 0) ? Mathf.Abs(scale.x) : -Mathf.Abs(scale.x);
        transform.localScale = scale;
    }

    void SetAnim(string param, bool value)
    {
        if (animator != null) animator.SetBool(param, value);
    }

    void TriggerAnim(string param)
    {
        if (animator != null) animator.SetTrigger(param);
    }

    public void AttackHit()
    {
        if (isDead) return;
        if (attackPoint == null) return;

        Collider2D[] hits = Physics2D.OverlapCircleAll(attackPoint.position, attackRadius, playerLayer);
        foreach (Collider2D hit in hits)
        {
            if (hit.TryGetComponent<PlayerController>(out var pc))
                pc.TakeDamage(attackDamage);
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
    public bool IsBoss => false;

    public void TakeDamage(int damage)
    {
        if (isDead) return;

        currentHealth -= damage;
        hurtStunUntil = Time.time + Mathf.Max(0.02f, hurtStunDuration);

        if (!isAttacking && !holdPosition) TriggerAnim("isHurt");   // 막기 중엔 막기 모션 유지

        BeginHitFlash();

        if (currentHealth <= 0)
        {
            Die();
            StageManager stageManager = GameRefs.GetStageManager();
            if (stageManager != null) stageManager.AddKill(xpReward);
        }
    }

    void BeginHitFlash()
    {
        if (sr == null) return;
        // 깜빡이는 중이 아니면 지금 색을 원래 색으로 기억 — 런타임 정예는 Awake 뒤에 금색이 칠해짐(MonsterSpawner)
        if (hitFlashRoutine == null) baseColor = sr.color;
        if (hitFlashRoutine != null) StopCoroutine(hitFlashRoutine);
        hitFlashRoutine = StartCoroutine(HitFlashRoutine());
    }

    IEnumerator HitFlashRoutine()
    {
        sr.color = new Color(1f, 0.3f, 0.3f, 1f);
        yield return new WaitForSecondsRealtime(hitFlashDuration);
        sr.color = baseColor;   // 흰색으로 돌리면 정예 금색 틴트가 첫 피격에 사라졌음
        hitFlashRoutine = null;
    }

    void Die()
    {
        if (isDead) return;
        isDead = true;

        if (hitFlashRoutine != null) { StopCoroutine(hitFlashRoutine); hitFlashRoutine = null; }
        if (sr != null) sr.color = baseColor;

        TriggerAnim("isDead");
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.bodyType = RigidbodyType2D.Static;
        }

        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;

        // this.enabled는 끄지 않음 — FixedUpdate 상단의 자가복구 가드(도메인 리로드 디싱크 감지)가
        // 계속 돌아야 함. EnemyDashAI/EnemyRangedAI와 동일하게 사망 애니 재생 후 실제로 제거(시체 안 남김).
        StartCoroutine(EnemyDeathAnimUtil.RunDeathThenVanish(this, animator, 0.8f));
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
