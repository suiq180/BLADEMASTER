using System.Collections;
using UnityEngine;

public class EnemyRangedAI : MonoBehaviour, IEnemyHealth
{
    [Header("Stats")]
    public int maxHealth = 45;
    [Tooltip("방어력(전투밸런스 기획서 §2). 피해 × (1 − DEF/(DEF+100)). 단계 1에서는 0")]
    public int defense = 0;
    public int projectileDamage = 8;
    public float moveSpeed = 2.2f;
    public float detectRange = 8f;
    public float preferredMinRange = 3.5f;
    public float preferredMaxRange = 5.2f;
    public float shotCooldown = 1.2f;
    public float hurtStunDuration = 0.14f;

    [Header("경험치")]
    [Tooltip("이 적을 처치할 때 플레이어가 얻는 XP. 정예 프리팹은 인스펙터에서 상향.")]
    public int xpReward = 11;

    [Header("Shot")]
    public Transform shotPoint;
    public float shotRadius = 0.4f;
    public LayerMask playerLayer;
    public string attackTriggerName = "isAttacking";

    [Header("포물선 투척 (개구리 투척병, 비우면 기존 즉발 판정)")]
    [Tooltip("물약 스프라이트(여러 개면 무작위). 있으면 즉발 판정 대신 포물선 투척 + 독 장판")]
    public Sprite[] lobSprites;
    [Tooltip("투척 트리거 후 물약이 손을 떠나는 시점(초)")] public float lobReleaseDelay = 0.4f;
    public float lobFlightTime = 0.8f;
    public float lobArcHeight = 2.2f;
    public float lobSpriteScale = 3f;
    public Sprite[] poolFrames;
    public float poolDuration = 2f;
    [Tooltip("장판 초당 피해 = 투척 피해(projectileDamage) × 이 값. 기본 10 × 0.4 = 초당 4")] public float poolDpsPerDamage = 0.4f;
    public float poolRadius = 0.8f;
    public float poolScale = 3f;

    [Header("근접 혀 공격 (개구리 투척병)")]
    [Tooltip("0이면 끔. 이 거리 안으로 붙으면 혀 공격")] public float tongueRange = 0f;
    [Tooltip("혀 공격 피해 = projectileDamage × 이 값")] public float tongueDamageMul = 0.8f;
    public float tongueCooldown = 1.6f;
    public float tongueHitDelay = 0.45f;
    public float tongueReach = 1.5f;
    public string tongueTriggerName = "Tongue";

    float lastTongueTime = -999f;

    Rigidbody2D rb;
    Animator animator;
    Transform player;
    Collider2D selfCollider;

    int currentHealth;
    bool isDead;
    bool isAttacking;
    float lastShotTime = -999f;
    float nextPlayerLookupTime = 0f;
    float hurtStunUntil = -999f;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        selfCollider = GetComponent<Collider2D>();
        player = GameRefs.GetPlayerTransform();
        currentHealth = maxHealth;
        playerLayer = LayerMask.GetMask("PlayerLayers");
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
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            SetWalkAnim(false);
            return;
        }

        float distance = Mathf.Abs(player.position.x - transform.position.x);
        float dir = Mathf.Sign(player.position.x - transform.position.x);
        Flip(dir);

        if (distance > detectRange)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            SetWalkAnim(false);
            return;
        }

        if (tongueRange > 0f && distance <= tongueRange && Time.time - lastTongueTime >= tongueCooldown)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            SetWalkAnim(false);
            StartCoroutine(TongueRoutine(dir));
            return;
        }

        if (distance < preferredMinRange)
        {
            rb.linearVelocity = new Vector2(-dir * moveSpeed, rb.linearVelocity.y);
            SetWalkAnim(true);
        }
        else if (distance > preferredMaxRange)
        {
            rb.linearVelocity = new Vector2(dir * moveSpeed, rb.linearVelocity.y);
            SetWalkAnim(true);
        }
        else
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            SetWalkAnim(false);
            TryShoot();
        }
    }

    void TryShoot()
    {
        if (Time.time - lastShotTime < shotCooldown) return;
        StartCoroutine(ShootRoutine());
    }

    IEnumerator ShootRoutine()
    {
        isAttacking = true;
        lastShotTime = Time.time;
        // 보완목록 FX-2: 쏘기 전 "!" 예고
        EnemyAttackTelegraph.Show(gameObject, EnemyAttackTelegraph.DefaultDuration);
        yield return new WaitForSeconds(EnemyAttackTelegraph.DefaultDuration);
        PlayAttackAnimation();

        if (lobSprites != null && lobSprites.Length > 0)
        {
            yield return new WaitForSeconds(lobReleaseDelay);
            if (!isDead && player != null)
            {
                Transform hand = shotPoint != null ? shotPoint : transform;
                // 던지는 순간의 플레이어 발밑을 노림(이후 움직이면 피할 수 있음)
                Vector3 target = new Vector3(player.position.x, transform.position.y, 0f);
                PotionLob.Throw(hand.position, target, lobSprites[Random.Range(0, lobSprites.Length)], lobSpriteScale,
                    lobFlightTime, lobArcHeight, poolFrames, poolDuration, projectileDamage * poolDpsPerDamage, poolRadius, poolScale);
            }
            yield return new WaitForSeconds(0.25f);
            isAttacking = false;
            yield break;
        }

        yield return new WaitForSeconds(0.08f);

        Transform origin = shotPoint != null ? shotPoint : transform;
        Collider2D hit = Physics2D.OverlapCircle(origin.position, shotRadius, playerLayer);
        if (hit != null && hit.TryGetComponent<PlayerController>(out var pc))
            pc.TakeDamage(projectileDamage);
        yield return new WaitForSeconds(0.12f);
        isAttacking = false;
    }

    IEnumerator TongueRoutine(float dir)
    {
        isAttacking = true;
        lastTongueTime = Time.time;
        EnemyAttackTelegraph.Show(gameObject, EnemyAttackTelegraph.DefaultDuration * 0.7f);
        yield return new WaitForSeconds(EnemyAttackTelegraph.DefaultDuration * 0.7f);
        if (!SetTriggerIfExistsAndReturn(tongueTriggerName)) PlayAttackAnimation();
        yield return new WaitForSeconds(tongueHitDelay);
        if (!isDead)
        {
            Vector2 center = (Vector2)transform.position + new Vector2(dir * tongueReach * 0.5f, 0.5f);
            Collider2D hit = Physics2D.OverlapBox(center, new Vector2(tongueReach, 1.0f), 0f, playerLayer);
            if (hit != null && hit.TryGetComponent<PlayerController>(out var pc))
                pc.TakeDamage(Mathf.Max(1, Mathf.RoundToInt(projectileDamage * tongueDamageMul)));
        }
        yield return new WaitForSeconds(0.3f);
        isAttacking = false;
    }

    void Flip(float dir)
    {
        if (Mathf.Abs(dir) < 0.01f) return;
        Vector3 s = transform.localScale;
        s.x = dir > 0f ? Mathf.Abs(s.x) : -Mathf.Abs(s.x);
        transform.localScale = s;
    }

    void SetWalkAnim(bool on)
    {
        if (animator != null && HasBool("isWalking"))
            animator.SetBool("isWalking", on);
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

        if (SetTriggerIfExistsAndReturn(attackTriggerName)) return;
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
        isAttacking = false;
        StopAllCoroutines();
        if (AudioManager.Instance != null) AudioManager.Instance.PlayEnemyDeath();
        DropManager.TrySpawnAt(transform.position);
        rb.linearVelocity = Vector2.zero;
        rb.bodyType = RigidbodyType2D.Static;
        var col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;

        EnemyDeathAnimUtil.SetDeathTriggerOrPlay(animator);
        StartCoroutine(CoRangedDeathFreeze());

        var stage = GameRefs.GetStageManager();
        if (stage != null) stage.AddKill(xpReward);
    }

    IEnumerator CoRangedDeathFreeze()
    {
        yield return EnemyDeathAnimUtil.RunDeathThenVanish(this, animator, 0.3f);
    }

    void OnDrawGizmosSelected()
    {
        Vector3 origin = shotPoint != null ? shotPoint.position : transform.position;
        Gizmos.color = new Color(0.2f, 0.6f, 1f, 1f);
        Gizmos.DrawWireSphere(origin, shotRadius);
        Gizmos.color = new Color(0.35f, 0.8f, 1f, 1f);
        Gizmos.DrawWireSphere(transform.position, preferredMinRange);
        Gizmos.DrawWireSphere(transform.position, preferredMaxRange);
    }
}
