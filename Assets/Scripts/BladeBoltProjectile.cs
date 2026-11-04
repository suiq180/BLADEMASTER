using System.Collections.Generic;
using UnityEngine;

/// 플레이어 유도 검기 투사체 — 큰 타격 반경·관통(동일 목표 1히트).
[DisallowMultipleComponent]
public class BladeBoltProjectile : MonoBehaviour
{
    Vector2 direction = Vector2.right;
    LayerMask enemyLayer;
    float speed = 14f;
    float lifeLeft;
    float hitRadius = 1.1f;
    int damageAmount;
    int sortingOrder;

    readonly HashSet<GameObject> struck = new HashSet<GameObject>();
    static readonly Collider2D[] OverlapScratch = new Collider2D[40];

    float vfxAccumulator;
    public float TrailInterval { get; set; } = 0.068f;
    public float TrailVisualScale { get; set; } = 3.35f;

    /// <summary>파티클 트레일 + 리본(TrailRenderer). 끄면 스프라이트 검기만 남음.</summary>
    public bool UseEnergyVfx { get; set; }

    /// <summary>슬래시 이미지를 투사체에 붙여 덩어리처럼 직진 (PNG 권장).</summary>
    public bool UseTravelingSlashSprite { get; set; } = true;

    /// <summary>경로마다 <see cref="TrailStampPrefab"/> 스탬프.</summary>
    public bool EmitArcStampTrail { get; set; }

    public float TravelingSpriteScale { get; set; } = 1.35f;

    public Color TravelingSpriteTint { get; set; } = new Color(0.78f, 0.95f, 1f, 1f);

    /// <summary>BladeBoltVfxPreview 등 — 충돌·데미지 없이 궤적만 테스트.</summary>
    public bool SkipHitDetection { get; set; }

    /// <summary>소멸 시 임포트 이펙트(비우면 생략).</summary>
    public GameObject DissipateVfxPrefab { get; set; }

    /// <summary>궤적 스탬프용 임포트 이펙트.</summary>
    public GameObject TrailStampPrefab { get; set; }

    /// <summary>등급별 직진 검기 이펙트(NamuFX 슬래시 등). 있으면 스프라이트·에너지 꼬리 대신 이걸 투사체에 붙여 같이 날림.</summary>
    public GameObject TravelVfxPrefab { get; set; }

    public float TravelVfxScale { get; set; } = 0.7f;

    /// NamuFX 슬래시는 바닥(XZ)에 눕혀 제작됨 → 정면 2D 카메라에서 진행 방향으로 볼록한 ")" 초승달이 되도록 세움.
    static readonly Quaternion TravelVfxStandUp = Quaternion.Euler(0f, 0f, -90f) * Quaternion.Euler(90f, 0f, 0f);

    Sprite launchSlashSprite;
    GameObject travelVfx;

    SpriteRenderer travelSlashRenderer;
    Color travelSlashTintBase;
    bool dissipatePlayed;

    /// <param name="slashSprite">직진 스프라이트. null이면 Resources `BM_Vfx/BoltTravelSlash` 시도.</param>
    public void Launch(
        Vector2 dir,
        LayerMask enemies,
        float moveSpeed,
        float lifetimeSeconds,
        float overlapRadius,
        int damage,
        int bladeSortOrder,
        Sprite slashSprite = null)
    {
        direction = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right;
        enemyLayer = enemies;
        speed = Mathf.Max(0.5f, moveSpeed);
        lifeLeft = Mathf.Max(0.05f, lifetimeSeconds);
        hitRadius = Mathf.Max(0.2f, overlapRadius);
        damageAmount = Mathf.Max(1, damage);
        sortingOrder = bladeSortOrder;
        launchSlashSprite = slashSprite;
        struck.Clear();
        vfxAccumulator = TrailInterval;
        dissipatePlayed = false;
        travelSlashRenderer = null;

        if (SkillFxTuning.SuppressAllSkillVfx)
        {
            UseEnergyVfx = false;
            UseTravelingSlashSprite = false;
            EmitArcStampTrail = false;
            TravelVfxPrefab = null;
        }

        transform.right = new Vector3(direction.x, direction.y, 0f);

        if (TravelVfxPrefab != null)
        {
            UseEnergyVfx = false;
            UseTravelingSlashSprite = false;
            BuildTravelVfx(lifeLeft);
        }

        if (UseEnergyVfx)
        {
            BladeBoltEnergyVfx vfx = GetComponent<BladeBoltEnergyVfx>();
            if (vfx == null)
                vfx = gameObject.AddComponent<BladeBoltEnergyVfx>();
            vfx.Configure(sortingOrder, TrailVisualScale, direction);
        }

        if (UseTravelingSlashSprite)
            BuildTravelingSlashVisual();
        else if (!SkillFxTuning.SuppressAllSkillVfx)
            SpawnSlashVfxBurst();

        if (!EmitArcStampTrail || TrailStampPrefab == null)
            vfxAccumulator = float.PositiveInfinity;
    }

    static Sprite ResolveTravelSlashSprite(Sprite assigned)
    {
        if (assigned != null) return assigned;
        return Resources.Load<Sprite>("BM_Vfx/BoltTravelSlash");
    }

    void BuildTravelingSlashVisual()
    {
        Sprite sp = ResolveTravelSlashSprite(launchSlashSprite);
        if (sp == null) return;

        var vis = new GameObject("BoltSlashTravel");
        vis.transform.SetParent(transform, false);
        vis.transform.localPosition = new Vector3(0f, 0.06f, 0f);
        vis.transform.localRotation = Quaternion.Euler(0f, 0f, direction.x < 0f ? 2.5f : -2.5f);

        float sc = Mathf.Max(0.04f, TravelingSpriteScale) * SkillFxTuning.BoltTravelSpriteMul;
        vis.transform.localScale = new Vector3(sc, sc, 1f);

        var sr = vis.AddComponent<SpriteRenderer>();
        sr.sprite = sp;
        sr.color = TravelingSpriteTint;
        sr.sortingOrder = sortingOrder + 2;
        sr.flipX = direction.x < 0f;
        travelSlashRenderer = sr;
        travelSlashTintBase = TravelingSpriteTint;
    }

    /// <summary>이펙트 한 번 재생이 비행 시간과 맞도록 재생 속도를 늦춤(반복 재생하면 깜빡이듯 보여서).</summary>
    void BuildTravelVfx(float flightSeconds)
    {
        travelVfx = Instantiate(TravelVfxPrefab, transform);
        travelVfx.transform.localPosition = new Vector3(0f, 0.06f, 0f);
        travelVfx.transform.localRotation = TravelVfxStandUp;
        travelVfx.transform.localScale = Vector3.one * TravelVfxScale;

        var systems = travelVfx.GetComponentsInChildren<ParticleSystem>(true);
        float effectLength = 0f;
        foreach (var ps in systems)
        {
            var m = ps.main;
            effectLength = Mathf.Max(effectLength, m.duration + m.startDelay.constantMax + m.startLifetime.constantMax);
        }
        float simSpeed = effectLength > 0.01f ? Mathf.Clamp(effectLength / Mathf.Max(0.05f, flightSeconds), 0.5f, 1f) : 1f;
        foreach (var ps in systems)
        {
            var m = ps.main;
            m.simulationSpeed *= simSpeed;
        }

        SkillImportedVfxUtil.ApplySortingOrder(travelVfx, sortingOrder + 2);
    }

    /// <summary>투사체가 사라질 때 이펙트를 떼어내 남은 입자는 자연스럽게 사라지게 함.</summary>
    void DetachTravelVfx()
    {
        if (travelVfx == null) return;
        travelVfx.transform.SetParent(null, true);
        foreach (var ps in travelVfx.GetComponentsInChildren<ParticleSystem>(true))
            ps.Stop(false, ParticleSystemStopBehavior.StopEmitting);
        Destroy(travelVfx, 0.6f);
        travelVfx = null;
    }

    void SpawnSlashVfxBurst()
    {
        if (TrailStampPrefab == null) return;
        Vector3 p = transform.position + Vector3.up * 0.08f;
        float z = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        SkillImportedVfxUtil.TrySpawnWithSorting(TrailStampPrefab, p, Quaternion.Euler(0f, 0f, z), 0.18f, sortingOrder + 6);
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        transform.position += (Vector3)(direction * speed * dt);

        ApplyHits();

        if (travelSlashRenderer != null && lifeLeft > 0f && lifeLeft < 0.26f)
        {
            float u = Mathf.Clamp01(lifeLeft / 0.26f);
            Color c = travelSlashTintBase;
            c.a *= Mathf.Lerp(0.1f, 1f, u);
            travelSlashRenderer.color = c;
        }

        lifeLeft -= dt;
        if (lifeLeft <= 0f)
        {
            PlayBoltDissipate();
            Destroy(gameObject);
            return;
        }

        if (!EmitArcStampTrail || TrailStampPrefab == null)
            return;

        vfxAccumulator += dt;
        if (vfxAccumulator >= TrailInterval)
        {
            vfxAccumulator = 0f;
            float z = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            float sc = Mathf.Clamp(TrailVisualScale * 0.08f, 0.35f, 1.4f);
            GameObject go = SkillImportedVfxUtil.TrySpawnWithSorting(TrailStampPrefab,
                transform.position + Vector3.up * 0.1f, Quaternion.Euler(0f, 0f, z), 0.14f, sortingOrder);
            if (go != null)
                go.transform.localScale = Vector3.one * sc;
        }
    }

    void PlayBoltDissipate()
    {
        if (dissipatePlayed)
            return;
        dissipatePlayed = true;
        DetachTravelVfx();

        if (!SkillFxTuning.SuppressAllSkillVfx && DissipateVfxPrefab != null)
        {
            Vector3 p = transform.position + Vector3.up * 0.08f;
            SkillImportedVfxUtil.TrySpawnFacing(DissipateVfxPrefab, p, direction.x, 0.28f, sortingOrder + 4, 1f);
        }

        if (!SkipHitDetection && AudioManager.Instance != null)
            AudioManager.Instance.PlaySkillBladeBoltFade();
    }

    void OnDestroy()
    {
        // 씬 언로드 등으로 바로 파괴될 땐 자식 이펙트도 함께 파괴 중이라 떼어내지 않음
        travelVfx = null;
        PlayBoltDissipate();
    }

    void ApplyHits()
    {
        if (SkipHitDetection)
            return;

        Vector2 cen = (Vector2)transform.position + Vector2.up * 0.06f;
        int n = OverlapQuery2D.Circle(cen, hitRadius, enemyLayer, OverlapScratch);
        for (int i = 0; i < n; i++)
        {
            Collider2D h = OverlapScratch[i];
            if (h == null) continue;
            GameObject root = h.transform.root.gameObject;
            if (!struck.Add(root)) continue;
            if (EnemyDamageBridge.ApplyDamage(root, new DamageInfo(damageAmount, DamageSource.W), ComboTag.Pierce, out bool wasBoss))
                PlayerController.Instance?.NotifyCombatHit(wasBoss);
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.2f, 0.95f, 1f, 0.5f);
        Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.06f, hitRadius);
    }
}
