using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// 전방으로 미끄러지며 넓은 원형 범위로 연속 베기 + 광역 이펙트 (E).
public class PlayerSlashDashSkill : MonoBehaviour
{
    static readonly Collider2D[] SweepOverlapScratch = new Collider2D[40];
    [Header("참조")]
    [InspectorName("플레이어")]
    public PlayerController player;
    [InspectorName("리지드바디")]
    public Rigidbody2D rb;
    [InspectorName("이펙트 기준점")]
    public Transform effectOrigin;

    [Header("입력")]
    [InspectorName("스킬 키")]
    public KeyCode skillKey = KeyCode.E;

    [Header("E 슬래시 대시")]
    [InspectorName("재사용 대기(초)")]
    public float cooldown = 6.5f;
    [InspectorName("스태미나 소모")]
    public float staminaCost = 42f;
    [InspectorName("슬라이드 지속(초)")]
    public float slideDuration = 0.38f;
    [InspectorName("슬라이드 속도")]
    public float slideSpeed = 12f;
    [Tooltip("전방 스윕 중심의 반경 — 넓은 베기")]
    [InspectorName("스윕 반경")]
    public float sweepRadius = 1.32f;
    [Tooltip("몸통 기준 전방으로 중심 이동")]
    [InspectorName("전방 중심 오프셋")]
    public float sweepForwardOffset = 0.48f;
    [InspectorName("스윕 높이 오프셋")]
    public float sweepHeightOffset = 0.1f;
    [InspectorName("데미지")]
    public int damage = 26;
    [InspectorName("적 레이어")]
    public LayerMask enemyLayer;

    [Header("이펙트(VFX)")]
    [InspectorName("시작 버스트 프리팹")]
    public GameObject startBurstPrefab;
    [Tooltip("슬라이드 궤적용 임포트 이펙트(비우면 궤적 VFX 없음).")]
    [InspectorName("슬라이드 궤적 프리팹")]
    public GameObject movingSlashTrailPrefab;
    [Min(0.1f)]
    [InspectorName("궤적 스케일")]
    public float movingSlashTrailScale = 1.15f;
    [InspectorName("VFX 풀 유지(초)")]
    public float vfxReleaseAfter = 2.4f;
    [InspectorName("VFX 정렬 순서")]
    public int vfxSortingOrder = 108;
    [Tooltip("몇 물리 프레임마다 궤적 이펙트를 한 번 더 낼지")]
    [InspectorName("광역 슬래시 이펙트 주기(N프레임)")]
    public int wideSlashEveryNFixedFrames = 2;
    [Tooltip("슬라이드 중 피해 판정 주기. 1=매 FixedUpdate, 2=한 프레임 걸러 한 번")]
    [Min(1)]
    [InspectorName("피해 판정 주기(N프레임)")]
    public int sweepDamageEveryNFixedFrames = 1;

    [Header("애니메이션")]
    [InspectorName("애니메이터")]
    public Animator animator;
    [InspectorName("스킬 트리거")]
    public string skillTrigger = "isSkill";
    [InspectorName("대체 트리거")]
    public string fallbackTrigger = "isAttacking";

    [Header("스킬 UI(선택)")]
    [InspectorName("스킬 게이지 이미지")]
    public Image skillGaugeFill;
    [InspectorName("스킬 쿨다운 텍스트")]
    public TMP_Text skillCooldownText;
    [InspectorName("준비됨 색")]
    public Color skillReadyColor = new Color(0.85f, 0.4f, 1f, 1f);
    [InspectorName("대기 중 색")]
    public Color skillNotReadyColor = new Color(0.45f, 0.32f, 0.55f, 0.92f);

    [Header("전설 등급 보정")]
    [Range(0f, 1f)]
    [InspectorName("전설 치명타 확률")]
    public float legendaryCritChance = 0.12f;
    [InspectorName("전설 치명타 배율")]
    public float legendaryCritMultiplier = 1.52f;

    float lastCastTime = -999f;
    int fixedFrameCounter;
    PlayerSkillUnlocks gates;

    int effDamage;
    float effRadius;
    float effSweepForward;
    bool doubleSweepMid;
    bool legendaryEndShock;

    bool bleedEnabled;
    int bleedPerTick;
    int bleedTickCount;
    float bleedIntervalSeconds;
    bool legendaryCritAllowed;

    public float CooldownRemaining => SkillTestSession.SkillCooldownRemainingDisplay(lastCastTime, cooldown);

    string SlashMetaLine()
    {
        EnsureGates();
        if (gates == null || !gates.slashDashUnlocked) return "";
        string m = $"{SkillTierUtil.ShortKo(gates.slashDashTier)}·Lv{gates.slashDashSkillLevel}";
        if (gates.slashDashSkillLevel >= 5) m += "·진화";
        return m;
    }

    void Awake()
    {
        if (player == null) player = GetComponent<PlayerController>();
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (animator == null) animator = GetComponent<Animator>();
        if (player != null && enemyLayer.value == 0)
            enemyLayer = player.enemyLayer;
        gates = GetComponent<PlayerSkillUnlocks>();
        ApplyProgressionFromUnlocks();
    }

    /// 해금·강화 수치 반영 (웨이브 보상 직후에도 호출).
    public void ApplyProgressionFromUnlocks()
    {
        EnsureGates();
        effDamage = damage;
        effRadius = sweepRadius;
        effSweepForward = sweepForwardOffset;
        doubleSweepMid = false;
        legendaryEndShock = false;
        bleedEnabled = false;
        bleedPerTick = 0;
        bleedTickCount = 0;
        legendaryCritAllowed = false;

        if (gates == null || !gates.slashDashUnlocked)
            return;

        int lvl = Mathf.Max(1, gates.slashDashSkillLevel);
        SkillTier t = gates.slashDashTier;

        float dmgTier = t switch
        {
            SkillTier.Rare => 1.12f,
            SkillTier.Narrative => 1.2f,
            SkillTier.Epic => 1.28f,
            SkillTier.Legendary => 1.45f,
            _ => 1f
        };
        float radTier = t switch
        {
            SkillTier.Rare => 1.12f,
            SkillTier.Narrative => 1.17f,
            SkillTier.Epic => 1.22f,
            SkillTier.Legendary => 1.35f,
            _ => 1f
        };

        float lvlMul = 1f + 0.08f * (lvl - 1);
        float evolutionMul = lvl >= 5 ? 1.1f : 1f;
        float radLvl = 1f + 0.02f * (lvl - 1);

        effDamage = Mathf.Max(1, Mathf.RoundToInt(damage * dmgTier * lvlMul * evolutionMul));
        effRadius = sweepRadius * radTier * radLvl;
        effSweepForward = sweepForwardOffset * (1f + 0.035f * SkillTierUtil.TierRank(t));
        doubleSweepMid = SkillTierUtil.TierAtLeast(t, SkillTier.Epic);
        legendaryEndShock = SkillTierUtil.TierAtLeast(t, SkillTier.Legendary);

        bleedEnabled = SkillTierUtil.TierAtLeast(t, SkillTier.Epic);
        if (bleedEnabled)
        {
            float fracPerTick = SkillTierUtil.TierAtLeast(t, SkillTier.Legendary) ? 0.1f : 0.065f;
            bleedPerTick = Mathf.Max(1, Mathf.RoundToInt(effDamage * fracPerTick));
            bleedTickCount = SkillTierUtil.TierAtLeast(t, SkillTier.Legendary) ? 6 : 5;
            bleedIntervalSeconds = SkillTierUtil.TierAtLeast(t, SkillTier.Legendary) ? 0.38f : 0.46f;
        }

        legendaryCritAllowed = SkillTierUtil.TierAtLeast(t, SkillTier.Legendary);
    }

    void EnsureGates()
    {
        if (gates == null) gates = GetComponent<PlayerSkillUnlocks>();
    }

    bool IsSlashDashUnlocked()
    {
        EnsureGates();
        return gates != null && gates.slashDashUnlocked;
    }

    void SetSkillUiVisible(bool visible)
    {
        if (skillGaugeFill != null) skillGaugeFill.gameObject.SetActive(visible);
        if (skillCooldownText != null) skillCooldownText.gameObject.SetActive(visible);
    }

    void Update()
    {
        bool unlocked = IsSlashDashUnlocked();
        SetSkillUiVisible(unlocked);
        if (!unlocked) return;

        UpdateSkillUI();

        if (!Input.GetKeyDown(skillKey)) return;
        TryCast();
    }

    void UpdateSkillUI()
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
            string meta = SlashMetaLine();
            string suf = string.IsNullOrEmpty(meta) ? "" : $"  |  {meta}";

            if (cooldownReady)
                skillCooldownText.text = (staminaReady ? "READY" : "NO STA") + suf;
            else
                skillCooldownText.text = remainingCd.ToString("0.0") + "s" + suf;
        }
    }

    public bool TryCast()
    {
        if (!IsSlashDashUnlocked()) return false;
        if (player == null || rb == null) return false;
        if (!player.CanUseAction()) return false;
        if (SkillTestSession.SkillCooldownBlocks(lastCastTime, cooldown)) return false;
        float effectiveStaminaCost = player.EffectiveStaminaCost(staminaCost);
        if (player.CurrentStamina < effectiveStaminaCost) return false;
        if (!player.TrySpendStamina(effectiveStaminaCost)) return false;

        lastCastTime = Time.time;
        float dir = ResolveFacingDir();
        StartCoroutine(SlashDashRoutine(dir));
        return true;
    }

    float ResolveFacingDir()
    {
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null && sr.flipX) return -1f;
        return 1f;
    }

    IEnumerator SlashDashRoutine(float dir)
    {
        EnsureGates();
        SkillTier tier = gates != null && gates.slashDashUnlocked ? gates.slashDashTier : SkillTier.Rare;
        float windup = SkillTierUtil.CastWindupSeconds(tier);
        if (windup > 0.001f)
            yield return new WaitForSeconds(windup);

        player.SetSkillDrivesRigidbodyMovement(true);
        fixedFrameCounter = 0;
        PlaySkillAnim();
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySkillSlashDash();

        Vector3 burstPos = effectOrigin != null ? effectOrigin.position : transform.position + Vector3.up * sweepHeightOffset;
        if (startBurstPrefab != null && !SkillFxTuning.SuppressAllSkillVfx)
        {
            GameObject fx = VfxPool.Spawn(startBurstPrefab, burstPos, Quaternion.identity, vfxReleaseAfter);
            if (fx != null)
            {
                foreach (Renderer r in fx.GetComponentsInChildren<Renderer>(true))
                    r.sortingOrder = vfxSortingOrder + 5;
            }
        }

        if (movingSlashTrailPrefab != null)
        {
            Vector3 p0 = transform.position + Vector3.up * sweepHeightOffset;
            SkillImportedVfxUtil.TrySpawnFacing(movingSlashTrailPrefab, p0, dir, vfxReleaseAfter * 0.45f,
                vfxSortingOrder + 4, movingSlashTrailScale * 1.12f);
        }

        var struckRoots = new HashSet<GameObject>();
        float elapsed = 0f;
        float dur = Mathf.Max(0.08f, slideDuration);

        bool didMidDouble = false;
        while (elapsed < dur)
        {
            rb.linearVelocity = new Vector2(dir * slideSpeed, rb.linearVelocity.y);
            if (fixedFrameCounter % Mathf.Max(1, sweepDamageEveryNFixedFrames) == 0)
                ApplySweep(struckRoots, dir);

            if (doubleSweepMid && !didMidDouble && elapsed >= dur * 0.48f)
            {
                didMidDouble = true;
                ApplySweep(new HashSet<GameObject>(), dir);
            }

            if (movingSlashTrailPrefab != null && fixedFrameCounter % Mathf.Max(1, wideSlashEveryNFixedFrames) == 0)
            {
                Vector3 vfxAt = transform.position + Vector3.up * sweepHeightOffset + Vector3.right * dir * 0.15f;
                SkillImportedVfxUtil.TrySpawnFacing(movingSlashTrailPrefab, vfxAt, dir, vfxReleaseAfter * 0.35f,
                    vfxSortingOrder, movingSlashTrailScale * 0.95f);
            }

            fixedFrameCounter++;
            elapsed += Time.fixedDeltaTime;
            yield return new WaitForFixedUpdate();
        }

        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        player.SetSkillDrivesRigidbodyMovement(false);

        if (legendaryEndShock)
            ApplyShockwaveRing(dir, struckRoots);
    }

    void ApplyShockwaveRing(float dir, HashSet<GameObject> alreadyStruck)
    {
        float r = effRadius * 2.15f;
        int shockDmg = Mathf.Max(1, Mathf.RoundToInt(effDamage * 0.72f));
        Vector2 origin = (Vector2)transform.position + new Vector2(dir * effSweepForward * 0.35f, sweepHeightOffset);
        int nh = OverlapQuery2D.Circle(origin, r, enemyLayer, SweepOverlapScratch);
        for (int i = 0; i < nh; i++)
        {
            Collider2D hit = SweepOverlapScratch[i];
            if (hit == null) continue;
            GameObject root = hit.transform.root.gameObject;
            if (alreadyStruck.Contains(root)) continue;
            DealSlashDamageToRoot(root, shockDmg, applyBleed: true);
        }
    }

    void ApplySweep(HashSet<GameObject> struckRoots, float dir)
    {
        Vector2 origin = (Vector2)transform.position + new Vector2(dir * effSweepForward, sweepHeightOffset);
        int nh = OverlapQuery2D.Circle(origin, effRadius, enemyLayer, SweepOverlapScratch);

        for (int i = 0; i < nh; i++)
        {
            Collider2D hit = SweepOverlapScratch[i];
            if (hit == null) continue;
            GameObject root = hit.transform.root.gameObject;
            if (!struckRoots.Add(root)) continue;

            DealSlashDamageToRoot(root, effDamage, applyBleed: true);
        }
    }

    void DealSlashDamageToRoot(GameObject root, int baseDamageAmount, bool applyBleed)
    {
        int d = baseDamageAmount;
        if (legendaryCritAllowed && legendaryCritChance > 0f && Random.value < legendaryCritChance)
            d = Mathf.Max(1, Mathf.RoundToInt(baseDamageAmount * legendaryCritMultiplier));

        if (EnemyDamageBridge.ApplyDamage(root, d, ComboTag.Shock, out bool wasBoss))
            player?.NotifyCombatHit(wasBoss);
        if (applyBleed && bleedEnabled)
            EnemyBleedDot.TryApply(root, bleedPerTick, bleedTickCount, bleedIntervalSeconds);
    }

    void PlaySkillAnim()
    {
        if (animator == null) return;
        if (HasTrigger(skillTrigger))
            animator.SetTrigger(skillTrigger);
        else if (HasTrigger(fallbackTrigger))
            animator.SetTrigger(fallbackTrigger);
    }

    bool HasTrigger(string name)
    {
        if (string.IsNullOrEmpty(name)) return false;
        foreach (var p in animator.parameters)
        {
            if (p.name == name && p.type == AnimatorControllerParameterType.Trigger)
                return true;
        }
        return false;
    }

    /// <summary>E 슬라이드 구간에 따른 스윕 원 미리보기.</summary>
    public void DrawBalanceRangeGizmos(Color color)
    {
        ApplyProgressionFromUnlocks();
        float dir = 1f;
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null && sr.flipX) dir = -1f;
        Vector2 basePos = (Vector2)transform.position;
        float dist = slideSpeed * slideDuration;
        for (int i = 0; i <= 4; i++)
        {
            float t = i / 4f;
            Vector2 o = basePos + new Vector2(dir * (effSweepForward + t * dist), sweepHeightOffset);
            float a = 0.28f + 0.72f * t;
            SkillGizmo2D.DrawWireCircle(o, effRadius, new Color(color.r, color.g, color.b, a));
        }
    }
}
