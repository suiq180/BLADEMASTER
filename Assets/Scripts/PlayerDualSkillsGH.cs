using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

/// R 키 — 검기난무. 등급·레벨은 <see cref="PlayerSkillUnlocks.bladeStormTier"/> / <see cref="PlayerSkillUnlocks.bladeStormSkillLevel"/>.
public class PlayerDualSkillsGH : MonoBehaviour
{
    [Header("입력")]
    [FormerlySerializedAs("skillHKey")]
    [InspectorName("R 검기난무 키")]
    public KeyCode stormSkillKey = KeyCode.R;

    [Header("스킬 판정 위치")]
    [InspectorName("스킬 이펙트·판정 기준점")]
    public Transform skillPoint;

    [Header("R — 검기난무")]
    [FormerlySerializedAs("swordStormEffectPrefab")]
    [Tooltip("검기난무 VFX. 비우면 Resources `BM_Vfx/SlashAoeGStorm`을 시도합니다.")]
    [InspectorName("검기난무 이펙트 프리팹")]
    public GameObject bladeStormEffectPrefab;
    [FormerlySerializedAs("gCooldown")]
    [InspectorName("재사용 대기(초)")]
    public float stormCooldown = 3.2f;
    [FormerlySerializedAs("gRange")]
    [InspectorName("판정 반경")]
    public float stormRange = 2.4f;
    [FormerlySerializedAs("gDamage")]
    [InspectorName("데미지(타수 분배 전 총합)")]
    public int stormDamage = 30;

    [Tooltip("연출·이동 잠금 최소 시간(초). 타격 간격은 SWORD 슬라이스 길이에 맞춤.")]
    [Min(0.5f)]
    [InspectorName("연출 총 시간(초)")]
    public float stormPresentationTotalDuration = 2.75f;

    [Range(1, 12)]
    [Tooltip("타격 횟수(밸런스 시트에서 덮어씀).")]
    [InspectorName("타격 횟수")]
    public int stormDamageTickCount = 5;

    [Min(0.15f)]
    [InspectorName("타격 VFX 풀 유지(초)")]
    public float stormHitVfxPoolRelease = 0.65f;

    [Tooltip("플레이어 스프라이트(기본 10)보다 크게 — 검기난무가 캐릭터 앞에 그려집니다.")]
    [InspectorName("검기난무 VFX 정렬 순서")]
    public int stormVfxSortingOrder = 120;

    [Range(0.5f, 0.99f)]
    [Tooltip("공격 트리거 후 클립이 이 비율까지 진행된 뒤 애니 속도 0으로 고정.")]
    [InspectorName("포즈 정지 타이밍(0~1)")]
    public float stormAttackPoseFreezeNormalized = 0.88f;

    [Header("대상")]
    [InspectorName("적 레이어")]
    public LayerMask enemyLayer;

    [Header("애니메이션")]
    [InspectorName("애니메이터")]
    public Animator animator;
    [FormerlySerializedAs("gTrigger")]
    [InspectorName("검기난무 트리거 이름")]
    public string stormTrigger = "isAttacking";

    [FormerlySerializedAs("lastHTime")]
    float lastStormCastTime = -999f;

    Coroutine stormRoutine;

    float stormSavedAnimatorSpeed = 1f;
    bool stormAnimatorSpeedFrozen;

    public float StormCooldownRemaining => SkillTestSession.SkillCooldownRemainingDisplay(lastStormCastTime, stormCooldown);

    PlayerSkillUnlocks gates;

    const string DefaultBladeStormResourcesPath = "BM_Vfx/SlashAoeGStorm";

    static readonly Collider2D[] DualOverlapScratch = new Collider2D[48];

    void Awake()
    {
        if (animator == null)
            animator = GetComponent<Animator>();
        gates = GetComponent<PlayerSkillUnlocks>();
        if (bladeStormEffectPrefab == null)
            bladeStormEffectPrefab = Resources.Load<GameObject>(DefaultBladeStormResourcesPath);
        EnsureEnemyLayerFromPlayer();
    }

    void EnsureEnemyLayerFromPlayer()
    {
        if (enemyLayer.value != 0) return;
        PlayerController pc = GetComponent<PlayerController>();
        if (pc != null)
            enemyLayer = pc.enemyLayer;
    }

    void OnDisable()
    {
        if (stormRoutine != null)
        {
            StopCoroutine(stormRoutine);
            stormRoutine = null;
        }
        RestoreStormPresentation();
    }

    void EnsureGates() => gates ??= GetComponent<PlayerSkillUnlocks>();

    void Update()
    {
        EnsureGates();
        if (gates != null && !gates.bladeStormUnlocked) return;

        if (Input.GetKeyDown(stormSkillKey))
            TryCastStormSkill();
    }

    public bool TryCastStormSkill()
    {
        EnsureGates();
        if (gates != null && !gates.bladeStormUnlocked) return false;
        if (SkillTestSession.SkillCooldownBlocks(lastStormCastTime, stormCooldown)) return false;
        if (stormRoutine != null) return false;

        lastStormCastTime = Time.time;
        stormRoutine = StartCoroutine(CoStormCast());
        return true;
    }

    int EffectiveStormDamage()
    {
        EnsureGates();
        if (gates == null || !gates.bladeStormUnlocked) return stormDamage;
        int lvl = Mathf.Max(1, gates.bladeStormSkillLevel);
        float gm = SkillTierUtil.GlobalDamageMultiplier(gates.bladeStormTier);
        return Mathf.Max(1, Mathf.RoundToInt(stormDamage * (1f + 0.1f * (lvl - 1)) * gm));
    }

    IEnumerator CoStormCast()
    {
        float castStart = Time.time;
        var playerController = GetComponent<PlayerController>();

        try
        {
            EnsureEnemyLayerFromPlayer();
            EnsureGates();
            SkillTier t = gates != null ? gates.bladeStormTier : SkillTier.Legendary;
            float windup = SkillTierUtil.CastWindupSeconds(t);

            if (playerController != null)
                playerController.SetBladeStormPresentationLock(true);

            if (windup > 0.001f)
                yield return new WaitForSeconds(windup);

            TriggerStormAnimator();

            float reachWait = playerController != null
                ? playerController.BladeStormAttackToFreezeWaitSeconds(stormAttackPoseFreezeNormalized)
                : 0.25f;
            yield return new WaitForSeconds(reachWait);

            EnsureEnemyLayerFromPlayer();
            Vector2 stormOverlapOrigin = skillPoint != null ? (Vector2)skillPoint.position : (Vector2)transform.position;

            if (animator != null)
            {
                stormSavedAnimatorSpeed = animator.speed;
                animator.speed = 0f;
                stormAnimatorSpeedFrozen = true;
            }

            int ticks = Mathf.Clamp(stormDamageTickCount, 1, 12);
            bool sliceAudio = AudioManager.Instance != null && AudioManager.Instance.HasBladeStormSliceClip();

            float minPresentationEnd = castStart + Mathf.Max(0.5f, stormPresentationTotalDuration);
            float presentationEnd;
            float uniformStep = 0f;

            if (sliceAudio)
            {
                float burstDur = AudioManager.Instance.GetBladeStormTotalBurstDurationSeconds(ticks);
                presentationEnd = Mathf.Max(minPresentationEnd, Time.time + burstDur + 0.12f);
            }
            else
            {
                presentationEnd = minPresentationEnd;
                float span = presentationEnd - Time.time;
                if (span < ticks * 0.02f)
                {
                    presentationEnd = Time.time + ticks * 0.02f;
                    span = presentationEnd - Time.time;
                }

                uniformStep = span / ticks;
            }

            int totalStorm = EffectiveStormDamage();
            int basePer = totalStorm / ticks;
            int extraOne = totalStorm % ticks;

            for (int k = 0; k < ticks; k++)
            {
                if (k > 0)
                {
                    float wait = sliceAudio
                        ? AudioManager.Instance.GetBladeStormSliceDurationSeconds(k - 1, ticks)
                        : uniformStep;
                    yield return new WaitForSeconds(wait);
                }

                if (sliceAudio)
                    AudioManager.Instance.PlayBladeStormSlice(k, ticks);
                else if (k == 0 && AudioManager.Instance != null)
                    AudioManager.Instance.PlaySkillDualBladeStorm();

                int dmg = Mathf.Max(1, basePer + (k < extraOne ? 1 : 0));
                float rMul = 1f + 0.02f * k;
                Vector2 rnd = Random.insideUnitCircle * (0.06f + 0.02f * k);
                ApplyDamageAt(stormRange * rMul, dmg, stormOverlapOrigin);
                SpawnStormEffect(new Vector3(rnd.x, rnd.y, 0f), stormHitVfxPoolRelease);
            }

            while (Time.time < presentationEnd)
                yield return null;
        }
        finally
        {
            RestoreStormPresentation();
            stormRoutine = null;
        }
    }

    void RestoreStormPresentation()
    {
        if (stormAnimatorSpeedFrozen && animator != null)
        {
            animator.speed = stormSavedAnimatorSpeed;
            stormAnimatorSpeedFrozen = false;
        }

        var pc = GetComponent<PlayerController>();
        if (pc != null)
            pc.SetBladeStormPresentationLock(false);
    }

    void SpawnStormEffect(Vector3 posOffset, float poolReleaseSeconds)
    {
        if (SkillFxTuning.SuppressAllSkillVfx) return;
        if (bladeStormEffectPrefab == null) return;
        Transform point = skillPoint != null ? skillPoint : transform;
        SkillImportedVfxUtil.TrySpawnWithSorting(
            bladeStormEffectPrefab,
            point.position + posOffset,
            Quaternion.identity,
            poolReleaseSeconds,
            stormVfxSortingOrder);
    }

    void ApplyDamageAt(float range, int damage, Vector2 center)
    {
        EnsureEnemyLayerFromPlayer();
        float r = Mathf.Max(0.05f, range);
        int n = OverlapQuery2D.Circle(center, r, enemyLayer, DualOverlapScratch);
        var dealt = new HashSet<Object>();

        for (int i = 0; i < n; i++)
        {
            Collider2D col = DualOverlapScratch[i];
            if (col == null) continue;

            EnemyAI enemy = col.GetComponentInParent<EnemyAI>();
            if (enemy != null)
            {
                if (!dealt.Add(enemy)) continue;
                enemy.TakeDamage(damage);
                PlayerController.Instance?.NotifyCombatHit(false);
                continue;
            }

            EnemyDashAI dashEnemy = col.GetComponentInParent<EnemyDashAI>();
            if (dashEnemy != null)
            {
                if (!dealt.Add(dashEnemy)) continue;
                dashEnemy.TakeDamage(damage);
                PlayerController.Instance?.NotifyCombatHit(false);
                continue;
            }

            EnemyRangedAI rangedEnemy = col.GetComponentInParent<EnemyRangedAI>();
            if (rangedEnemy != null)
            {
                if (!dealt.Add(rangedEnemy)) continue;
                rangedEnemy.TakeDamage(damage);
                PlayerController.Instance?.NotifyCombatHit(false);
                continue;
            }

            EnemyFlyingEyeAI flyingEyeEnemy = col.GetComponentInParent<EnemyFlyingEyeAI>();
            if (flyingEyeEnemy != null)
            {
                if (!dealt.Add(flyingEyeEnemy)) continue;
                flyingEyeEnemy.TakeDamage(damage);
                PlayerController.Instance?.NotifyCombatHit(false);
                continue;
            }

            BringerOfDeathBossAI bringer = col.GetComponentInParent<BringerOfDeathBossAI>();
            if (bringer != null)
            {
                if (!dealt.Add(bringer)) continue;
                bringer.TakeDamage(damage);
                PlayerController.Instance?.NotifyCombatHit(true);
                continue;
            }

            BossAI boss = col.GetComponentInParent<BossAI>();
            if (boss != null)
            {
                if (!dealt.Add(boss)) continue;
                boss.TakeDamage(damage);
                PlayerController.Instance?.NotifyCombatHit(true);
            }
        }
    }

    bool HasTrigger(string name)
    {
        if (string.IsNullOrEmpty(name) || animator == null) return false;
        foreach (AnimatorControllerParameter p in animator.parameters)
        {
            if (p.name == name && p.type == AnimatorControllerParameterType.Trigger)
                return true;
        }
        return false;
    }

    void TriggerStormAnimator()
    {
        if (animator == null) return;
        if (HasTrigger(stormTrigger))
            animator.SetTrigger(stormTrigger);
        else if (HasTrigger("isAttacking"))
            animator.SetTrigger("isAttacking");
    }

    /// <summary>R 검기난무 원 범위 미리보기.</summary>
    public void DrawBalanceRangeGizmos(Color stormColor)
    {
        Transform point = skillPoint != null ? skillPoint : transform;
        Vector2 c = point.position;
        SkillGizmo2D.DrawWireCircle(c, stormRange, stormColor);
    }
}
