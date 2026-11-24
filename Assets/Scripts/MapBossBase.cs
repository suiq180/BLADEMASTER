using System.Collections;
using UnityEngine;

/// 맵 보스 공통(맵별 몬스터·보스 기획서 §7): 체력·방어·피격·분노·사망·보상, 이동·판정 도우미.
/// 패턴은 하위 클래스의 Think()가 한 번에 하나씩 고른다. 애니는 Animator.Play(상태 이름)로 직접 재생
/// (MapBossImport가 만든 컨트롤러: Idle / Walk / Attack / Attack2 / Hurt / Death / Fall).
/// 피벗은 발밑이라 transform.position = 발 위치.
[RequireComponent(typeof(Rigidbody2D))]
public abstract class MapBossBase : MonoBehaviour, IEnemyHealth
{
    [Header("수치 (CombatBalance.ApplyToBoss가 스테이지 값으로 덮어씀)")]
    public int maxHealth = 2800;
    public int defense = 50;
    public int xpReward = 200;
    public string displayName = "보스";
    [Tooltip("패턴 피해 배율. 기획서 §7: 패턴 피해는 스테이지 1 기준 → 스테이지 공격 배율(1 / 1.25 / 1.5)을 곱함. ApplyToBoss가 설정")]
    public float damageMul = 1f;

    [Header("이동·분노")]
    public float moveSpeed = 2f;
    [Range(0f, 1f)] public float enrageHealthRatio = 0.5f;
    [Tooltip("분노 후 쿨타임 배율")] public float enragedCooldownMul = 0.7f;
    [Tooltip("원본 그림이 오른쪽을 보면 true")] public bool spriteFacesRight = true;
    [Tooltip("보스 대표색(이펙트 틴트)")] public Color themeColor = Color.white;
    [Tooltip("피격 경직을 다시 받기까지(빠른 평타로 영구 경직 방지)")] public float hurtLockout = 1.5f;

    protected Rigidbody2D rb;
    protected Animator anim;
    protected SpriteRenderer sr;
    protected Collider2D body;
    protected Transform player;
    protected int facing = 1;

    int currentHealth;
    bool isDead, enraged, started;
    float lastHurtAt = -999f;
    Color baseColor = Color.white;
    Coroutine hitFlash;
    static int playerMask = -1;

    // ── IEnemyHealth ──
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
    public bool IsEnraged => enraged;
    public bool IsAliveForSpawner => !isDead;
    protected float CooldownMul => enraged ? enragedCooldownMul : 1f;

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();
        body = GetComponent<Collider2D>();
        if (sr != null) baseColor = sr.color;
        currentHealth = maxHealth;
        if (playerMask < 0) playerMask = LayerMask.GetMask("PlayerLayers");
    }

    protected virtual void OnEnable()
    {
        EnemyDamageBridge.EnemyDamaged += OnDamaged;
        if (!isDead && !CampaignSpawnTemplates.IsOffscreenTemplate(transform)) StartCoroutine(Brain());
    }

    protected virtual void OnDisable() => EnemyDamageBridge.EnemyDamaged -= OnDamaged;

    IEnumerator Brain()
    {
        if (!started) { started = true; SnapToGround(); yield return Intro(); }
        while (!isDead)
        {
            player = GameRefs.GetPlayerTransform();
            if (player == null) { yield return null; continue; }
            if (!enraged && currentHealth <= maxHealth * enrageHealthRatio)
            {
                enraged = true;
                Stop();
                yield return OnEnrage();
            }
            yield return Think();
            yield return null;   // Think가 바로 끝나도 한 프레임은 쉼
        }
    }

    /// 패턴 하나를 고르고 끝날 때까지 진행. 쓸 패턴이 없으면 이동만 하고 짧게 돌아오면 됨.
    protected abstract IEnumerator Think();
    protected virtual IEnumerator Intro() { yield break; }
    protected virtual IEnumerator OnEnrage() { yield break; }
    protected virtual void OnDeathFx() { }

    // ───────── 피격·사망 ─────────

    public void TakeDamage(int damage)
    {
        if (isDead) return;
        currentHealth -= damage;
        if (AudioManager.Instance != null) AudioManager.Instance.PlayEnemyHit();
        if (currentHealth <= 0) { Die(); return; }
        if (sr != null)
        {
            if (hitFlash != null) StopCoroutine(hitFlash);
            hitFlash = StartCoroutine(HitFlash());
        }
    }

    IEnumerator HitFlash()
    {
        sr.color = new Color(1f, 0.45f, 0.45f, 1f);
        yield return new WaitForSeconds(0.08f);
        sr.color = baseColor;
        hitFlash = null;
    }

    void OnDamaged(IEnemyHealth h, GameObject go, DamageInfo info, DamageResult result)
    {
        if (!ReferenceEquals(h, this)) return;
        // §7.0: 모든 보스 피격 = hit-spark, 치명 = crit-hit
        Vector3 p = BodyCenter + new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(-0.3f, 0.3f), 0f);
        PixelVfx.Play(result.isCrit ? "impacts/crit-hit" : "impacts/hit-spark", p, result.isCrit ? 2.2f : 1.8f);
        // 바쁘지 않을 때만 짧은 피격 모션(빠른 평타로 영구 경직 안 되게 lockout)
        if (!busy && Time.time >= lastHurtAt + hurtLockout) { lastHurtAt = Time.time; PlayAnim("Hurt"); }
    }

    void Die()
    {
        if (isDead) return;
        isDead = true;
        StopAllCoroutines();
        if (sr != null) { sr.color = baseColor; sr.enabled = true; }
        if (AudioManager.Instance != null) AudioManager.Instance.PlayBossDeath();
        DropManager.TrySpawnAt(transform.position, true);
        rb.linearVelocity = Vector2.zero;
        rb.bodyType = RigidbodyType2D.Static;
        PlayAnim("Death");
        OnDeathFx();   // 콜라이더를 끄기 전에(몸 범위로 이펙트 위치를 잡음)
        if (body != null) body.enabled = false;
        var stage = GameRefs.GetStageManager();
        if (stage != null) { stage.NotifyMonsterUntracked(gameObject); stage.AddKill(xpReward); }
        StartCoroutine(EnemyDeathAnimUtil.RunDeathThenVanish(this, anim, ClipLength("Death", 1.5f)));
    }

    // ───────── 도우미 ─────────

    /// 패턴 진행 중(피격 모션으로 끊지 않음).
    protected bool busy;

    protected Vector3 Feet => transform.position;
    protected Vector3 BodyCenter => body != null && body.enabled ? (Vector3)body.bounds.center : transform.position + Vector3.up;
    protected float BodyTop => body != null ? body.bounds.max.y : transform.position.y + 2f;
    protected float DistX => player == null ? 999f : Mathf.Abs(player.position.x - transform.position.x);
    protected float DirToPlayer => player == null ? facing : (player.position.x >= transform.position.x ? 1f : -1f);
    /// 플레이어 몸 중앙(조준용).
    protected Vector3 PlayerCenter
    {
        get
        {
            if (player == null) return transform.position;
            var c = player.GetComponent<Collider2D>();
            return c != null ? (Vector3)c.bounds.center : player.position;
        }
    }

    protected void Face(float dir)
    {
        if (Mathf.Abs(dir) < 0.01f || sr == null) return;
        facing = dir > 0f ? 1 : -1;
        sr.flipX = spriteFacesRight ? facing < 0 : facing > 0;
    }

    protected void FacePlayer() => Face(DirToPlayer);

    protected void PlayAnim(string state, float speed = 1f)
    {
        if (anim == null) return;
        anim.speed = speed;
        int h = Animator.StringToHash(state);
        if (anim.HasState(0, h)) anim.Play(h, 0, 0f);
    }

    protected float ClipLength(string state, float fallback = 0.8f)
    {
        if (anim == null || anim.runtimeAnimatorController == null) return fallback;
        foreach (var c in anim.runtimeAnimatorController.animationClips)
            if (c != null && c.name.EndsWith("_" + state)) return c.length;
        return fallback;
    }

    protected void Stop()
    {
        if (rb != null && rb.bodyType == RigidbodyType2D.Dynamic) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
    }

    /// 화면(카메라에 보이는 범위) 안쪽 x 범위.
    protected Vector2 ArenaX(float margin = 1.2f)
    {
        var cam = Camera.main;
        if (cam == null || !cam.orthographic) return new Vector2(-12f, 12f);
        float half = cam.orthographicSize * cam.aspect;
        return new Vector2(cam.transform.position.x - half + margin, cam.transform.position.x + half - margin);
    }

    /// minDist~maxDist 거리가 될 때까지 걷기(가까우면 물러남). 시간 제한이 지나거나 화면 끝이면 멈춤.
    protected IEnumerator MoveToRange(float minDist, float maxDist, float maxTime, float speedMul = 1f)
    {
        float t = 0f;
        bool walking = false;
        while (t < maxTime && !isDead && player != null)
        {
            float d = DistX;
            float dir = 0f;
            if (d > maxDist) dir = DirToPlayer;
            else if (d < minDist) dir = -DirToPlayer;
            var arena = ArenaX();
            if (dir == 0f || (dir < 0 && transform.position.x <= arena.x) || (dir > 0 && transform.position.x >= arena.y)) break;
            Face(dir);
            if (!walking) { PlayAnim("Walk"); walking = true; }
            rb.linearVelocity = new Vector2(dir * moveSpeed * speedMul, rb.linearVelocity.y);
            t += Time.fixedDeltaTime;
            yield return new WaitForFixedUpdate();
        }
        Stop();
        if (walking) PlayAnim("Idle");
        FacePlayer();
    }

    protected IEnumerator Idle(float seconds)
    {
        Stop();
        PlayAnim("Idle");
        FacePlayer();
        yield return new WaitForSeconds(seconds);
    }

    /// 몸을 색으로 깜빡여 예고(흰색·붉은색).
    protected IEnumerator BlinkBody(Color c, float seconds)
    {
        if (sr == null) { yield return new WaitForSeconds(seconds); yield break; }
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            sr.color = Color.Lerp(baseColor, c, Mathf.PingPong(t * 8f, 1f));
            yield return null;
        }
        sr.color = baseColor;
    }

    /// 공격 범위 전조(2026-11-24 플레이 피드백 "큰 패턴은 범위를 미리 보여 줘"): 실제 판정 상자 자리에 반투명 빨간 영역.
    protected static void DangerBox(Vector2 center, Vector2 size, float seconds) => DangerTelegraph.Box(center, size, seconds);
    protected static void DangerCircle(Vector2 center, float radius, float seconds) => DangerTelegraph.Circle(center, radius, seconds);

    /// 패턴 기본 피해(기획서 표 값) × 스테이지 공격 배율.
    protected int D(int baseDamage) => Mathf.Max(1, Mathf.RoundToInt(baseDamage * damageMul));

    /// 판정 상자에 플레이어가 있으면 피해. 실제로 맞았을 때만 true(저스트 회피·무적이면 false → 맞은 연출·밀치기 안 함).
    /// 장판·큰 범위(위치로 피해야 하는 패턴)는 kind = HitKind.Hazard로 넘겨 저스트 회피에서 뺀다(저스트회피 기획서 §2.2).
    protected static bool HitPlayerBox(Vector2 center, Vector2 size, int damage, HitKind kind = HitKind.Strike)
    {
        var hit = Physics2D.OverlapBox(center, size, 0f, playerMask);
        return hit != null && hit.TryGetComponent<PlayerController>(out var pc) && pc.TakeDamage(damage, kind) == DamageOutcome.Hit;
    }

    protected static bool HitPlayerCircle(Vector2 center, float radius, int damage, HitKind kind = HitKind.Strike)
    {
        var hit = Physics2D.OverlapCircle(center, radius, playerMask);
        return hit != null && hit.TryGetComponent<PlayerController>(out var pc) && pc.TakeDamage(damage, kind) == DamageOutcome.Hit;
    }

    /// 플레이어를 x 방향으로 밀어냄(Rigidbody 속도). 플레이어 쪽 넉백 API가 없어 짧게 속도만 줌.
    protected void PushPlayer(float dir, float strength)
    {
        if (player != null && player.TryGetComponent<Rigidbody2D>(out var prb))
            prb.linearVelocity = new Vector2(dir * strength * 4f, Mathf.Max(prb.linearVelocity.y, 2.5f));
    }

    protected static void Shake(float intensity, float duration)
    {
        if (CameraFollow.Instance != null) CameraFollow.Instance.Shake(intensity, duration);
    }

    /// 앞쪽 방향으로 보스 몸에서 local 만큼 떨어진 월드 위치(local.x는 바라보는 쪽 +).
    protected Vector3 Front(float x, float y) => transform.position + new Vector3(x * facing, y, 0f);

    /// 발밑 바닥(적·플레이어·트리거가 아닌 첫 콜라이더)에 발을 붙임. 스포너 바닥 높이가 스프라이트 기준이라 피벗이 발인 보스는 떠 있음.
    protected void SnapToGround()
    {
        var hits = Physics2D.RaycastAll((Vector2)transform.position + Vector2.up * 1f, Vector2.down, 30f);
        foreach (var h in hits)
        {
            if (h.collider == null || h.collider.isTrigger || h.collider == body) continue;
            if (h.collider.CompareTag("Enemy") || h.collider.CompareTag("Player")) continue;
            if (h.collider.GetComponentInParent<PlayerController>() != null) continue;
            transform.position = new Vector3(transform.position.x, h.point.y, transform.position.z);
            if (rb != null) rb.position = transform.position;
            return;
        }
    }

    /// 숨김(등장 전·순간이동 중): 그림·피격 판정을 끄고, 콜라이더가 꺼져 바닥을 뚫고 떨어지지 않게 물리도 멈춤.
    protected void SetVisible(bool on)
    {
        if (sr != null) sr.enabled = on;
        if (body != null) body.enabled = on;
        if (rb != null && !isDead)
        {
            rb.linearVelocity = Vector2.zero;
            rb.bodyType = on ? RigidbodyType2D.Dynamic : RigidbodyType2D.Kinematic;
        }
    }
}

/// 보스 투사체: 프레임 애니를 돌리며 직선 이동, 플레이어에 닿으면 피해 + 터짐 이펙트.
public class BossProjectile : MonoBehaviour
{
    Vector2 velocity;
    int damage;
    float radius, life;
    string explodeFx;
    float fxScale;
    Color tint;
    Sprite[] frames;
    float frameTime, age;
    SpriteRenderer sr;
    static int playerMask = -1;

    public static BossProjectile Fire(string clipName, Vector3 pos, Vector2 velocity, int damage, float radius,
        string explodeFx, float scale, Color tint, bool flipForLeft = true, float life = 4f)
    {
        var clip = PixelVfx.Get(clipName);
        if (clip == null || clip.frames == null || clip.frames.Length == 0) return null;
        if (playerMask < 0) playerMask = LayerMask.GetMask("PlayerLayers");
        var go = new GameObject("BossProjectile");
        go.transform.position = pos;
        go.transform.localScale = new Vector3(scale, scale, 1f);
        var p = go.AddComponent<BossProjectile>();
        p.sr = go.AddComponent<SpriteRenderer>();
        p.sr.sortingOrder = 25;
        p.sr.color = tint;
        p.frames = clip.frames; p.frameTime = clip.frameTime;
        p.velocity = velocity; p.damage = damage; p.radius = radius; p.life = life;
        p.explodeFx = explodeFx; p.fxScale = scale; p.tint = tint;
        // 그림은 오른쪽을 향함 → 진행 방향으로 회전
        float ang = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;
        if (flipForLeft && velocity.x < 0f) { p.sr.flipX = true; ang -= 180f; }
        go.transform.rotation = Quaternion.Euler(0f, 0f, ang);
        p.sr.sprite = clip.frames[0];
        return p;
    }

    void Update()
    {
        age += Time.deltaTime;
        transform.position += (Vector3)(velocity * Time.deltaTime);
        if (frames != null && frames.Length > 0)
            sr.sprite = frames[Mathf.FloorToInt(age / Mathf.Max(0.01f, frameTime)) % frames.Length];
        var hit = Physics2D.OverlapCircle(transform.position, radius, playerMask);
        if (hit != null && hit.TryGetComponent<PlayerController>(out var pc))
        {
            // 저스트 회피로 피했으면(또는 그 직후 무적 동안) 터지지 않고 몸을 지나감 — "뚫고 지나갔다"가 보이게.
            var outcome = pc.TakeDamage(damage, HitKind.Projectile);
            if (outcome != DamageOutcome.JustDodged && !pc.PassThroughProjectiles) { Explode(); return; }
        }
        if (age >= life) Explode();
    }

    void Explode()
    {
        if (!string.IsNullOrEmpty(explodeFx)) PixelVfx.Play(explodeFx, transform.position, fxScale, tint);
        Destroy(gameObject);
    }
}

/// 보스 큰 패턴의 공격 범위 전조. 판정과 같은 자리·크기에 반투명 빨간 상자/원을 깔고, 끝에 가까울수록 빠르게 깜빡임.
/// 적(정렬 10대)보다 뒤, 배경보다 앞(정렬 5)이라 몸은 가리지 않음.
public class DangerTelegraph : MonoBehaviour
{
    static Sprite s_square, s_circle;
    static readonly Color Fill = new Color(1f, 0.15f, 0.12f, 1f);
    SpriteRenderer sr;
    float life, age;
    bool large;   // 넓은 영역(돌진 경로 등)은 화면을 덮지 않게 옅게

    public static void Box(Vector2 center, Vector2 size, float seconds)
    {
        if (seconds <= 0f || size.x <= 0f || size.y <= 0f) return;
        Spawn(Square(), center, new Vector3(size.x, size.y, 1f), seconds);
    }

    public static void Circle(Vector2 center, float radius, float seconds)
    {
        if (seconds <= 0f || radius <= 0f) return;
        Spawn(CircleSprite(), center, new Vector3(radius * 2f, radius * 2f, 1f), seconds);
    }

    static void Spawn(Sprite sprite, Vector2 center, Vector3 scale, float seconds)
    {
        var go = new GameObject("DangerTelegraph");
        go.transform.position = new Vector3(center.x, center.y, 0f);
        go.transform.localScale = scale;
        var t = go.AddComponent<DangerTelegraph>();
        t.sr = go.AddComponent<SpriteRenderer>();
        t.sr.sprite = sprite;
        t.sr.sortingOrder = 5;
        t.sr.color = new Color(Fill.r, Fill.g, Fill.b, 0f);
        t.life = seconds;
        t.large = scale.x * scale.y > 8f;
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= life) { Destroy(gameObject); return; }
        float k = age / life;
        // 처음 0.1초에 나타나고, 뒤로 갈수록 깜빡임이 빨라짐(판정 직전을 알림)
        float fadeIn = Mathf.Clamp01(age / 0.1f);
        float pulse = 0.5f + 0.5f * Mathf.Sin(age * Mathf.Lerp(8f, 30f, k));
        float a = fadeIn * (large ? Mathf.Lerp(0.08f, 0.22f, k) : Mathf.Lerp(0.18f, 0.42f, k)) * (0.75f + 0.25f * pulse);
        sr.color = new Color(Fill.r, Fill.g, Fill.b, a);
    }

    // 1유닛 크기 스프라이트(스케일 = 월드 크기)
    static Sprite Square()
    {
        if (s_square != null) return s_square;
        var tex = new Texture2D(4, 4) { filterMode = FilterMode.Point };
        var px = new Color[16];
        for (int i = 0; i < 16; i++) px[i] = Color.white;
        tex.SetPixels(px); tex.Apply();
        s_square = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        return s_square;
    }

    static Sprite CircleSprite()
    {
        if (s_circle != null) return s_circle;
        const int n = 64;
        var tex = new Texture2D(n, n) { filterMode = FilterMode.Bilinear };
        var px = new Color[n * n];
        float r = n * 0.5f;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                float a = d <= r - 1f ? 1f : Mathf.Clamp01(r - d);
                px[y * n + x] = new Color(1f, 1f, 1f, a);
            }
        tex.SetPixels(px); tex.Apply();
        s_circle = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
        return s_circle;
    }
}
