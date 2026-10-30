using UnityEngine;

/// 전·후 십자형 베기 (Q). 두 박스 중복 적은 한 번만.
/// VFX는 에셋 스토어 프리팹만 사용(절차형 아크 없음).
public class PlayerCrossSlashSkill : MonoBehaviour
{
    static readonly Collider2D[] BoxOverlapScratch = new Collider2D[48];
    [Header("참조")]
    [InspectorName("플레이어")]
    public PlayerController player;
    [InspectorName("애니메이터")]
    public Animator animator;
    [Header("입력")]
    [InspectorName("스킬 키")]
    public KeyCode skillKey = KeyCode.Q;
    [Header("Q 교차 베기")]
    [InspectorName("재사용 대기(초)")]
    public float cooldown = 7f;
    [InspectorName("스태미나 소모")]
    public float staminaCost = 24f;
    [InspectorName("기본 데미지")]
    public int baseDamage = 15;
    [InspectorName("전방 판정 거리")]
    public float forwardReach = 2.4f;
    [InspectorName("십자 가로 반폭")]
    public float crossHalfWidth = 0.38f;
    [InspectorName("십자 세로 반높이")]
    public float verticalHalfHeight = 1.25f;
    [Tooltip("1=가로 박스만, 2=가로+세로(십자)")]
    [Range(1, 2)]
    [InspectorName("피해 판정 축 개수")]
    public int damageAxisCount = 2;
    [InspectorName("적 레이어")]
    public LayerMask enemyLayer;
    [InspectorName("이펙트 정렬 순서")]
    public int visualSortingOrder = 104;

    [Header("이펙트(VFX)")]
    [Tooltip("비우면 Resources/BM_Vfx/CrossSlashSimple 등을 시도합니다.")]
    [InspectorName("교차 베기 프리팹")]
    public GameObject crossSlashImportedPrefab;
    [Tooltip("비우면 Resources/BM_Vfx/CrossSlash_Rare (Shiny Slash)")]
    [InspectorName("고급 교차 베기 프리팹")]
    public GameObject crossSlashRarePrefab;
    [Tooltip("비우면 Resources/BM_Vfx/CrossSlash_Epic (Double Slash)")]
    [InspectorName("에픽 교차 베기 프리팹")]
    public GameObject crossSlashEpicPrefab;
    [Tooltip("비우면 Resources/BM_Vfx/CrossSlash_Legendary (Multiple Slash 2)")]
    [InspectorName("전설 교차 베기 프리팹")]
    public GameObject crossSlashLegendaryPrefab;
    [Tooltip("풀에 반납까지 대기 시간(초). 프리팹 파티클 길이보다 약간 길게.")]
    [InspectorName("VFX 풀 유지(초)")]
    public float crossSlashVfxReleaseAfter = 0.55f;
    [InspectorName("고급 VFX 풀 유지(초)")]
    public float crossSlashRareVfxReleaseAfter = 1.35f;
    [InspectorName("에픽 VFX 풀 유지(초)")]
    public float crossSlashEpicVfxReleaseAfter = 0.7f;
    [InspectorName("전설 VFX 풀 유지(초)")]
    public float crossSlashLegendaryVfxReleaseAfter = 1.25f;
    [InspectorName("VFX 위치 오프셋")]
    public Vector3 crossSlashVfxOffset = new Vector3(0f, 0.13f, 0f);
    [Tooltip("전방 범위에 따라 스케일을 살짝 키웁니다.")]
    [InspectorName("전방 거리당 VFX 스케일")]
    public float crossSlashVfxScalePerReach = 0.04f;
    [InspectorName("VFX 스케일 최소")]
    public float crossSlashVfxScaleMin = 0.62f;
    [InspectorName("VFX 스케일 최대")]
    public float crossSlashVfxScaleMax = 0.95f;

    float lastCastTime = -999f;
    PlayerSkillUnlocks gates;

    public float CooldownRemaining => SkillTestSession.SkillCooldownRemainingDisplay(lastCastTime, cooldown);

    void Awake()
    {
        if (player == null) player = GetComponent<PlayerController>();
        if (animator == null) animator = GetComponent<Animator>();
        if (player != null && enemyLayer.value == 0)
            enemyLayer = player.enemyLayer;
        gates = GetComponent<PlayerSkillUnlocks>();

        if (crossSlashImportedPrefab == null)
            crossSlashImportedPrefab = Resources.Load<GameObject>("BM_Vfx/CrossSlashSimple");
        if (crossSlashRarePrefab == null)
            crossSlashRarePrefab = Resources.Load<GameObject>("BM_Vfx/CrossSlash_Rare");
        if (crossSlashEpicPrefab == null)
            crossSlashEpicPrefab = Resources.Load<GameObject>("BM_Vfx/CrossSlash_Epic");
        if (crossSlashLegendaryPrefab == null)
            crossSlashLegendaryPrefab = Resources.Load<GameObject>("BM_Vfx/CrossSlash_Legendary");
    }

    /// 등급별 전용 이펙트. 없으면 일반 프리팹(CrossSlashSimple)으로 대체.
    GameObject TierVfxPrefab(SkillTier t, out float releaseAfter, out bool isTierSpecific)
    {
        GameObject prefab = null;
        releaseAfter = crossSlashVfxReleaseAfter;
        switch (t)
        {
            case SkillTier.Rare: prefab = crossSlashRarePrefab; releaseAfter = crossSlashRareVfxReleaseAfter; break;
            case SkillTier.Epic: prefab = crossSlashEpicPrefab; releaseAfter = crossSlashEpicVfxReleaseAfter; break;
            case SkillTier.Legendary: prefab = crossSlashLegendaryPrefab; releaseAfter = crossSlashLegendaryVfxReleaseAfter; break;
        }
        isTierSpecific = prefab != null;
        if (prefab == null)
        {
            prefab = crossSlashImportedPrefab;
            releaseAfter = crossSlashVfxReleaseAfter;
        }
        return prefab;
    }

    void EnsureGates() => gates ??= GetComponent<PlayerSkillUnlocks>();

    bool Unlocked() => gates != null && gates.crossSlashUnlocked;

    void Update()
    {
        if (!Unlocked()) return;
        if (!Input.GetKeyDown(skillKey)) return;
        TryCast();
    }

    static float TierReachMul(SkillTier t) => t switch
    {
        SkillTier.Common => 1f,
        SkillTier.Rare => 1.08f,
        SkillTier.Epic => 1.15f,
        SkillTier.Legendary => 1.28f,
        _ => 1f
    };

    static float TierDamageMul(SkillTier t) => t switch
    {
        SkillTier.Common => 1f,
        SkillTier.Rare => 1.08f,
        SkillTier.Epic => 1.18f,
        SkillTier.Legendary => 1.3f,
        _ => 1f
    };

    float FacingDirX()
    {
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null && sr.flipX) return -1f;
        return 1f;
    }

    float Reach()
    {
        EnsureGates();
        float tier = gates != null ? TierReachMul(gates.crossSlashTier) : 1f;
        int lvl = gates != null ? Mathf.Max(1, gates.crossSlashSkillLevel) : 1;
        return forwardReach * tier * (1f + 0.035f * (lvl - 1));
    }

    int EffectiveDamage()
    {
        EnsureGates();
        float tier = gates != null ? TierDamageMul(gates.crossSlashTier) : 1f;
        float gdm = gates != null ? SkillTierUtil.GlobalDamageMultiplier(gates.crossSlashTier) : 1f;
        int lvl = gates != null ? Mathf.Max(1, gates.crossSlashSkillLevel) : 1;
        float lv = 1f + 0.085f * (lvl - 1);
        return Mathf.Max(1, Mathf.RoundToInt(baseDamage * tier * lv * gdm));
    }

    public bool TryCast()
    {
        if (!Unlocked()) return false;
        if (player == null || !player.CanUseAction()) return false;
        if (SkillTestSession.SkillCooldownBlocks(lastCastTime, cooldown)) return false;
        if (!player.TrySpendStamina(player.EffectiveStaminaCost(staminaCost))) return false;

        lastCastTime = Time.time;
        float dirX = FacingDirX();
        Vector2 dir = new Vector2(dirX, 0f);
        Vector2 origin = (Vector2)transform.position + Vector2.up * 0.16f;
        float reach = Reach();
        int dmg = EffectiveDamage();

        var struck = new System.Collections.Generic.HashSet<GameObject>();

        Vector2 hCenter = origin + dir * (reach * 0.52f + 0.35f);
        CollectBoxDamages(struck, hCenter, new Vector2(reach, crossSlashWidthWorld() * 2f),
            Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg, dmg);

        if (damageAxisCount >= 2)
        {
            Vector2 vCenter = origin + Vector2.up * (verticalHalfHeight * 0.45f + 0.06f);
            CollectBoxDamages(struck, vCenter, new Vector2(crossHalfWidth * 2.2f, verticalReachWorld()),
                0f, dmg);
        }

        EnsureGates();
        SkillTier tier = gates != null ? gates.crossSlashTier : SkillTier.Common;
        GameObject vfxPrefab = TierVfxPrefab(tier, out float releaseAfter, out bool tierSpecific);
        SpawnImportedCrossSlashVfx(vfxPrefab, releaseAfter, dirX, reach);

        // 등급 전용 이펙트가 있으면 이펙트 자체로 등급을 표현하므로 겹쳐 띄우지 않음
        int extra = tierSpecific ? 0 : SkillTierUtil.BonusVfxSpawns(tier);
        for (int i = 0; i < extra; i++)
        {
            float jitter = (i - extra * 0.5f) * 0.14f;
            SpawnImportedCrossSlashVfx(vfxPrefab, releaseAfter, dirX, reach * (0.92f + 0.04f * i), jitter);
        }

        if (AudioManager.Instance != null) AudioManager.Instance.PlaySkillCrossSlash();
        TriggerCastAnim();
        return true;
    }

    void SpawnImportedCrossSlashVfx(GameObject prefab, float releaseAfter, float dirX, float reach, float lateralJitter = 0f)
    {
        if (prefab == null) return;

        Vector3 pos = transform.position + crossSlashVfxOffset +
                      new Vector3(Mathf.Sign(dirX) * (0.22f + lateralJitter), 0f, 0f);
        pos.z = 0f;
        Quaternion rot = dirX < 0f ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;

        GameObject fx = VfxPool.Spawn(prefab, pos, rot, releaseAfter);
        if (fx == null) return;

        float mul = Mathf.Clamp(crossSlashVfxScaleMin + reach * crossSlashVfxScalePerReach, crossSlashVfxScaleMin, crossSlashVfxScaleMax);
        fx.transform.localScale = Vector3.one * mul;

        ApplySortingOrder(fx, visualSortingOrder);
    }

    static void ApplySortingOrder(GameObject root, int baseOrder)
    {
        if (root == null) return;

        var sprites = root.GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < sprites.Length; i++)
        {
            if (sprites[i] != null)
                sprites[i].sortingOrder = baseOrder + i;
        }

        var renders = root.GetComponentsInChildren<ParticleSystemRenderer>(true);
        for (int i = 0; i < renders.Length; i++)
        {
            if (renders[i] != null)
                renders[i].sortingOrder = baseOrder + 2 + i;
        }
    }

    float crossSlashWidthWorld()
    {
        EnsureGates();
        int lvl = gates != null ? Mathf.Max(1, gates.crossSlashSkillLevel) : 1;
        return crossHalfWidth * (1f + 0.02f * (lvl - 1));
    }

    float verticalReachWorld()
    {
        EnsureGates();
        float tier = gates != null ? TierReachMul(gates.crossSlashTier) : 1f;
        int lvl = gates != null ? Mathf.Max(1, gates.crossSlashSkillLevel) : 1;
        return verticalHalfHeight * 2f * tier * (1f + 0.025f * (lvl - 1));
    }

    void CollectBoxDamages(
        System.Collections.Generic.HashSet<GameObject> struck,
        Vector2 center, Vector2 size, float angleDeg, int dmg)
    {
        int n = OverlapQuery2D.Box(center, size, angleDeg, enemyLayer, BoxOverlapScratch);
        for (int i = 0; i < n; i++)
        {
            Collider2D h = BoxOverlapScratch[i];
            if (h == null) continue;
            GameObject root = h.transform.root.gameObject;
            if (!struck.Add(root)) continue;
            if (EnemyDamageBridge.ApplyDamage(root, dmg, ComboTag.Rend, out bool wasBoss))
                player?.NotifyCombatHit(wasBoss);
        }
    }

    void TriggerCastAnim()
    {
        if (animator == null) return;
        foreach (AnimatorControllerParameter p in animator.parameters)
        {
            if (p.name == "isSkill" && p.type == AnimatorControllerParameterType.Trigger)
            {
                animator.SetTrigger("isSkill");
                return;
            }
            if (p.name == "isAttacking" && p.type == AnimatorControllerParameterType.Trigger)
            {
                animator.SetTrigger("isAttacking");
                return;
            }
        }
    }

    /// <summary>씬 뷰에서 Q 판정 박스 미리보기 (Physics2D.OverlapBox와 동일한 half-extents).</summary>
    public void DrawBalanceRangeGizmos(Color color)
    {
        EnsureGates();
        float dirX = FacingDirX();
        Vector2 dir = new Vector2(dirX, 0f);
        Vector2 origin = (Vector2)transform.position + Vector2.up * 0.16f;
        float reach = Reach();

        Vector2 hCenter = origin + dir * (reach * 0.52f + 0.35f);
        float hAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        SkillGizmo2D.DrawWireBox(hCenter, new Vector2(reach, crossSlashWidthWorld() * 2f), hAngle, color);

        if (damageAxisCount < 2) return;

        Vector2 vCenter = origin + Vector2.up * (verticalHalfHeight * 0.45f + 0.06f);
        Color vCol = Color.Lerp(color, Color.white, 0.35f);
        SkillGizmo2D.DrawWireBox(vCenter, new Vector2(crossHalfWidth * 2.2f, verticalReachWorld()), 0f, vCol);
    }
}
