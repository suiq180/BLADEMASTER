using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// 전방으로 큰 검기를 날리는 원거리 스킬 (W 기본키).
public class PlayerBladeBoltSkill : MonoBehaviour
{
    [Header("참조")]
    [InspectorName("플레이어")]
    public PlayerController player;
    [InspectorName("애니메이터")]
    public Animator animator;

    [Header("입력")]
    [InspectorName("스킬 키")]
    public KeyCode skillKey = KeyCode.W;

    [Header("W 원거리 검기")]
    [InspectorName("재사용 대기(초)")]
    public float cooldown = 5.25f;
    [InspectorName("스태미나 소모")]
    public float staminaCost = 28f;
    [InspectorName("비행 속도")]
    public float boltSpeed = 16f;
    [InspectorName("최대 비행 시간(초)")]
    public float boltLifetime = 1.45f;
    [Tooltip("월드 거리 기준 최대 비행 길이. lifetime과 함께 min(시간, 거리/속도)으로 실제 비행이 정해짐.")]
    [InspectorName("최대 비행 거리")]
    public float boltMaxRange = 20f;
    [Tooltip("검기 판정 반경 — 크게 잡아 넓게 맞춤.")]
    [InspectorName("명중 반경")]
    public float boltHitRadius = 1.36f;
    [InspectorName("데미지")]
    public int damage = 22;
    [InspectorName("적 레이어")]
    public LayerMask enemyLayer;
    [InspectorName("스폰 전방 오프셋")]
    public float spawnForward = 0.62f;
    [InspectorName("스폰 높이 오프셋")]
    public float spawnHeight = 0.14f;

    [Header("이펙트(VFX)")]
    [InspectorName("정렬 순서")]
    public int visualSortingOrder = 112;
    [InspectorName("궤적 스탬프 간격(초)")]
    public float trailInterval = 0.055f;
    [Tooltip("궤적 스탬프·에너지 레이어 크기 감으로 사용(투사체 설정으로 전달).")]
    [InspectorName("궤적 슬래시 스케일")]
    public float trailSlashScale = 4.35f;
    [Tooltip("직진 슬래시 스프라이트 사용 시 투사체에 붙여 같이 직진.")]
    [InspectorName("직진 슬래시 스프라이트 사용")]
    public bool boltUseTravelingSlashSprite = true;
    [Tooltip("경로마다 `boltTrailStampPrefab` 스탬프(비어 있으면 생략).")]
    [InspectorName("궤적 스탬프 사용")]
    public bool boltEmitArcStampTrail = false;
    [Tooltip("직진 슬래시의 월드 스케일(Uniform). PNG 픽셀·PPU에 맞게 조절.")]
    [InspectorName("직진 슬래시 스케일")]
    public float boltTravelingSlashScale = 1.22f;
    [InspectorName("직진 슬래시 색")]
    public Color boltTravelingSlashTint = new Color(0.78f, 0.95f, 1f, 1f);
    [Tooltip("Additive 파티클 + 리본 트레일. 끄면 직진 스프라이트만.")]
    [InspectorName("에너지 파티클 꼬리")]
    public bool boltEnergyParticles = false;
    [Tooltip("직진 검기·스탬프에 쓸 스프라이트. 비우면 Resources `BM_Vfx/BoltTravelSlash` 시도 후 없으면 직진 비주얼 생략.")]
    [InspectorName("초승달 슬래시 스프라이트")]
    public Sprite crescentSlashSprite;
    [Tooltip("발사 직전 손 앞 임포트 이펙트. 비우면 생략.")]
    [InspectorName("시전 충전 이펙트")]
    public GameObject castChargeVfxPrefab;
    [Tooltip("castChargeVfxPrefab 스폰 시 월드 균등 스케일 배율.")]
    [Min(0f)]
    [InspectorName("시전 이펙트 스케일")]
    public float castChargeVfxScale = 1f;
    [Tooltip("검기 소멸 시 임포트 이펙트. 비우면 소멸 VFX 없음.")]
    [InspectorName("소멸 이펙트")]
    public GameObject boltDissipateVfxPrefab;
    [Tooltip("경로 스탬프용 임포트 이펙트(`boltEmitArcStampTrail`일 때). 비우면 생략.")]
    [InspectorName("궤적 스탬프 프리팹")]
    public GameObject boltTrailStampPrefab;

    [Tooltip("비우면 Resources/BM_Vfx/BladeBolt_Common (NamuFX Slash_Ink, 청록)")]
    [InspectorName("일반 검기 이펙트")]
    public GameObject boltCommonVfxPrefab;
    [Tooltip("비우면 Resources/BM_Vfx/BladeBolt_Rare (NamuFX Slash_B, 주황)")]
    [InspectorName("고급 검기 이펙트")]
    public GameObject boltRareVfxPrefab;
    [Tooltip("비우면 Resources/BM_Vfx/BladeBolt_Epic (NamuFX Slash_A, 빨강)")]
    [InspectorName("에픽 검기 이펙트")]
    public GameObject boltEpicVfxPrefab;
    [Tooltip("비우면 Resources/BM_Vfx/BladeBolt_Legendary (NamuFX Slash_Water, 물보라)")]
    [InspectorName("전설 검기 이펙트")]
    public GameObject boltLegendaryVfxPrefab;
    [InspectorName("등급 검기 이펙트 스케일")]
    public float boltTierVfxScale = 0.7f;

    [Tooltip("투사체 궤적 — 초당 파티클 수. 클수록 두꺼운 꼬리.")]
    [InspectorName("에너지 꼬리 초당 방출")]
    public float boltEnergyEmission = 44f;
    [Tooltip("꼬리 길이감(뒤로 밀 속도). 크면 더 길게 늘어집니다.")]
    [InspectorName("에너지 꼬리 뒤로 밀림")]
    public float boltEnergyDriftBack = 3.2f;
    [InspectorName("에너지 입자 수명(초)")]
    public float boltEnergyParticleLife = 0.16f;
    [InspectorName("에너지 시작 버스트 개수")]
    public int boltEnergyStartBurst = 14;

    [Header("스킬 UI(선택)")]
    [InspectorName("스킬 게이지 이미지")]
    public Image skillGaugeFill;
    [InspectorName("스킬 쿨다운 텍스트")]
    public TMP_Text skillCooldownText;
    [InspectorName("준비됨 색")]
    public Color skillReadyColor = new Color(0.25f, 0.95f, 1f, 1f);
    [InspectorName("대기 중 색")]
    public Color skillNotReadyColor = new Color(0.22f, 0.52f, 0.62f, 0.92f);

    float lastCastTime = -999f;
    PlayerSkillUnlocks gates;
    Coroutine castRoutine;

    public float CooldownRemaining => SkillTestSession.SkillCooldownRemainingDisplay(lastCastTime, cooldown);

    void OnDisable()
    {
        if (castRoutine != null)
        {
            StopCoroutine(castRoutine);
            castRoutine = null;
        }
    }

    void Awake()
    {
        if (player == null) player = GetComponent<PlayerController>();
        if (animator == null) animator = GetComponent<Animator>();
        if (player != null && enemyLayer.value == 0)
            enemyLayer = player.enemyLayer;
        gates = GetComponent<PlayerSkillUnlocks>();
        // 인스펙터/구 YAML에서 문자 키가 ASCII 대문자(예: 'W'=87)로 잘못 직렬화된 경우 — Unity KeyCode.W는 119.
        int k = (int)skillKey;
        if (k >= 'A' && k <= 'Z')
            skillKey = (KeyCode)(k + ('a' - 'A'));

        if (boltCommonVfxPrefab == null) boltCommonVfxPrefab = Resources.Load<GameObject>("BM_Vfx/BladeBolt_Common");
        if (boltRareVfxPrefab == null) boltRareVfxPrefab = Resources.Load<GameObject>("BM_Vfx/BladeBolt_Rare");
        if (boltEpicVfxPrefab == null) boltEpicVfxPrefab = Resources.Load<GameObject>("BM_Vfx/BladeBolt_Epic");
        if (boltLegendaryVfxPrefab == null) boltLegendaryVfxPrefab = Resources.Load<GameObject>("BM_Vfx/BladeBolt_Legendary");
    }

    GameObject TierVfxPrefab(SkillTier t) => t switch
    {
        SkillTier.Rare => boltRareVfxPrefab,
        SkillTier.Epic => boltEpicVfxPrefab,
        SkillTier.Legendary => boltLegendaryVfxPrefab,
        _ => boltCommonVfxPrefab
    };

    /// <summary>등급별 검기 개수: 일반·고급 1, 에픽 2, 전설 3.</summary>
    static int BoltCount(SkillTier t) => t switch
    {
        SkillTier.Epic => 2,
        SkillTier.Legendary => 3,
        _ => 1
    };

    void EnsureGates()
    {
        if (gates == null) gates = GetComponent<PlayerSkillUnlocks>();
    }

    bool IsBoltUnlocked()
    {
        EnsureGates();
        return gates != null && gates.bladeBoltUnlocked;
    }

    void SetSkillUiVisible(bool visible)
    {
        if (skillGaugeFill != null) skillGaugeFill.gameObject.SetActive(visible);
        if (skillCooldownText != null) skillCooldownText.gameObject.SetActive(visible);
    }

    void Update()
    {
        bool unlocked = IsBoltUnlocked();
        SetSkillUiVisible(unlocked);
        if (!unlocked) return;

        UpdateSkillUi();

        if (!PlayerInputSource.Down(skillKey)) return;
        TryCast();
    }

    int EffectiveBoltDamage()
    {
        EnsureGates();
        // ATK × W계수(300%) × 등급배율 × 레벨배율(전투밸런스 기획서 §4). 옛 damage 필드는 안 씀.
        SkillTier tier = gates != null && gates.bladeBoltUnlocked ? gates.bladeBoltTier : SkillTier.Common;
        int lvl = gates != null ? Mathf.Max(1, gates.bladeBoltSkillLevel) : 1;
        return CombatBalance.SkillRaw(CombatBalanceConfig.Active.skills.wCoef, tier, lvl);
    }

    public bool TryCast()
    {
        if (!IsBoltUnlocked()) return false;
        if (player == null || !player.CanUseAction()) return false;
        if (SkillTestSession.SkillCooldownBlocks(lastCastTime, cooldown)) return false;
        float effectiveStaminaCost = player.EffectiveStaminaCost(staminaCost);
        if (player.CurrentStamina < effectiveStaminaCost) return false;
        if (!player.TrySpendStamina(effectiveStaminaCost)) return false;
        if (castRoutine != null) return false;

        lastCastTime = Time.time;
        float dirX = ResolveFacingDir();
        castRoutine = StartCoroutine(CoBoltCast(dirX));
        return true;
    }

    IEnumerator CoBoltCast(float dirX)
    {
        EnsureGates();
        SkillTier tier = gates != null ? gates.bladeBoltTier : SkillTier.Common;
        float windup = SkillTierUtil.CastWindupSeconds(tier);
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySkillBladeBoltLaunch();
        SpawnCastChargeVfx(dirX);
        if (windup > 0.001f)
            yield return new WaitForSeconds(windup);

        TriggerCastAnim();

        int bolts = BoltCount(tier);
        GameObject tierVfx = TierVfxPrefab(tier);
        int full = EffectiveBoltDamage();
        for (int i = 0; i < bolts; i++)
        {
            float yOff = (i - bolts * 0.5f) * 0.11f;
            int boltDamage = bolts <= 1 ? full : Mathf.Max(1, Mathf.RoundToInt(full * 0.72f / Mathf.Sqrt(bolts)));
            SpawnBolt(dirX, boltDamage, yOff, tierVfx);
            if (i < bolts - 1)
                yield return new WaitForSeconds(0.06f);
        }

        castRoutine = null;
    }

    float ResolveFacingDir()
    {
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null && sr.flipX) return -1f;
        return 1f;
    }

    void SpawnCastChargeVfx(float dirX)
    {
        if (castChargeVfxPrefab == null) return;
        if (castChargeVfxScale <= 0.01f) return;
        if (SkillFxTuning.SuppressAllSkillVfx) return;
        Vector3 p = transform.position + new Vector3(dirX * spawnForward * 0.42f, spawnHeight + 0.05f, 0f);
        SkillImportedVfxUtil.TrySpawnFacing(castChargeVfxPrefab, p, dirX, 0.22f, visualSortingOrder + 12, castChargeVfxScale);
    }

    /// <summary>거리·시간 중 먼저 도달하는 쪽으로 비행 시간을 제한합니다.</summary>
    public float EffectiveBoltFlightSeconds()
    {
        float byRange = boltMaxRange / Mathf.Max(0.5f, boltSpeed);
        return Mathf.Max(0.06f, Mathf.Min(boltLifetime, byRange));
    }

    void SpawnBolt(float dirX, int dmg, float yOffsetWorld = 0f, GameObject travelVfxPrefab = null)
    {
        Vector2 dir = new Vector2(dirX, 0f);
        Vector3 pos = transform.position + new Vector3(dirX * spawnForward, spawnHeight + yOffsetWorld, 0f);

        GameObject go = new GameObject("PlayerBladeBolt");
        go.transform.position = pos;

        if (boltEnergyParticles)
        {
            var ev = go.AddComponent<BladeBoltEnergyVfx>();
            ev.emissionPerSecond = boltEnergyEmission;
            ev.driftBackSpeed = boltEnergyDriftBack;
            ev.particleLife = boltEnergyParticleLife;
            ev.startBurstCount = boltEnergyStartBurst;
        }

        var bolt = go.AddComponent<BladeBoltProjectile>();
        bolt.TrailStampPrefab = boltTrailStampPrefab;
        bolt.DissipateVfxPrefab = boltDissipateVfxPrefab;
        bolt.TrailInterval = trailInterval;
        bolt.TrailVisualScale = trailSlashScale;
        bolt.UseEnergyVfx = boltEnergyParticles;
        bolt.UseTravelingSlashSprite = boltUseTravelingSlashSprite;
        bolt.EmitArcStampTrail = boltEmitArcStampTrail;
        bolt.TravelingSpriteScale = boltTravelingSlashScale;
        bolt.TravelingSpriteTint = boltTravelingSlashTint;
        bolt.TravelVfxPrefab = travelVfxPrefab;
        bolt.TravelVfxScale = boltTierVfxScale;
        bolt.Launch(dir, enemyLayer, boltSpeed, EffectiveBoltFlightSeconds(), boltHitRadius, dmg, visualSortingOrder, crescentSlashSprite);
    }

    void TriggerCastAnim()
    {
        if (animator == null) return;

        foreach (AnimatorControllerParameter p in animator.parameters)
        {
            if (p.name == "isAttacking" && p.type == AnimatorControllerParameterType.Trigger)
            {
                animator.SetTrigger("isAttacking");
                return;
            }

            if (p.name == "isSkill" && p.type == AnimatorControllerParameterType.Trigger)
            {
                animator.SetTrigger("isSkill");
                return;
            }
        }
    }

    void UpdateSkillUi()
    {
        if (skillGaugeFill == null && skillCooldownText == null) return;
        if (player == null) return;

        float remainingCd = CooldownRemaining;
        float effectiveStaminaCost = player.EffectiveStaminaCost(staminaCost);
        bool cooldownReady = remainingCd <= 0.001f;
        bool staminaReady = player.CurrentStamina >= effectiveStaminaCost;
        bool ready = cooldownReady && staminaReady;

        if (skillGaugeFill != null)
        {
            if (ready)
                skillGaugeFill.fillAmount = 1f;
            else if (cooldownReady && !staminaReady)
                skillGaugeFill.fillAmount = Mathf.Clamp01(player.CurrentStamina / Mathf.Max(0.01f, effectiveStaminaCost));
            else
                skillGaugeFill.fillAmount = cooldown > 0.01f ? Mathf.Clamp01(remainingCd / cooldown) : 1f;

            skillGaugeFill.color = ready ? skillReadyColor : skillNotReadyColor;
        }

        if (skillCooldownText != null)
        {
            string meta = SkillMetaTail();
            string suf = string.IsNullOrEmpty(meta) ? "" : $"  |  {meta}";

            if (cooldownReady)
                skillCooldownText.text = (staminaReady ? "READY" : "NO STA") + suf;
            else
                skillCooldownText.text = remainingCd.ToString("0.0") + "s" + suf;
        }
    }

    string SkillMetaTail()
    {
        EnsureGates();
        if (gates == null || !gates.bladeBoltUnlocked) return "";
        return $"{SkillTierUtil.ShortKo(gates.bladeBoltTier)}·Lv{gates.bladeBoltSkillLevel}";
    }

    /// <summary>W 검기 스폰·이동 거리·판정 반경 미리보기.</summary>
    public void DrawBalanceRangeGizmos(Color color)
    {
        float dirX = ResolveFacingDir();
        Vector2 spawn = (Vector2)transform.position + new Vector2(dirX * spawnForward, spawnHeight);
        SkillGizmo2D.DrawWireCircle(spawn, boltHitRadius, color);
        float dist = boltSpeed * EffectiveBoltFlightSeconds();
        Vector2 end = spawn + new Vector2(dirX * dist, 0f);
        Color line = new Color(color.r, color.g, color.b, 0.35f);
        Gizmos.color = line;
        Gizmos.DrawLine(new Vector3(spawn.x, spawn.y, 0f), new Vector3(end.x, end.y, 0f));
        SkillGizmo2D.DrawWireCircle(end, boltHitRadius, Color.Lerp(color, new Color(1f, 0.35f, 0.35f, 1f), 0.25f), 24);
    }
}
