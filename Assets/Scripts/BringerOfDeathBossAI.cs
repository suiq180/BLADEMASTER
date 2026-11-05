using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bringer Of Death — Idle/Walk/Attack/Cast/Spell/Hurt/Death (NoEffect 클립 우선).
/// </summary>
[DisallowMultipleComponent]
public class BringerOfDeathBossAI : MonoBehaviour, IEnemyHealth
{
    public enum SkillKind
    {
        MeleeAttack,
        DeathCast,
        DarkSpell
    }

    [Header("Stats")]
    public int maxHealth = 1800;
    [Tooltip("방어력(전투밸런스 기획서 §2). 피해 × (1 − DEF/(DEF+100)). 단계 1에서는 0")]
    public int defense = 0;
    public float moveSpeed = 2.4f;
    public float meleeRange = 2.4f;
    public float castRange = 8f;
    public float spellRange = 11f;
    public float hurtStunDuration = 0.25f;
    [Tooltip("경직 후 이 시간 동안은 재경직·스킬 중단 없음(HP는 깎임). 빠른 평타로 인한 영구 스턴락 방지.")]
    public float hurtStunLockout = 1.1f;

    [Header("Damage")]
    public int meleeDamage = 28;
    public int castAoeDamage = 24;
    public int spellBoltDamage = 16;
    public int spellBoltCount = 3;

    [Header("경험치")]
    [Tooltip("보스 처치 시 플레이어가 얻는 XP. 처치당 잡몹의 20~25배 → 연속 레벨업 유도.")]
    public int xpReward = 200;

    [Header("Cooldowns")]
    public float meleeCooldown = 2.2f;
    public float castCooldown = 6.5f;
    public float spellCooldown = 4.8f;
    public float skillChoiceCooldown = 0.35f;

    [Header("Hitboxes")]
    public Transform attackPoint;
    public float meleeRadius = 2.1f;
    public float castAoeRadius = 2.6f;
    public LayerMask playerLayer;

    [Header("Cast Telegraph")]
    public float castWindupSeconds = 0.85f;
    public float castImpactDelay = 0.15f;

    [Header("Spell")]
    public float spellBoltSpeed = 7.5f;
    public float spellSpreadDegrees = 14f;

    [Header("Spawn")]
    public float spawnFootLift = 0.5f;

    Transform player;
    Rigidbody2D rb;
    Animator animator;
    SpriteRenderer sr;
    float baseScaleX = 2.6f;
    int currentHealth;
    bool isAttacking;
    bool isDead;
    bool facingRight;
    string currentAnimState = "";
    float hurtStunUntil = -999f;
    float lastStunTime = -999f;
    float nextPlayerLookupTime;
    float nextMeleeTime;
    float nextCastTime;
    float nextSpellTime;
    float nextSkillPickTime;
    Coroutine activeRoutine;
    RigidbodyConstraints2D moveConstraints;
    Dictionary<string, float> clipLengths;

    public bool IsAliveForSpawner => !isDead;

    void Awake()
    {
        player = GameRefs.GetPlayerTransform();
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();
        if (animator != null)
        {
            animator.applyRootMotion = false;
            animator.updateMode = AnimatorUpdateMode.Fixed;
            CacheClipLengths();
        }
        if (playerLayer.value == 0)
            playerLayer = LayerMask.GetMask("PlayerLayers");
        baseScaleX = Mathf.Max(0.01f, Mathf.Abs(transform.localScale.x));
        currentHealth = maxHealth;
        if (rb != null)
            moveConstraints = rb.constraints;
    }

    void CacheClipLengths()
    {
        clipLengths = new Dictionary<string, float>();
        if (animator == null || animator.runtimeAnimatorController == null) return;
        AnimationClip[] clips = animator.runtimeAnimatorController.animationClips;
        for (int i = 0; i < clips.Length; i++)
        {
            AnimationClip clip = clips[i];
            if (clip != null && !clipLengths.ContainsKey(clip.name))
                clipLengths[clip.name] = clip.length;
        }
    }

    void Start()
    {
        ApplyFacingVisual();
        PlayAnim("Idle", true);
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

        SyncFacingToPlayer();

        if (isAttacking)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (Time.time < hurtStunUntil)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        float distX = Mathf.Abs(player.position.x - transform.position.x);

        if (Time.time >= nextSkillPickTime)
        {
            SkillKind? skill = ChooseSkill(distX);
            if (skill.HasValue && (skill.Value != SkillKind.MeleeAttack || distX <= meleeRange + 0.5f))
            {
                BeginSkill(skill.Value, distX);
                return;
            }
        }

        if (distX > meleeRange + 0.2f)
            Chase();
        else
        {
            rb.linearVelocity = Vector2.zero;
            PlayLocomotion(false);
        }
    }

    SkillKind? ChooseSkill(float distX)
    {
        nextSkillPickTime = Time.time + skillChoiceCooldown;
        bool canMelee = distX <= meleeRange + 0.35f && Time.time >= nextMeleeTime;
        bool canCast = distX <= castRange && Time.time >= nextCastTime;
        bool canSpell = distX <= spellRange && Time.time >= nextSpellTime;

        if (canCast && (!canMelee || Random.value < 0.42f))
            return SkillKind.DeathCast;
        if (canSpell && distX > meleeRange + 0.5f && Random.value < 0.55f)
            return SkillKind.DarkSpell;
        if (canMelee)
            return SkillKind.MeleeAttack;
        if (canSpell)
            return SkillKind.DarkSpell;
        if (canCast)
            return SkillKind.DeathCast;
        // 가용 스킬 없음(전부 쿨다운/사거리 밖) → 이 틱은 스킬을 고르지 않고
        // 추격·대기만. (예전엔 MeleeAttack을 폴백으로 반환해 밀착 시 meleeCooldown을
        // 무시하고 0.35s마다 근접 난타하던 페이싱 버그)
        return null;
    }

    void BeginSkill(SkillKind skill, float distX)
    {
        if (activeRoutine != null)
            StopCoroutine(activeRoutine);

        if (skill == SkillKind.MeleeAttack && distX > meleeRange + 0.6f)
            skill = SkillKind.DarkSpell;

        isAttacking = true;
        rb.linearVelocity = Vector2.zero;
        SetCombatMovementLock(true);
        SyncFacingToPlayer();

        activeRoutine = StartCoroutine(RunSkill(skill));
    }

    IEnumerator RunSkill(SkillKind skill)
    {
        try
        {
            switch (skill)
            {
                case SkillKind.MeleeAttack:
                    nextMeleeTime = Time.time + meleeCooldown;
                    yield return PlayAction("Attack", 0.52f);
                    ApplyMeleeHit();
                    break;

                case SkillKind.DeathCast:
                    nextCastTime = Time.time + castCooldown;
                    yield return PlayAction("Cast", castWindupSeconds);
                    yield return CastAoeAtPlayer();
                    break;

                case SkillKind.DarkSpell:
                    nextSpellTime = Time.time + spellCooldown;
                    yield return PlayAction("Spell", 0.55f);
                    FireSpellVolley();
                    yield return new WaitForSeconds(GetClipLength("Spell", 0.9f) * 0.45f);
                    break;
            }
        }
        finally
        {
            isAttacking = false;
            activeRoutine = null;
            SetCombatMovementLock(false);
            if (!isDead)
            {
                rb.linearVelocity = Vector2.zero;
                PlayLocomotion(false);
            }
        }
    }

    IEnumerator PlayAction(string stateName, float hitDelay)
    {
        SyncFacingToPlayer();
        rb.linearVelocity = Vector2.zero;
        PlayAnim(stateName, true);
        if (hitDelay > 0f)
            yield return new WaitForSeconds(hitDelay);
    }

    void ApplyMeleeHit()
    {
        Vector2 center = attackPoint != null ? (Vector2)attackPoint.position : (Vector2)transform.position;
        Collider2D[] hits = Physics2D.OverlapCircleAll(center, meleeRadius, playerLayer);
        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i].TryGetComponent<PlayerController>(out var pc))
                pc.TakeDamage(meleeDamage);
        }
    }

    IEnumerator CastAoeAtPlayer()
    {
        if (player == null) yield break;

        Vector3 target = new Vector3(player.position.x, transform.position.y, 0f);
        GameObject telegraph = CreateTelegraph(target, castAoeRadius);
        yield return new WaitForSeconds(castImpactDelay);

        if (telegraph != null)
            Destroy(telegraph);

        Collider2D[] hits = Physics2D.OverlapCircleAll(target, castAoeRadius, playerLayer);
        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i].TryGetComponent<PlayerController>(out var pc))
                pc.TakeDamage(castAoeDamage);
        }
    }

    void FireSpellVolley()
    {
        if (player == null) return;

        Vector2 origin = attackPoint != null ? (Vector2)attackPoint.position : (Vector2)transform.position;
        Vector2 toPlayer = ((Vector2)player.position - origin).normalized;
        if (toPlayer.sqrMagnitude < 0.01f)
            toPlayer = facingRight ? Vector2.right : Vector2.left;

        int count = Mathf.Max(1, spellBoltCount);
        float half = (count - 1) * 0.5f;
        for (int i = 0; i < count; i++)
        {
            float angle = (i - half) * spellSpreadDegrees;
            Vector2 dir = Quaternion.Euler(0f, 0f, angle) * toPlayer;
            SpawnSpellBolt(origin, dir);
        }
    }

    void SpawnSpellBolt(Vector2 origin, Vector2 dir)
    {
        var go = new GameObject("BringerSpellBolt", typeof(Rigidbody2D), typeof(CircleCollider2D), typeof(SpriteRenderer), typeof(EnemyProjectile));
        go.transform.position = origin;
        var col = go.GetComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.22f;
        var rbBolt = go.GetComponent<Rigidbody2D>();
        rbBolt.gravityScale = 0f;
        rbBolt.bodyType = RigidbodyType2D.Kinematic;
        var srBolt = go.GetComponent<SpriteRenderer>();
        srBolt.sprite = CreateDotSprite();
        srBolt.color = new Color(0.55f, 0.2f, 0.95f, 0.95f);
        srBolt.sortingOrder = 6;
        go.transform.localScale = Vector3.one * 0.55f;

        var proj = go.GetComponent<EnemyProjectile>();
        proj.Init(dir, spellBoltDamage, spellBoltSpeed, playerLayer);
    }

    static Sprite s_dotSprite;

    static Sprite CreateDotSprite()
    {
        if (s_dotSprite != null) return s_dotSprite;
        var tex = new Texture2D(8, 8);
        for (int y = 0; y < 8; y++)
        for (int x = 0; x < 8; x++)
            tex.SetPixel(x, y, Color.white);
        tex.Apply();
        s_dotSprite = Sprite.Create(tex, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 8f);
        return s_dotSprite;
    }

    GameObject CreateTelegraph(Vector3 worldPos, float radius)
    {
        var go = new GameObject("BringerCastTelegraph");
        go.transform.position = worldPos;
        var srTel = go.AddComponent<SpriteRenderer>();
        srTel.sprite = CreateDotSprite();
        srTel.color = new Color(0.85f, 0.25f, 1f, 0.35f);
        srTel.sortingOrder = 4;
        go.transform.localScale = Vector3.one * (radius * 1.15f);
        return go;
    }

    void Chase()
    {
        float dir = facingRight ? 1f : -1f;
        rb.linearVelocity = new Vector2(dir * moveSpeed, 0f);
        PlayLocomotion(true);
    }

    void PlayLocomotion(bool walking)
    {
        if (isAttacking || isDead) return;
        PlayAnim(walking ? "Walk" : "Idle", false);
    }

    void PlayAnim(string stateName, bool forceRestart)
    {
        if (animator == null) return;
        if (!forceRestart && currentAnimState == stateName) return;

        if (BringerOfDeathBossUtil.TryPlayAnimation(animator, stateName))
            currentAnimState = stateName;
    }

    float GetClipLength(string stateName, float fallback)
    {
        if (clipLengths != null)
        {
            if (clipLengths.TryGetValue(stateName + "-NoEffect", out float noFx) && noFx > 0.05f)
                return noFx;
            if (clipLengths.TryGetValue(stateName, out float baseLen) && baseLen > 0.05f)
                return baseLen;
        }

        if (animator != null && animator.runtimeAnimatorController != null)
            return BringerOfDeathBossUtil.GetClipLengthSeconds(animator.runtimeAnimatorController, stateName, fallback);

        return fallback;
    }

    void SyncFacingToPlayer()
    {
        if (player == null) return;

        float dx = player.position.x - transform.position.x;
        facingRight = dx >= 0f;
        ApplyFacingVisual();
    }

    void ApplyFacingVisual()
    {
        Vector3 scale = transform.localScale;
        scale.x = baseScaleX;
        scale.y = Mathf.Abs(scale.y) > 0.01f ? Mathf.Abs(scale.y) : baseScaleX;
        transform.localScale = scale;

        if (sr != null)
            sr.flipX = facingRight;

        if (attackPoint != null)
        {
            Vector3 ap = attackPoint.localPosition;
            ap.x = Mathf.Abs(ap.x) * (facingRight ? 1f : -1f);
            attackPoint.localPosition = ap;
        }
    }

    void SetCombatMovementLock(bool locked)
    {
        if (rb == null) return;
        if (locked)
            rb.constraints = RigidbodyConstraints2D.FreezeRotation | RigidbodyConstraints2D.FreezePosition;
        else
            rb.constraints = moveConstraints;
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

    public void TakeDamage(int damage)
    {
        if (isDead) return;

        currentHealth -= damage;
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayEnemyHit();

        if (currentHealth <= 0)
        {
            Die();
            return;
        }

        // 경직 저항: 최근 경직 후 hurtStunLockout 동안은 HP만 깎이고
        // 진행 중인 스킬·이동을 중단하지 않음. (빠른 평타 영구 스턴락 방지)
        if (Time.time < lastStunTime + Mathf.Max(0f, hurtStunLockout))
            return;

        lastStunTime = Time.time;
        hurtStunUntil = Time.time + hurtStunDuration;
        if (activeRoutine != null)
        {
            StopCoroutine(activeRoutine);
            activeRoutine = null;
        }

        isAttacking = false;
        SetCombatMovementLock(false);
        if (rb != null) rb.linearVelocity = Vector2.zero;
        SyncFacingToPlayer();
        PlayAnim("Hurt", true);
    }

    void Die()
    {
        if (isDead) return;
        isDead = true;
        isAttacking = false;

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayBossDeath();
        DropManager.TrySpawnAt(transform.position, true);

        StopAllCoroutines();
        SetCombatMovementLock(false);
        rb.linearVelocity = Vector2.zero;
        rb.bodyType = RigidbodyType2D.Static;

        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;

        StageManager stageManager = GameRefs.GetStageManager();
        if (stageManager != null)
        {
            stageManager.NotifyMonsterUntracked(gameObject);
            stageManager.AddKill(xpReward);
        }

        PlayAnim("Death", true);
        EnemyDeathAnimUtil.SetDeathTriggerOrPlay(animator);
        StartCoroutine(EnemyDeathAnimUtil.RunDeathThenVanish(this, animator, GetClipLength("Death", 0.95f)));
    }

    void OnDrawGizmosSelected()
    {
        Vector2 center = attackPoint != null ? (Vector2)attackPoint.position : (Vector2)transform.position;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(center, meleeRadius);
        Gizmos.color = new Color(0.7f, 0.2f, 1f, 0.8f);
        Gizmos.DrawWireSphere(center, castAoeRadius);
    }
}
