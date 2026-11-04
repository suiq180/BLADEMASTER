using UnityEngine;
using System.Collections;

public class BossAI : MonoBehaviour, IEnemyHealth
{
    [Header("Stats")]
    public int maxHealth = 200;
    [Tooltip("방어력(전투밸런스 기획서 §2). 피해 × (1 − DEF/(DEF+100)). 단계 1에서는 0")]
    public int defense = 0;
    public float moveSpeed = 2f;
    public float attackRange = 1.5f;
    public float attackCooldown = 2f;
    public float hurtStunDuration = 0.2f;
    [Tooltip("경직 후 이 시간 동안은 재경직되지 않음(HP는 깎임). 빠른 평타로 인한 영구 스턴락 방지.")]
    public float hurtStunLockout = 1.0f;
    public int attack1Damage = 15;
    public int attack2Damage = 30;

    [Header("경험치")]
    [Tooltip("보스 처치 시 플레이어가 얻는 XP. 처치당 잡몹의 20~25배 → 연속 레벨업 유도.")]
    public int xpReward = 200;

    [Header("Attack Point")]
    public Transform attackPoint;
    public float attackRadius = 1.2f;
    public LayerMask playerLayer;

    [Header("References")]
    [SerializeField] private SpriteRenderer sr;

    private int currentHealth;
    private Transform player;
    private Rigidbody2D rb;
    private Animator animator;
    private float lastAttackTime = -Mathf.Infinity;
    private bool isAttacking = false;
    private bool isDead = false;
    private bool facingRight = true;
    private float nextPlayerLookupTime = 0f;
    private float hurtStunUntil = -999f;
    private float lastStunTime = -999f;

    public bool IsDead => isDead;

    /// <summary>튜토리얼 보스 열화판(2026-10-28): 체력·공격력에 배율을 곱하고 풀피로 시작.</summary>
    public void ApplyTutorialScale(float multiplier)
    {
        maxHealth = Mathf.Max(1, Mathf.RoundToInt(maxHealth * multiplier));
        attack1Damage = Mathf.Max(1, Mathf.RoundToInt(attack1Damage * multiplier));
        attack2Damage = Mathf.Max(1, Mathf.RoundToInt(attack2Damage * multiplier));
        xpReward = 0;
        currentHealth = maxHealth;
    }

    void Awake()
    {
        player = GameRefs.GetPlayerTransform();
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        currentHealth = maxHealth;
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
        if (Time.time < hurtStunUntil)
        {
            rb.linearVelocity = Vector2.zero;
            SetBoolIfPresent("Walk", false);
            return;
        }

        float distanceX = Mathf.Abs(player.position.x - transform.position.x);

        if (isAttacking)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (distanceX <= attackRange)
        {
            rb.linearVelocity = Vector2.zero;

            if (Time.time >= lastAttackTime + attackCooldown)
            {
                SetBoolIfPresent("Walk", false);
                lastAttackTime = Time.time;
                isAttacking = true;

                if (Random.value > 0.5f)
                    SetTriggerIfExists("Attack1");
                else
                    SetTriggerIfExists("Attack2");

                // 애니메이션 이벤트 없이 코루틴으로 공격 종료 처리
                StartCoroutine(AttackEndAfterAnim());
            }
        }
        else
        {
            MoveTowardsPlayer();
        }

        FlipSprite();
    }

    IEnumerator AttackEndAfterAnim()
    {
        // 트리거 소비·전이 완료 대기. 한 프레임만으론 아직 Idle/Walk 상태라
        // 그 클립 길이를 잘못 읽을 수 있어(루프면 특히), 두 프레임 + 루프/길이 가드.
        yield return null;
        if (animator != null) animator.Update(0f);
        yield return null;

        float length = 0.6f; // 폴백
        if (animator != null)
        {
            AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
            if (info.length > 0.05f && !info.loop)
                length = Mathf.Clamp(info.length, 0.15f, 2.5f);
        }

        yield return new WaitForSeconds(length);
        isAttacking = false;
    }

    void MoveTowardsPlayer()
    {
        float dir = Mathf.Sign(player.position.x - transform.position.x);
        rb.linearVelocity = new Vector2(dir * moveSpeed, rb.linearVelocity.y);
        SetBoolIfPresent("Walk", true);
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

    public void AttackHit(int attackType)
    {
        if (isDead) return;

        int damage = (attackType == 1) ? attack1Damage : attack2Damage;

        Collider2D[] hits = Physics2D.OverlapCircleAll(attackPoint.position, attackRadius, playerLayer);
        foreach (Collider2D hit in hits)
        {
            if (hit.TryGetComponent<PlayerController>(out var playerController))
            {
                playerController.TakeDamage(damage);
            }
        }
    }

    // 애니메이션 이벤트로 연결해도 되고 안 해도 됨 (코루틴이 처리)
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
    public bool IsBoss => true;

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

        // 경직 저항: 최근 경직 후 hurtStunLockout 동안은 HP만 깎이고 행동은 유지.
        // (빠른 평타로 보스를 영구 스턴락하던 문제 방지)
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