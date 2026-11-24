using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

/// <summary>피격 플래시를 애니 이후에 적용하려고 실행 순서만 늦춤.</summary>
[DefaultExecutionOrder(500)]
public class PlayerController : MonoBehaviour
{
    /// <summary>스킬/투사체 등 외부 스크립트가 히트스탑·카메라 셰이크를 요청할 때 쓰는 참조. CameraFollow.Instance와 동일한 패턴.</summary>
    public static PlayerController Instance { get; private set; }

    [Header("이동")]
    [InspectorName("이동 속도")]
    public float moveSpeed = 6.2f;
    [InspectorName("점프 힘")]
    public float jumpForce = 8.5f;

    [Header("발자국 효과음")]
    [SerializeField, InspectorName("발자국 사용")]
    bool footstepSfxEnabled = true;
    [SerializeField, Min(0.12f), InspectorName("발자국 최소 간격(초)")]
    float footstepMinInterval = 0.28f;
    [SerializeField, Min(0.12f), InspectorName("발자국 최대 간격(초)")]
    float footstepMaxInterval = 0.42f;
    [SerializeField, Min(0.05f), InspectorName("발자국 최소 수평 속도")]
    float footstepMinHorizontalSpeed = 0.38f;
    float nextFootstepAllowedTime;

    [Header("입력 키")]
    [InspectorName("점프 키")]
    public KeyCode jumpKey = KeyCode.Space;
    [InspectorName("평타 키")]
    public KeyCode attackKey = KeyCode.A;
    [InspectorName("입력 디버그 로그")]
    public bool debugInput = false;

    [Header("게임 UI")]
    [InspectorName("게임 오버 관리자")]
    public GameOverManager gameOverManager;

    [Header("지면 판정")]
    [InspectorName("지면 체크 위치")]
    public Transform groundCheck;
    [InspectorName("지면 체크 반경")]
    public float groundCheckRadius = 0.2f;
    [InspectorName("지면 레이어")]
    public LayerMask groundLayer;

    [Header("평타(공격)")]
    [InspectorName("평타 모션 길이(초)")]
    public float attackDuration = 0.38f;

    [Tooltip("웨이브 보상 등으로 누적된 공격 속도 보너스(%). 예: 15이면 약 15% 빠른 평타.")]
    float attackSpeedBonusPercent;

    [Tooltip("웨이브 보너스: 초당 체력 자연 회복량. 상한 없음 — 누적될수록 강해지는 걸 의도함.")]
    float bonusHpRegenPerSecond;
    float hpRegenCarry;

    [Tooltip("웨이브 보너스: 피격 시 받는 피해를 이 값만큼 먼저 깎고(0 밑으로는 안 내려감) 남은 피해에 아래 %% 감소를 적용. 상한 없음.")]
    int bonusFlatDamageAbsorb;

    // 받는 피해 감소·스태미나 소모 감소는 2026-11-04부터 곱연산 스택(damageTakenStacks/staminaCostStacks, §5.2)
    [Tooltip("옛 고정 평타 데미지. 2026-11-04부터 평타는 공격력(AttackPower) × 평타 계수를 씀 — 이 값은 쓰지 않음")]
    [InspectorName("(미사용) 옛 평타 데미지")]
    public int attackDamage = 22;
    [InspectorName("평타 판정 반경")]
    public float attackRange = 1.45f;
    [InspectorName("평타 판정 위치")]
    public Transform attackPoint;
    [InspectorName("적 레이어")]
    public LayerMask enemyLayer;
    [Tooltip("2026-10-15: 평타 중에도 좌우 이동이 가능하도록(완전 고정 대신 감속 이동). 1=평소 속도, 0=기존처럼 완전 고정.")]
    [InspectorName("평타 중 이동 속도 배율"), Range(0f, 1f)]
    public float attackMoveSpeedMultiplier = 0.55f;

    [Header("평타 이펙트")]
    [Tooltip("공격 시 Attack Point 위치에 생성할 프리팹 (Particle System 등). 비우면 재생하지 않음.")]
    [InspectorName("평타 이펙트 프리팹")]
    public GameObject attackEffectPrefab;
    [Tooltip("프리팹에 ParticleSystem이 없을 때 자동 제거까지 걸리는 시간(초).")]
    [InspectorName("이펙트 제거 대기(초)")]
    public float attackEffectDestroyAfter = 3f;

    [Header("스킬 밸런스 (데미지·범위·쿨 등 한곳에서 통합)")]
    [Tooltip("켜면 아래 시트 값이 각 스킬 컴포넌트 필드에 덮어씌워집니다(에디터 OnValidate + 플레이 Awake).")]
    [SerializeField, InspectorName("밸런스 시트 적용")]
    bool applySkillBalanceSheet = true;
    [SerializeField, InspectorName("스킬 밸런스 시트")]
    PlayerSkillBalanceSheet skillBalance = new PlayerSkillBalanceSheet();
    [Tooltip("플레이어 오브젝트 선택 시 씬 뷰에 스킬 판정 범위(박스·원·레인 등)를 겹쳐 그립니다.")]
    [SerializeField, InspectorName("씬 뷰 스킬 범위 기즈모")]
    bool drawSkillRangeGizmos = true;

    [Header("체력")]
    [InspectorName("최대 체력")]
    public int maxHealth = 220;
    [Tooltip("피격 후 이 시간(초) 동안 추가 피격을 무시합니다.")]
    [InspectorName("피격 무적 시간(초)")]
    public float hurtInvulnerabilityDuration = 0.35f;
    [Tooltip("피격 시 흰색 점멸 총 시간(초, unscaled). 무적과 별개.")]
    [InspectorName("피격 점멸 시간(초)")]
    public float hitFlashDuration = 0.28f;
    [Tooltip("점멸 주파수(Hz, unscaled). 높을수록 빠르게 깜빡입니다.")]
    [InspectorName("피격 점멸 주파수(Hz)")]
    public float hitFlashBlinkHz = 12f;
    [Tooltip("점멸 '꺼짐' 구간에서 원래 색에 곱할 밝기. 스프라이트 색이 이미 (1,1,1)이면 흰↔흰으로 안 보이므로 1 미만으로 두세요.")]
    [Range(0.08f, 1f)]
    [InspectorName("점멸 어두운 구간 밝기")]
    public float hitFlashDarkPhaseBrightness = 0.38f;
    private int currentHealth;
    [InspectorName("체력 슬라이더")]
    public Slider hpSlider;

    [Header("스태미나")]
    [InspectorName("최대 스태미나")]
    public float maxStamina = 110f;
    [InspectorName("초당 스태미나 회복")]
    public float staminaRegenPerSecond = 22f;
    [InspectorName("스태미나 사용 후 회복 지연(초)")]
    public float staminaRegenDelayAfterUse = 0.5f;
    [InspectorName("스태미나 슬라이더")]
    public Slider staminaSlider;
    private float currentStamina;
    private float lastStaminaUseTime = -999f;

    [Header("대시")]
    [InspectorName("대시 키")]
    public KeyCode dashKey = KeyCode.LeftShift;
    [InspectorName("대시 속도")]
    public float dashSpeed = 13.5f;
    [InspectorName("대시 지속(초)")]
    public float dashDuration = 0.12f;
    [InspectorName("대시 재사용 대기(초)")]
    public float dashCooldown = 0.35f;
    [InspectorName("대시 스태미나 소모")]
    public float dashStaminaCost = 22f;
    private float lastDashTime = -999f;
    private bool isDashing = false;
    [Header("대시 UI")]
    [Tooltip("Filled Image (Horizontal). 비우면 무시.")]
    [InspectorName("대시 게이지 이미지")]
    public Image dashGaugeFill;
    [InspectorName("대시 준비됨 색")]
    public Color dashGaugeReadyColor = new Color(0.15f, 0.55f, 1f, 1f);
    [InspectorName("대시 대기 중 색")]
    public Color dashGaugeNotReadyColor = new Color(0.22f, 0.38f, 0.58f, 0.92f);

    [Header("점프")]
    [InspectorName("최대 점프 횟수")]
    public int maxJumpCount = 2;   // 최대 점프 횟수 (2단 점프)
    private int jumpCount = 0;     // 현재 점프 횟수

    private Rigidbody2D rb;
    private Animator anim;
    private SpriteRenderer sprite;

    [Header("물약")]
    [InspectorName("물약 회복량")]
    public int healAmount = 40;                      // 인스펙터에서 회복량 조절 가능
    [InspectorName("물약 재사용 대기(초)")]
    public float potionCooldown = 10f;               // 인스펙터에서 쿨타임 조절 가능

    private float lastPotionTime = -999f;            // 마지막 포션 사용 시간 저장 (초)

    [Header("물약 UI")]
    [InspectorName("물약 쿨 오버레이 이미지")]
    public Image cooldownOverlay;                     // 쿨타임 회색 오버레이 이미지
    [InspectorName("물약 쿨 텍스트")]
    public TMP_Text cooldownText;                     // 쿨타임 남은 시간 텍스트 (TMP 사용해도 무방)


    private float horizontalInput;
    /// Skill scripts (slash dash 등)가 이 플래그 동안 매 FixedUpdate에서 직접 velocity를 덮어씁니다.
    public bool SkillDrivesRigidbodyMovement { get; private set; }
    private bool isGrounded;
    private bool isAttacking = false;

    /// <summary>G(검기난무) 연출 중: 이동·점프·대시·평타 입력 무시, 속도 0으로 제자리 고정.</summary>
    bool bladeStormPresentationLock;
    private float nextDamageAllowedTime = -999f;

    // ───────── 저스트 회피(저스트회피 기획서 2026-11-24) ─────────
    // 대시를 누른 순간부터 JustDodgeSettings.WindowSeconds 동안 타격·투사체가 닿으면 성공(TakeDamage에서 판정).
    private float justDodgeWindowEnd = -999f;
    private float justDodgeGraceUntil = -999f;
    private Collider2D[] justDodgeIgnored;

    /// 저스트 회피 성공 시(연출·HUD·기록용).
    public static event System.Action JustDodged;
    /// 이번 씬(스테이지)에서 성공한 횟수(판 기록용).
    public int JustDodgeCount { get; private set; }
    /// 저스트 성공 후 무적 동안 true — 투사체는 사라지지 않고 몸을 지나간다.
    public bool PassThroughProjectiles => Time.time < justDodgeGraceUntil;
    private Coroutine attackRoutine;

    /// <summary>2026-10-15: 평타 모션 중에 다시 누른 평타 입력을 버리지 않고 짧게 기억해뒀다가
    /// 모션이 끝나는 즉시 이어서 발동시킨다(그냥 버리면 타이밍을 맞춰 다시 눌러야 해서 둔하게 느껴짐).</summary>
    bool attackBuffered;
    float attackBufferExpireTime;
    const float AttackBufferWindow = 0.15f;
    const float JumpBufferWindow = 0.1f;          // 보완목록 CT-2
    const float DashCancelFromProgress = 0.5f;    // 보완목록 CT-1: 평타 모션 이 비율 이후 대시 캔슬 허용
    float jumpBufferedUntil = -1f;
    float attackStartTime;

    SpriteRenderer[] hitFlashRenderers;
    Color[] hitFlashBaseColors;
    float hitFlashEndUnscaled = -999f;
    bool hitFlashActive;
    MaterialPropertyBlock hitFlashMpb;
    static readonly int ShaderIdColor = Shader.PropertyToID("_Color");
    static readonly int ShaderIdRendererColor = Shader.PropertyToID("_RendererColor");
    static readonly int ShaderIdBaseColor = Shader.PropertyToID("_BaseColor");

    void Awake()
    {
        Instance = this;

        attackKey = KeyCode.A;
        jumpKey = KeyCode.Space;

        AudioManager.EnsureExists();
        hitFlashMpb = new MaterialPropertyBlock();
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        sprite = GetComponent<SpriteRenderer>();
        if (sprite == null)
            sprite = GetComponentInChildren<SpriteRenderer>(true);
        CacheHitFlashRenderers();

        if (cooldownOverlay != null)
            cooldownOverlay.fillAmount = 0f;

        if (cooldownText != null)
            cooldownText.text = "";

        ApplyBalanceBase();
        currentHealth = maxHealth;
        if (hpSlider != null)
        {
            hpSlider.maxValue = maxHealth;
            hpSlider.value = currentHealth;
        }

        currentStamina = maxStamina;
        if (staminaSlider != null)
        {
            staminaSlider.maxValue = maxStamina;
            staminaSlider.value = currentStamina;
        }

        if (dashGaugeFill != null)
        {
            dashGaugeFill.fillAmount = 1f;
            dashGaugeFill.color = dashGaugeReadyColor;
        }

        if (GetComponent<PlayerSkillUnlocks>() == null)
            gameObject.AddComponent<PlayerSkillUnlocks>();

        if (GetComponent<PlayerBladeBoltSkill>() == null)
            gameObject.AddComponent<PlayerBladeBoltSkill>();
        if (GetComponent<PlayerCrossSlashSkill>() == null)
            gameObject.AddComponent<PlayerCrossSlashSkill>();
        if (GetComponent<PlayerSlashDashSkill>() == null)
            gameObject.AddComponent<PlayerSlashDashSkill>();
        if (GetComponent<PlayerDualSkillsGH>() == null)
            gameObject.AddComponent<PlayerDualSkillsGH>();

        WireSkillReferencesIfNeeded();
        ApplySkillBalanceFromInspector();
        ApplyBalanceSkillOverrides();
    }

    void WireSkillReferencesIfNeeded()
    {
        PlayerDualSkillsGH dual = GetComponent<PlayerDualSkillsGH>();
        if (dual != null && dual.skillPoint == null && attackPoint != null)
            dual.skillPoint = attackPoint;
    }

    void Start()
    {
        // 2026-11-23 버그수정: Awake에서 잡은 최대 체력은 "지난 판" 레벨 기준일 수 있다.
        // 죽고 다시하기 하면 레벨 초기화(GameSceneRunBootstrap, sceneLoaded)가 Awake보다 늦게 돌아서
        // 레벨 12에서 죽으면 새 런 레벨 1인데 최대 체력이 195로 시작했다. sceneLoaded 뒤인 여기서 다시 맞춘다.
        // (Awake~Start 사이에 최대 체력을 바꾸는 보상 적용은 없음.)
        ApplyBalanceBase();
        currentHealth = maxHealth;
        if (hpSlider != null)
        {
            hpSlider.maxValue = maxHealth;
            hpSlider.value = currentHealth;
        }

        // 스테이지 이어받기: 스킬·인벤 스탯을 새 플레이어에 다시 입힘(새 런이면 아무것도 안 함).
        RunCarryState.TryRestore(this);

        SkillTestSession.TryApplySandboxToPlayer(this);
    }

    void OnDisable()
    {
        RunLevelState.LeveledUp -= OnLeveledUp;
        bladeStormPresentationLock = false;
        EndHitFlashVisuals();
        if (hitstopRoutine != null)
        {
            StopCoroutine(hitstopRoutine);
            hitstopRoutine = null;
            Time.timeScale = 1f;
        }
        // 2026-08-14 버그수정: 공격 코루틴이 중간에 끊기면(오브젝트 비활성화 등)
        // isAttacking이 true로 고착되어 이후 공격/이동이 영구 차단되는 문제 수정.
        if (attackRoutine != null)
        {
            StopCoroutine(attackRoutine);
            attackRoutine = null;
        }
        isAttacking = false;
    }

    void OnDestroy()
    {
        EndHitFlashVisuals();
    }

    void Update()
    {
        UpdatePotionCooldownUI();
        UpdateDashGaugeUI();
        GroundCheck();

        RegenStamina();
        RegenHealth();
        HandleInput();
        UpdateAnimations();
    }

    void LateUpdate()
    {
        ApplyHitFlashVisual();
    }

    void CacheHitFlashRenderers()
    {
        hitFlashRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        if (hitFlashRenderers == null || hitFlashRenderers.Length == 0)
        {
            hitFlashBaseColors = null;
            return;
        }

        hitFlashBaseColors = new Color[hitFlashRenderers.Length];
        for (int i = 0; i < hitFlashRenderers.Length; i++)
        {
            if (hitFlashRenderers[i] != null)
                hitFlashBaseColors[i] = hitFlashRenderers[i].color;
        }
    }

    void EnsureHitFlashMpb()
    {
        if (hitFlashMpb == null)
            hitFlashMpb = new MaterialPropertyBlock();
    }

    void ApplyHitFlashVisual()
    {
        if (!Application.isPlaying) return;

        EnsureHitFlashMpb();

        if (hitFlashRenderers == null || hitFlashBaseColors == null ||
            hitFlashRenderers.Length == 0 ||
            hitFlashBaseColors.Length != hitFlashRenderers.Length)
        {
            if (hitFlashActive)
                EndHitFlashVisuals();
            return;
        }

        if (Time.unscaledTime >= hitFlashEndUnscaled)
        {
            if (hitFlashActive)
                EndHitFlashVisuals();
            return;
        }

        if (!hitFlashActive) return;

        float hz = Mathf.Max(4f, hitFlashBlinkHz);
        bool whitePhase = (Mathf.FloorToInt(Time.unscaledTime * hz) % 2) == 0;

        for (int i = 0; i < hitFlashRenderers.Length; i++)
        {
            SpriteRenderer sr = hitFlashRenderers[i];
            if (sr == null) continue;

            if (whitePhase)
            {
                sr.color = Color.white;
                hitFlashMpb.Clear();
                hitFlashMpb.SetColor(ShaderIdColor, Color.white);
                hitFlashMpb.SetColor(ShaderIdRendererColor, Color.white);
                hitFlashMpb.SetColor(ShaderIdBaseColor, Color.white);
                sr.SetPropertyBlock(hitFlashMpb);
            }
            else
            {
                Color dim = HitFlashDarkPhaseColor(hitFlashBaseColors[i]);
                sr.color = dim;
                hitFlashMpb.Clear();
                hitFlashMpb.SetColor(ShaderIdColor, dim);
                hitFlashMpb.SetColor(ShaderIdRendererColor, dim);
                hitFlashMpb.SetColor(ShaderIdBaseColor, dim);
                sr.SetPropertyBlock(hitFlashMpb);
            }
        }
    }

    /// <summary>스프라이트가 원래부터 흰색이어도 번쩍임이 보이도록 어두운 페이즈 색.</summary>
    Color HitFlashDarkPhaseColor(Color baseCol)
    {
        float m = Mathf.Clamp(hitFlashDarkPhaseBrightness, 0.08f, 1f);
        return new Color(baseCol.r * m, baseCol.g * m, baseCol.b * m, baseCol.a);
    }

    void EndHitFlashVisuals()
    {
        if (hitFlashRenderers != null && hitFlashBaseColors != null)
        {
            for (int i = 0; i < hitFlashRenderers.Length; i++)
            {
                SpriteRenderer sr = hitFlashRenderers[i];
                if (sr == null) continue;
                sr.SetPropertyBlock(null);
                sr.color = hitFlashBaseColors[i];
            }
        }

        hitFlashActive = false;
    }

    void UpdateDashGaugeUI()
    {
        if (dashGaugeFill == null) return;

        float effectiveDashCost = EffectiveStaminaCost(dashStaminaCost);
        bool cooldownOk = Time.time - lastDashTime >= dashCooldown;
        bool staminaOk = currentStamina >= effectiveDashCost;

        if (!cooldownOk)
            dashGaugeFill.fillAmount = Mathf.Clamp01((Time.time - lastDashTime) / dashCooldown);
        else if (!staminaOk)
            dashGaugeFill.fillAmount = Mathf.Clamp01(currentStamina / effectiveDashCost);
        else
            dashGaugeFill.fillAmount = 1f;

        dashGaugeFill.color = cooldownOk && staminaOk ? dashGaugeReadyColor : dashGaugeNotReadyColor;
    }

    void UpdatePotionCooldownUI()
    {
        float cd = EffectivePotionCooldownSeconds;
        float timeSinceLastPotion = Time.time - lastPotionTime;
        float remaining = cd - timeSinceLastPotion;

        if (remaining > 0)
        {
            if (cooldownOverlay != null)
                cooldownOverlay.fillAmount = remaining / Mathf.Max(0.01f, cd);

            if (cooldownText != null)
                cooldownText.text = $"<color=#FFD4A8>쿨 {remaining:0.0}s</color>";
        }
        else
        {
            if (cooldownOverlay != null)
                cooldownOverlay.fillAmount = 0f;

            if (cooldownText != null)
                cooldownText.text = "<color=#8CEB9A>X 사용 가능</color>";
        }
    }


    void FixedUpdate()
    {
        if (rb == null || currentHealth <= 0 || rb.bodyType != RigidbodyType2D.Dynamic)
            return;

        if (isDashing)
        {
            return;
        }

        if (SkillDrivesRigidbodyMovement)
            return;

        if (bladeStormPresentationLock)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (isAttacking)
        {
            // 2026-10-15: 완전 고정 대신 감속 이동 허용(attackMoveSpeedMultiplier) — 전신 락 제거.
            rb.linearVelocity = new Vector2(horizontalInput * moveSpeed * attackMoveSpeedMultiplier, rb.linearVelocity.y);
            return;
        }

        rb.linearVelocity = new Vector2(horizontalInput * moveSpeed, rb.linearVelocity.y);
    }

    void TryUsePotion()
    {
        if (Time.time - lastPotionTime < EffectivePotionCooldownSeconds) return;
        if (currentHealth <= 0 || currentHealth >= maxHealth) return;
        currentHealth = Mathf.Min(currentHealth + EffectivePotionHealAmount, maxHealth);
        if (hpSlider != null)
            hpSlider.value = currentHealth;
        lastPotionTime = Time.time;
        if (AudioManager.Instance != null) AudioManager.Instance.PlayPlayerPotion();
        if (cooldownOverlay != null)
            cooldownOverlay.fillAmount = 1f;
    }

    void HandleInput()
    {
        if (PlayerInputSource.Down(KeyCode.X))
        {
            TryUsePotion();
        }

        if (debugInput)
        {
            if (PlayerInputSource.Down(dashKey)) Debug.Log($"[Input] Dash key down. isAttacking={isAttacking} isDashing={isDashing}");
            if (PlayerInputSource.Down(jumpKey)) Debug.Log($"[Input] Jump key down. jumpCount={jumpCount}/{maxJumpCount} isGrounded={isGrounded} isAttacking={isAttacking} isDashing={isDashing}");
            if (PlayerInputSource.Down(attackKey)) Debug.Log($"[Input] Attack key down. isAttacking={isAttacking} isDashing={isDashing}");
        }

        if (bladeStormPresentationLock) return;

        if (SkillDrivesRigidbodyMovement) return;

        // 2026-10-15 조작감 개선: 평타 중이라도 좌우 이동 입력은 계속 읽는다(완전 고정 금지).
        // 적에게 둘러싸인 상태에서 평타를 누를 때마다 그 자리에 얼어붙는 게 "조작감이 둔하다"는
        // 피드백의 핵심 원인이었음 — 대시/점프/재공격만 평타가 끝날 때까지 막는다.
        horizontalInput = PlayerInputSource.Horizontal;   // 키보드(데모 중엔 어트랙트 봇)

        if (horizontalInput != 0)
            sprite.flipX = horizontalInput < 0;

        // 보완목록 CT-2: 점프 입력 버퍼 — 착지 직전(2단 점프를 다 쓴 상태)이나 평타 중에 누른 점프를 잠깐 기억
        if (PlayerInputSource.Down(jumpKey))
            jumpBufferedUntil = Time.time + JumpBufferWindow;

        if (isAttacking)
        {
            // 평타 모션 중 재입력은 버리지 않고 버퍼링했다가 모션이 끝나자마자 바로 이어서 발동.
            if (PlayerInputSource.Down(attackKey))
            {
                attackBuffered = true;
                attackBufferExpireTime = Time.time + AttackBufferWindow;
            }

            // 보완목록 CT-1: 평타 후반(판정이 끝난 뒤, 모션 50% 이후)에는 대시로 끊을 수 있음
            if (PlayerInputSource.Down(dashKey) && AttackProgress() >= DashCancelFromProgress)
            {
                CancelAttackForDash();
                TryDash();
            }
            return;
        }

        if (PlayerInputSource.Down(dashKey))
        {
            TryDash();
        }

        if (Time.time <= jumpBufferedUntil && jumpCount < maxJumpCount)
        {
            jumpBufferedUntil = -1f;
            Jump();
        }

        if (PlayerInputSource.Down(attackKey) || (attackBuffered && Time.time <= attackBufferExpireTime))
        {
            attackBuffered = false;
            Attack();
        }
    }

    void RegenStamina()
    {
        if (currentStamina >= maxStamina) return;
        if (Time.time - lastStaminaUseTime < staminaRegenDelayAfterUse) return;

        currentStamina = Mathf.Min(maxStamina, currentStamina + staminaRegenPerSecond * Time.deltaTime);
        if (staminaSlider != null) staminaSlider.value = currentStamina;
    }

    void RegenHealth()
    {
        if (bonusHpRegenPerSecond <= 0f) return;
        if (currentHealth <= 0 || currentHealth >= maxHealth) return;

        hpRegenCarry += bonusHpRegenPerSecond * Time.deltaTime;
        int whole = Mathf.FloorToInt(hpRegenCarry);
        if (whole <= 0) return;

        hpRegenCarry -= whole;
        currentHealth = Mathf.Min(maxHealth, currentHealth + whole);
        if (hpSlider != null) hpSlider.value = currentHealth;
    }

    public bool TrySpendStamina(float amount)
    {
        if (amount <= 0f) return true;
        if (currentStamina < amount) return false;

        currentStamina -= amount;
        lastStaminaUseTime = Time.time;
        if (staminaSlider != null) staminaSlider.value = currentStamina;
        return true;
    }

    public void RefillStamina()
    {
        currentStamina = maxStamina;
        if (staminaSlider != null) staminaSlider.value = currentStamina;
    }

    public bool IsDead => currentHealth <= 0;
    /// <summary>구형 피격 경직 플래그는 제거됨. 호환용으로 항상 false.</summary>
    public bool IsHurt => false;
    public bool IsAttacking => isAttacking;
    public bool IsDashing => isDashing;
    public int CurrentHealth => currentHealth;
    public float LastPotionTime => lastPotionTime;
    public float CurrentStamina => currentStamina;
    public float MaxStamina => maxStamina;

    public bool CanUseAction()
    {
        return !IsDead && !isAttacking && !isDashing && !SkillDrivesRigidbodyMovement && !bladeStormPresentationLock;
    }

    public bool BladeStormPresentationLocked => bladeStormPresentationLock;

    public void SetBladeStormPresentationLock(bool active)
    {
        bladeStormPresentationLock = active;
        if (active && rb != null && rb.bodyType == RigidbodyType2D.Dynamic)
            rb.linearVelocity = Vector2.zero;
    }

    /// <summary>검기난무 연출용: 평타와 동일한 공속 보정으로 공격 클립이 끝 근처까지 재생되는 대기 시간(초).</summary>
    public float BladeStormAttackToFreezeWaitSeconds(float normalizedEnd = 0.88f)
    {
        float atkSpd = Mathf.Max(0.2f, 1f + attackSpeedBonusPercent / 100f);
        return Mathf.Max(0.05f, attackDuration * Mathf.Clamp01(normalizedEnd) / atkSpd);
    }

    public void SetSkillDrivesRigidbodyMovement(bool value)
    {
        SkillDrivesRigidbodyMovement = value;
    }

    void TryDash()
    {
        if (isDashing) return;
        if (SkillDrivesRigidbodyMovement) return;
        if (Time.time - lastDashTime < dashCooldown) return;
        if (isAttacking || bladeStormPresentationLock) return;
        if (!TrySpendStamina(EffectiveStaminaCost(dashStaminaCost))) return;

        float dir = horizontalInput;
        if (Mathf.Abs(dir) < 0.01f)
        {
            dir = sprite != null && sprite.flipX ? -1f : 1f;
        }

        lastDashTime = Time.time;
        justDodgeWindowEnd = Time.time + JustDodgeSettings.WindowSeconds;
        if (AudioManager.Instance != null) AudioManager.Instance.PlayPlayerDash();
        StartCoroutine(DashRoutine(dir));
    }

    System.Collections.IEnumerator DashRoutine(float direction)
    {
        isDashing = true;

        float endTime = Time.time + dashDuration;
        while (Time.time < endTime)
        {
            rb.linearVelocity = new Vector2(direction * dashSpeed, rb.linearVelocity.y);
            yield return null;
        }

        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        isDashing = false;
    }
    void Jump()
    {
        if (bladeStormPresentationLock) return;
        if (SkillDrivesRigidbodyMovement) return;

        rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
        anim.SetBool("isJumping", true);
        if (AudioManager.Instance != null) AudioManager.Instance.PlayPlayerJump();

        jumpCount++;
    }

    void GroundCheck()

    {
        isGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
       
        if (isGrounded)
        {
            anim.SetBool("isJumping", false);
            jumpCount = 0;
        }
    }

    public void Attack()
    {
        if (isAttacking || isDashing || IsDead || SkillDrivesRigidbodyMovement || bladeStormPresentationLock) return;

        if (attackRoutine != null)
            StopCoroutine(attackRoutine);
        // 휘두르기 시작 이펙트는 코루틴 밖에서 바로 — 코루틴 첫 구간도 동기 실행이라 플레이 타이밍은 같고,
        // 코루틴이 돌지 않는 EditMode 테스트(PlayerAttackVfxTests)에서도 검증됨.
        SpawnAttackVfx();
        attackRoutine = StartCoroutine(AttackRoutine());
    }

    /// 평타 모션 진행도(0~1, 공속 반영).
    float AttackProgress()
    {
        float atkSpd = Mathf.Max(0.2f, 1f + attackSpeedBonusPercent / 100f);
        return Mathf.Clamp01((Time.time - attackStartTime) / Mathf.Max(0.05f, attackDuration / atkSpd));
    }

    /// 대시 캔슬: 판정은 이미 끝난 구간이므로 남은 모션만 끊는다(버퍼된 평타도 버림).
    void CancelAttackForDash()
    {
        if (attackRoutine != null) { StopCoroutine(attackRoutine); attackRoutine = null; }
        attackBuffered = false;
        EndAttack();
    }

    IEnumerator AttackRoutine()
    {
        isAttacking = true;
        attackStartTime = Time.time;
        anim.SetTrigger("isAttacking");
        if (AudioManager.Instance != null) AudioManager.Instance.PlayPlayerAttack();

        float atkSpd = Mathf.Max(0.2f, 1f + attackSpeedBonusPercent / 100f);
        yield return new WaitForSeconds(0.1f / atkSpd);
        PerformAttack();
        yield return new WaitForSeconds(Mathf.Max(0.05f, (attackDuration - 0.1f) / atkSpd));
        EndAttack();
        attackRoutine = null;
    }

    void SpawnAttackVfx()
    {
        if (attackEffectPrefab == null || attackPoint == null) return;

        float releaseAfter = attackEffectDestroyAfter;
        ParticleSystem prefabPs = attackEffectPrefab.GetComponentInChildren<ParticleSystem>(true);
        if (prefabPs != null)
        {
            var main = prefabPs.main;
            float extraLife = Mathf.Max(main.startLifetime.constant, main.startLifetime.constantMax);
            releaseAfter = Mathf.Max(0.05f, main.duration + extraLife + 0.2f);
        }

        VfxPool.Spawn(attackEffectPrefab, attackPoint.position, attackPoint.rotation, releaseAfter);
    }

    static readonly Collider2D[] AttackOverlapScratch = new Collider2D[36];
    readonly System.Collections.Generic.HashSet<IEnemyHealth> attackStruckScratch = new System.Collections.Generic.HashSet<IEnemyHealth>();

    [Header("히트스탑")]
    [InspectorName("히트스탑 지속 시간(초)")]
    public float hitstopDuration = 0.07f;
    [InspectorName("보스 히트스탑 지속 시간(초)")]
    public float bossHitstopDuration = 0.10f;
    [Tooltip("치명타가 들어간 프레임의 히트스탑(전투밸런스 기획서 §8.4)")]
    [InspectorName("치명 히트스탑 지속 시간(초)")]
    public float critHitstopDuration = 0.09f;
    private Coroutine hitstopRoutine;
    int critFrame = -1;

    /// 이번 프레임에 치명타가 들어갔음 — 이어지는 NotifyCombatHit의 히트스탑을 늘린다(프레임당 한 번).
    public void MarkCritThisFrame() => critFrame = Time.frameCount;

    [Header("피격 카메라 셰이크")]
    [Tooltip("플레이어가 피격당했을 때 카메라 셰이크 강도. 공격 히트스탑과 달리 Time.timeScale은 멈추지 않음(조작 반응성 유지).")]
    [InspectorName("피격 셰이크 강도")]
    public float playerHurtShakeIntensity = 0.10f;
    [InspectorName("피격 셰이크 지속(초)")]
    public float playerHurtShakeDuration = 0.08f;

    void PerformAttack()
    {
        int n = OverlapQuery2D.Circle(
            attackPoint.position, attackRange, enemyLayer, AttackOverlapScratch);

        bool hitAny  = false;
        bool hitBoss = false;
        attackStruckScratch.Clear();

        for (int i = 0; i < n; i++)
        {
            Collider2D enemy = AttackOverlapScratch[i];
            if (enemy == null) continue;
            // 2026-11-04: 스킬과 같은 단일 경로(EnemyDamageBridge)로. 콜라이더가 여러 개인 적도 한 번만.
            IEnemyHealth target = EnemyDamageBridge.ResolveTarget(enemy.gameObject);
            if (target == null || !attackStruckScratch.Add(target)) continue;
            int raw = Mathf.Max(1, Mathf.RoundToInt(AttackPower * BalanceCfg.skills.basicCoef));
            if (EnemyDamageBridge.ApplyDamage(enemy.gameObject, new DamageInfo(raw, DamageSource.Basic), out DamageResult r))
            {
                hitAny = true;
                hitBoss |= r.wasBoss;
            }
        }

        if (hitAny)
            // 2026-09-30 사용자 요청: 평타 타격 카메라 셰이크 제거(히트스탑은 유지, 손맛은 남기되 흔들림만 뺌).
            NotifyCombatHit(hitBoss, shake: false);
    }

    /// <summary>
    /// 적을 성공적으로 타격했을 때 공용 히트스탑(+선택적 카메라 셰이크)을 재생합니다.
    /// 평타(PerformAttack)뿐 아니라 Q/E/R/G/H 스킬·투사체(EnemyDamageBridge 경유)에서도 호출해
    /// 모든 공격 수단의 타격감이 동일한 규칙을 따르도록 함 (2026-08-14 폴리싱).
    /// </summary>
    // 2026-10-14: 평타에 이어 W(관통) 등 한 번에 여러 적을 맞히는 스킬에서 적중마다 셰이크가
    // 겹쳐 쌓여 화면이 계속 흔들린다는 피드백 — 기본값을 셰이크 없음으로 변경(히트스탑은 유지).
    public void NotifyCombatHit(bool isBoss) => NotifyCombatHit(isBoss, shake: false);

    /// <param name="shake">false면 히트스탑만 걸고 카메라 셰이크는 생략(평타 전용, 2026-09-30).</param>
    public void NotifyCombatHit(bool isBoss, bool shake)
    {
        float hs = isBoss ? bossHitstopDuration : hitstopDuration;
        if (critFrame == Time.frameCount)
            hs = Mathf.Max(hs, critHitstopDuration);
        TriggerHitstop(hs);
        if (shake && CameraFollow.Instance != null)
            CameraFollow.Instance.Shake();
    }

    void TriggerHitstop(float duration)
    {
        if (hitstopRoutine != null) StopCoroutine(hitstopRoutine);
        hitstopRoutine = StartCoroutine(HitstopRoutine(duration));
    }

    PauseManager cachedPause;

    IEnumerator HitstopRoutine(float duration)
    {
        Time.timeScale = 0f;
        yield return new WaitForSecondsRealtime(duration);

        // 2026-09-30 버그수정: 적을 처치한 타격이 레벨업/웨이브 보상 선택을 동시에 띄우면,
        // 히트스탑이 끝나는 시점(실시간 기준이라 선택 패널과 무관하게 흐름)에 여기서 무조건
        // timeScale=1로 되돌려 WaveBonusManager/RunInventoryManager가 걸어둔 일시정지를
        // 풀어버려서 선택하는 동안 몬스터에게 계속 맞을 수 있었음. 다른 모달이 여전히
        // 일시정지를 원하면 복원하지 않는다.
        // 2026-11-11: 타격 직후(0.07초 안) ESC로 일시정지하면 여기서 시간을 되돌려 일시정지 뒤에서 게임이 계속 돌던 문제도 막음
        if (cachedPause == null) cachedPause = FindAnyObjectByType<PauseManager>();
        bool otherModalWantsPause =
            (WaveBonusManager.Instance != null && WaveBonusManager.Instance.IsSelecting) ||
            (RunInventoryManager.Instance != null && RunInventoryManager.Instance.IsSwapModeActive) ||
            (cachedPause != null && cachedPause.IsPaused);

        if (!otherModalWantsPause)
            Time.timeScale = 1f;

        hitstopRoutine = null;
    }


    void EndAttack()
    {
        isAttacking = false;
    }

    /// 기존 호출부 호환: 종류를 안 주면 타격(Strike) = 저스트 회피 가능.
    public void TakeDamage(int damage) => TakeDamage(damage, HitKind.Strike);

    /// 모든 플레이어 피해의 입구. 장판·범위는 HitKind.Hazard, 튜토리얼 강제 피해는 Scripted로 넘겨 저스트 회피에서 뺀다.
    public DamageOutcome TakeDamage(int damage, HitKind kind)
    {
        if (currentHealth <= 0) return DamageOutcome.Ignored;
        if (AttractMode.Active) return DamageOutcome.Ignored;   // 어트랙트 데모 중엔 무적(보완목록 BT-1)

        // 저스트 회피: 대시 직후 구간 안에 타격·투사체가 닿으면 성공. 구간은 한 번 쓰면 끝(여러 프레임 닿아도 1회).
        if ((kind == HitKind.Strike || kind == HitKind.Projectile) && Time.time < justDodgeWindowEnd)
        {
            justDodgeWindowEnd = -999f;
            OnJustDodge();
            return DamageOutcome.JustDodged;
        }

        if (damage <= 0) return DamageOutcome.Ignored;   // (튜토리얼 연습탄은 피해 0이지만 위에서 저스트 판정은 받음)
        if (Time.time < nextDamageAllowedTime) return DamageOutcome.Ignored;

        int dealt = ApplyIncomingDamageMitigation(damage);
        if (dealt <= 0) return DamageOutcome.Ignored;

        currentHealth -= dealt;
        nextDamageAllowedTime = Time.time + Mathf.Max(0f, hurtInvulnerabilityDuration);
        DamageTaken?.Invoke(dealt);

        if (hpSlider != null)
            hpSlider.value = currentHealth;

        if (AudioManager.Instance != null) AudioManager.Instance.PlayPlayerHurt();

        BeginHitFlash();

        // 2026-10-14 버그수정: 적이 여러 번 연속으로 때릴 때마다(새 보스의 잡몹 소환 등) 화면이
        // 계속 흔들려 어지럽다는 피드백으로 피격 카메라 셰이크 제거. 히트 플래시로는 타격감 유지.

        if (currentHealth <= 0)
            Die();
        return DamageOutcome.Hit;
    }

    /// 저스트 회피 성공(기획서 §2.3): 스태미나 환급 · 대시 쿨 초기화 · 성공 후 무적 · 적 몸 통과 · 연출.
    void OnJustDodge()
    {
        var j = CombatBalanceConfig.Active.justDodge;
        JustDodgeCount++;
        RestoreStamina(j.staminaRefund);
        if (j.resetDashCooldown) lastDashTime = -999f;
        float grace = Mathf.Max(0f, j.postInvulnSeconds);
        justDodgeGraceUntil = Time.time + grace;
        if (Time.time + grace > nextDamageAllowedTime) nextDamageAllowedTime = Time.time + grace;
        if (j.passThroughEnemies) StartCoroutine(PassThroughEnemies(grace));
        JustDodgeFx.Play(this);
        JustDodged?.Invoke();
    }

    /// 성공 후 무적 동안 주변 적 몸과 부딪히지 않게(피했는데 몸에 막혀 바로 또 맞는 억울함 방지).
    System.Collections.IEnumerator PassThroughEnemies(float seconds)
    {
        Collider2D mine = GetComponent<Collider2D>();
        if (mine == null || seconds <= 0f) yield break;
        RestoreEnemyCollisions(mine);
        var hits = Physics2D.OverlapCircleAll(transform.position, 4.5f);
        var list = new System.Collections.Generic.List<Collider2D>();
        foreach (var c in hits)
        {
            if (c == null || c == mine || c.isTrigger) continue;
            if (c.GetComponentInParent<IEnemyHealth>() == null) continue;
            Physics2D.IgnoreCollision(mine, c, true);
            list.Add(c);
        }
        justDodgeIgnored = list.ToArray();
        yield return new WaitForSeconds(seconds);
        RestoreEnemyCollisions(mine);
    }

    void RestoreEnemyCollisions(Collider2D mine)
    {
        if (justDodgeIgnored == null) return;
        foreach (var c in justDodgeIgnored)
            if (c != null && mine != null) Physics2D.IgnoreCollision(mine, c, false);
        justDodgeIgnored = null;
    }

    void BeginHitFlash()
    {
        EnsureHitFlashMpb();
        if (hitFlashRenderers == null || hitFlashRenderers.Length == 0 || hitFlashBaseColors == null)
            CacheHitFlashRenderers();
        if (hitFlashRenderers == null || hitFlashBaseColors == null) return;

        for (int i = 0; i < hitFlashRenderers.Length; i++)
        {
            if (hitFlashRenderers[i] != null)
            {
                hitFlashRenderers[i].SetPropertyBlock(null);
                hitFlashBaseColors[i] = hitFlashRenderers[i].color;
            }
        }

        hitFlashEndUnscaled = Time.unscaledTime + Mathf.Max(0.08f, hitFlashDuration);
        hitFlashActive = true;
        ApplyHitFlashVisual();
    }

    /// 판 기록(BalanceRunLog)용: 실제로 깎인 피해량 / 사망 위치.
    public static event System.Action<int> DamageTaken;
    public static event System.Action<Vector3> Died;

    void Die()
    {
        Debug.Log($"{gameObject.name} died.");
        Died?.Invoke(transform.position);

        // 사용자 요청(2026-09-30): 죽고 다시 시작하면 레벨·인벤토리 초기화. 실제 초기화는
        // 다음 GameScene 진입 시 GameSceneRunBootstrap이 이 플래그를 보고 수행.
        RunSessionState.MarkDied();

        rb.linearVelocity = Vector2.zero;
        rb.bodyType = RigidbodyType2D.Static;
        enabled = false;
        anim.enabled = false;
        transform.rotation = Quaternion.Euler(0, 0, 90);
        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;
        if (gameOverManager != null)
        {
            gameOverManager.ShowGameOver();
        }
        else
        {
            // 씬에 GameOverManager가 없을 때의 폴백 — 런타임 오버레이로 타이틀 복귀 경로 보장.
            GameOverScreen.Show();
        }
    }
    public void HealToFull()
    {
        currentHealth = maxHealth;
        if (hpSlider != null)
            hpSlider.value = currentHealth;
    }

    public void Heal(int amount)
    {
        if (amount <= 0 || currentHealth <= 0) return;
        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        if (hpSlider != null) hpSlider.value = currentHealth;
    }

    /// <summary>피격 연출 없이 체력만 감소합니다(대가형 스킬 등).</summary>
    public bool TryPayHealthCost(int amount)
    {
        if (amount <= 0) return true;
        if (currentHealth <= amount) return false;
        currentHealth -= amount;
        if (hpSlider != null) hpSlider.value = currentHealth;
        return true;
    }

    /// <summary><see cref="TakeDamage"/>와 별개로 외부 피격 타이머를 연장합니다.</summary>
    public void ExtendDamageImmunity(float seconds)
    {
        if (seconds <= 0f || currentHealth <= 0) return;
        float until = Time.time + seconds;
        if (until > nextDamageAllowedTime)
            nextDamageAllowedTime = until;
    }

    public void RestoreStamina(float amount)
    {
        if (amount <= 0f || currentHealth <= 0) return;
        currentStamina = Mathf.Min(maxStamina, currentStamina + amount);
        if (staminaSlider != null) staminaSlider.value = currentStamina;
    }

    public void IncreaseMaxHealth(int amount)
    {
        if (amount == 0) return;
        maxHealth = Mathf.Max(20, maxHealth + amount);
        currentHealth = Mathf.Min(currentHealth, maxHealth);
        if (hpSlider != null)
        {
            hpSlider.maxValue = maxHealth;
            hpSlider.value = currentHealth;
        }
    }

    public void IncreaseMaxStamina(float amount)
    {
        if (Mathf.Abs(amount) < 0.001f) return;
        maxStamina = Mathf.Max(10f, maxStamina + amount);
        currentStamina += amount * 0.4f;
        currentStamina = Mathf.Min(currentStamina, maxStamina);
        if (staminaSlider != null)
        {
            staminaSlider.maxValue = maxStamina;
            staminaSlider.value = currentStamina;
        }
    }

    public void AddAttackSpeedBonusPercent(float percentPoints)
    {
        if (Mathf.Abs(percentPoints) < 0.001f) return;
        attackSpeedBonusPercent = Mathf.Clamp(attackSpeedBonusPercent + percentPoints, 0f, BalanceCfg.stats.attackSpeedCap);
    }

    // ───────── 전투밸런스 기획서 §3·§5 (2026-11-04 단계 4) ─────────

    static CombatBalanceConfig BalanceCfg => CombatBalanceConfig.Active;

    int bonusAttack;
    float bonusCritChance, bonusCritDamage, bonusPenetration, moveSpeedBonusPercent, baseMoveSpeed = -1f;
    int damageTakenStacks, staminaCostStacks;

    /// 공격력 = 기본 20 + 레벨당 1 + 공격력 스탯. 평타·스킬·출혈 전부의 기준(§2).
    public int AttackPower => BalanceCfg.player.attack + BalanceCfg.player.attackPerLevel * (RunLevelState.Level - 1) + bonusAttack;
    public float CritChance => Mathf.Min(BalanceCfg.stats.critChanceCap, BalanceCfg.player.critChance + bonusCritChance);
    public float CritDamage => BalanceCfg.player.critDamage + bonusCritDamage;
    public float DefensePenetration => Mathf.Min(BalanceCfg.stats.penetrationCap, BalanceCfg.player.defensePenetration + bonusPenetration);
    public int BonusAttack => bonusAttack;
    public float MoveSpeedBonusPercent => moveSpeedBonusPercent;

    public bool IsCritChanceCapped => CritChance >= BalanceCfg.stats.critChanceCap - 0.0001f;
    public bool IsPenetrationCapped => DefensePenetration >= BalanceCfg.stats.penetrationCap - 0.0001f;
    public bool IsAttackSpeedCapped => attackSpeedBonusPercent >= BalanceCfg.stats.attackSpeedCap - 0.001f;
    public bool IsMoveSpeedCapped => moveSpeedBonusPercent >= BalanceCfg.stats.moveSpeedCap - 0.001f;
    public bool HasCritChanceStat => bonusCritChance > 0.0001f;

    /// 씬에 직렬화된 옛 값 대신 설정 파일의 기본값(체력 140 + 레벨당 5, 물약 쿨)을 씀.
    void ApplyBalanceBase()
    {
        var p = BalanceCfg.player;
        maxHealth = p.maxHealth + p.maxHealthPerLevel * (RunLevelState.Level - 1);
        potionCooldown = p.potionCooldown;
        if (baseMoveSpeed < 0f) baseMoveSpeed = moveSpeed;
    }

    void OnEnable() => RunLevelState.LeveledUp += OnLeveledUp;

    /// 레벨업 자동 성장: ATK +1(AttackPower 계산에 포함), 최대 체력 +5(그만큼 회복). 작은 문구로 알림.
    void OnLeveledUp(int level)
    {
        var p = BalanceCfg.player;
        IncreaseMaxHealth(p.maxHealthPerLevel);
        Heal(p.maxHealthPerLevel);
        ComboReactionPopup.Spawn(transform.position + Vector3.up * 1.6f,
            $"ATK +{p.attackPerLevel} · 체력 +{p.maxHealthPerLevel}", new Color(1f, 0.92f, 0.55f));
    }

    public void AddAttack(int amount) => bonusAttack = Mathf.Max(0, bonusAttack + amount);
    public void AddCritChance(float amount) => bonusCritChance = Mathf.Max(0f, bonusCritChance + amount);
    public void AddCritDamage(float amount) => bonusCritDamage = Mathf.Max(0f, bonusCritDamage + amount);
    public void AddDefensePenetration(float amount) => bonusPenetration = Mathf.Max(0f, bonusPenetration + amount);

    public void AddMoveSpeedBonusPercent(float percentPoints)
    {
        if (baseMoveSpeed < 0f) baseMoveSpeed = moveSpeed;
        moveSpeedBonusPercent = Mathf.Clamp(moveSpeedBonusPercent + percentPoints, 0f, BalanceCfg.stats.moveSpeedCap);
        moveSpeed = baseMoveSpeed * (1f + moveSpeedBonusPercent / 100f);
    }

    /// <seealso cref="WaveBonusManager"/>
    public void AddHpRegenPerSecond(float amount)
    {
        if (Mathf.Abs(amount) < 0.001f) return;
        bonusHpRegenPerSecond = Mathf.Max(0f, bonusHpRegenPerSecond + amount);
    }

    public void AddFlatDamageAbsorb(int amount)
    {
        if (amount == 0) return;
        bonusFlatDamageAbsorb = Mathf.Max(0, bonusFlatDamageAbsorb + amount);
    }

    /// 받는 피해 감소: 스택당 ×0.95 곱연산(10스택 40%, 20스택 64%). 인자는 기존 호출부 호환용 %p(5 = 1스택).
    public void AddIncomingDamageReductionPercent(float percentPoints)
    {
        int step = Mathf.RoundToInt(percentPoints / 5f);
        if (step == 0) return;
        damageTakenStacks = Mathf.Max(0, damageTakenStacks + step);
    }

    /// 스태미나 소모 감소: 스택당 ×0.9 곱연산. 인자는 기존 호출부 호환용 %p(10 = 1스택).
    public void AddStaminaCostReductionPercent(float percentPoints)
    {
        int step = Mathf.RoundToInt(percentPoints / 10f);
        if (step == 0) return;
        staminaCostStacks = Mathf.Max(0, staminaCostStacks + step);
    }

    float DamageTakenMultiplier => Mathf.Pow(BalanceCfg.stats.damageTakenMultPerStack, damageTakenStacks);
    float StaminaCostMultiplier => Mathf.Pow(BalanceCfg.stats.staminaCostMultPerStack, staminaCostStacks);

    /// <summary>대시·Q/W/E 스킬이 실제로 깎을 스태미나(원가 × 0.9^스택, 최소 1).</summary>
    public float EffectiveStaminaCost(float baseCost) => Mathf.Max(1f, baseCost * StaminaCostMultiplier);

    /// <summary>물약: 최대 체력의 30%, 쿨 10초(설정 파일).</summary>
    public float EffectivePotionCooldownSeconds => potionCooldown;

    public int EffectivePotionHealAmount => Mathf.Max(1, Mathf.RoundToInt(maxHealth * BalanceCfg.player.potionHealPercent));

    public float HpRegenPerSecond => bonusHpRegenPerSecond;

    public int FlatDamageAbsorb => bonusFlatDamageAbsorb;

    /// 표시용: 실제 감소율(%) = (1 − 0.95^스택) × 100
    public float IncomingDamageReductionBonusPercent => (1f - DamageTakenMultiplier) * 100f;

    public float StaminaCostReductionBonusPercent => (1f - StaminaCostMultiplier) * 100f;

    /// <summary>피해 흡수를 먼저 빼되 원래 피해의 25% 아래로는 안 내려감(§5.2) → 받는 피해 ×0.95^스택 → 최소 1.</summary>
    int ApplyIncomingDamageMitigation(int rawDamage)
    {
        if (rawDamage <= 0)
            return 0;

        int floor = Mathf.CeilToInt(rawDamage * BalanceCfg.stats.absorbMinDamagePercent);
        int afterAbsorb = Mathf.Max(floor, rawDamage - bonusFlatDamageAbsorb);
        return Mathf.Max(1, Mathf.RoundToInt(afterAbsorb * DamageTakenMultiplier));
    }

    public float AttackSpeedBonusPercent => attackSpeedBonusPercent;

    void ApplySkillBalanceFromInspector()
    {
        if (!applySkillBalanceSheet) return;
        PlayerSkillBalanceSheet s = skillBalance;

        PlayerCrossSlashSkill cs = GetComponent<PlayerCrossSlashSkill>();
        if (cs != null)
        {
            cs.baseDamage = s.crossSlash.baseDamage;
            cs.forwardReach = s.crossSlash.forwardReach;
            cs.crossHalfWidth = s.crossSlash.crossHalfWidth;
            cs.verticalHalfHeight = s.crossSlash.verticalHalfHeight;
            cs.damageAxisCount = Mathf.Clamp(s.crossSlash.damageAxisCount, 1, 2);
            cs.cooldown = s.crossSlash.cooldown;
            cs.staminaCost = s.crossSlash.staminaCost;
        }

        PlayerBladeBoltSkill bolt = GetComponent<PlayerBladeBoltSkill>();
        if (bolt != null)
        {
            bolt.damage = s.bladeBolt.damage;
            bolt.boltHitRadius = s.bladeBolt.boltHitRadius;
            bolt.boltSpeed = s.bladeBolt.boltSpeed;
            bolt.boltLifetime = s.bladeBolt.boltLifetime;
            bolt.boltMaxRange = s.bladeBolt.boltMaxRange;
            bolt.cooldown = s.bladeBolt.cooldown;
            bolt.staminaCost = s.bladeBolt.staminaCost;
        }

        PlayerSlashDashSkill sd = GetComponent<PlayerSlashDashSkill>();
        if (sd != null)
        {
            sd.damage = s.slashDash.damage;
            sd.sweepRadius = s.slashDash.sweepRadius;
            sd.sweepForwardOffset = s.slashDash.sweepForwardOffset;
            sd.slideDuration = s.slashDash.slideDuration;
            sd.slideSpeed = s.slashDash.slideSpeed;
            sd.sweepDamageEveryNFixedFrames = Mathf.Max(1, s.slashDash.sweepDamageEveryNFixedFrames);
            sd.cooldown = s.slashDash.cooldown;
            sd.staminaCost = s.slashDash.staminaCost;
            sd.ApplyProgressionFromUnlocks();
        }

        PlayerDualSkillsGH dual = GetComponent<PlayerDualSkillsGH>();
        if (dual != null)
        {
            dual.stormDamage = s.bladeStorm.damage;
            dual.stormRange = s.bladeStorm.range;
            dual.stormCooldown = s.bladeStorm.cooldown;
        }

        // R 쿨타임은 ApplyBalanceSkillOverrides가 시트 사용 여부와 상관없이 설정 파일 값으로 덮는다.
        ApplyBalanceSkillOverrides();
        if (dual != null)
        {
            dual.stormDamageTickCount = Mathf.Clamp(s.bladeStorm.stormHitTicks < 1 ? 5 : s.bladeStorm.stormHitTicks, 1, 12);
        }
    }

    /// 전투밸런스 기획서 §4.2: R 쿨타임 3.2 → 5초(설정 파일). 밸런스 시트를 꺼도 적용.
    void ApplyBalanceSkillOverrides()
    {
        PlayerDualSkillsGH dual = GetComponent<PlayerDualSkillsGH>();
        if (dual != null)
            dual.stormCooldown = BalanceCfg.skills.rCooldown;
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (applySkillBalanceSheet)
            ApplySkillBalanceFromInspector();
    }
#endif

    void UpdateAnimations()
    {
        bool isMoving = Mathf.Abs(horizontalInput) > 0.01f && isGrounded && !isAttacking && !bladeStormPresentationLock;
        anim.SetBool("isRunning", isMoving);
        TryPlayGroundFootstep(isMoving);
    }

    void TryPlayGroundFootstep(bool isRunningAnim)
    {
        if (!footstepSfxEnabled || !isRunningAnim) return;
        if (isDashing || SkillDrivesRigidbodyMovement || bladeStormPresentationLock) return;
        if (rb == null) return;
        float vx = Mathf.Abs(rb.linearVelocity.x);
        if (vx < footstepMinHorizontalSpeed) return;
        if (Time.time < nextFootstepAllowedTime) return;

        float speedNorm = Mathf.InverseLerp(footstepMinHorizontalSpeed, Mathf.Max(footstepMinHorizontalSpeed + 0.01f, moveSpeed), vx);
        float interval = Mathf.Lerp(footstepMaxInterval, footstepMinInterval, Mathf.Clamp01(speedNorm));
        nextFootstepAllowedTime = Time.time + interval;

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayPlayerFootstepDirt();
    }

    void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);

        if (attackPoint != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(attackPoint.position, attackRange);
        }

        if (drawSkillRangeGizmos)
            DrawSkillBalanceRangeGizmos();
    }

    void DrawSkillBalanceRangeGizmos()
    {
        var q = GetComponent<PlayerCrossSlashSkill>();
        if (q != null) q.DrawBalanceRangeGizmos(new Color(0.25f, 0.95f, 1f, 0.82f));

        var w = GetComponent<PlayerBladeBoltSkill>();
        if (w != null) w.DrawBalanceRangeGizmos(new Color(0.35f, 0.75f, 1f, 0.82f));

        var e = GetComponent<PlayerSlashDashSkill>();
        if (e != null) e.DrawBalanceRangeGizmos(new Color(0.78f, 0.38f, 1f, 0.82f));

        var gh = GetComponent<PlayerDualSkillsGH>();
        if (gh != null)
            gh.DrawBalanceRangeGizmos(new Color(0.12f, 0.55f, 1f, 0.78f));
    }
}
