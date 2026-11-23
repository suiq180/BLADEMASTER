using UnityEngine;

/// <summary>GameScene 오프스크린(y≈36) 적 템플릿·엘리트 변형.</summary>
public static class CampaignSpawnTemplates
{
    const float TemplatePreserveMinY = 18f;

    static GameObject skeletonPrefab;
    static GameObject flyingEye;
    static GameObject goblin;
    static GameObject mushroom;
    static GameObject frogGrunt, frogGuardian, frogPotion;

    // 보완목록 PF-1: 정예 복제본은 접근할 때마다 새로 만들어 비활성 복제본이 쌓였음 → 종류별로 한 번만 만들고 재사용
    static readonly System.Collections.Generic.Dictionary<string, GameObject> eliteVariants = new();

    public static void ResetCache()
    {
        skeletonPrefab = null;
        flyingEye = null;
        goblin = null;
        mushroom = null;
        frogGrunt = frogGuardian = frogPotion = null;
        foreach (var v in eliteVariants.Values)
            if (v != null) Object.Destroy(v);
        eliteVariants.Clear();
    }

    // 2026-10-07: 전엔 씬 오프스크린(y≈36)에 놓인 "Skeleton" 오브젝트를 찾아 템플릿으로 썼음 —
    // 씬을 열 때마다 보이는 원본 몬스터가 불편하다는 피드백으로 Resources 프리팹으로 교체.
    public static GameObject Skeleton => skeletonPrefab ??= Resources.Load<GameObject>("Enemies/Skeleton");
    public static GameObject FlyingEye => flyingEye ??= FindOrCreateFlyingEye();
    public static GameObject Goblin => goblin ??= FindOrCreateGoblin();
    /// 버섯 괴물(보완목록 §4.1). EnemyDashAI + 들이받기, 수치는 EnemyBalanceId "Mushroom".
    public static GameObject Mushroom => mushroom ??= Resources.Load<GameObject>("Enemies/Mushroom");

    /// 개구리 부족(맵별 몬스터·보스 기획서 §5). 방패병 = EnemyAI + FrogShieldBlock, 창병 = EnemyAI(사거리 2.0),
    /// 투척병 = EnemyRangedAI(포물선 물약 + 독 장판 + 혀). 수치는 EnemyBalanceId "FrogGrunt"/"FrogGuardian"/"FrogPotion".
    public static GameObject FrogGrunt => frogGrunt ??= Resources.Load<GameObject>("Enemies/FrogGrunt");
    public static GameObject FrogGuardian => frogGuardian ??= Resources.Load<GameObject>("Enemies/FrogGuardian");
    public static GameObject FrogPotion => frogPotion ??= Resources.Load<GameObject>("Enemies/FrogPotion");
    public static GameObject EliteFrogGrunt => CachedElite("EliteFrogGrunt", FrogGrunt, new Color(1f, 0.86f, 0.42f), EliteMarker.Kind.Elite);
    public static GameObject EliteFrogGuardian => CachedElite("EliteFrogGuardian", FrogGuardian, new Color(1f, 0.86f, 0.42f), EliteMarker.Kind.Elite);
    public static GameObject EliteFrogPotion => CachedElite("EliteFrogPotion", FrogPotion, new Color(1f, 0.86f, 0.42f), EliteMarker.Kind.Elite);

    public static GameObject EliteSkeleton => CachedElite("EliteSkeleton", Skeleton, new Color(1f, 0.86f, 0.42f), EliteMarker.Kind.Elite);
    public static GameObject EliteFlyingEye => CachedElite("EliteFlyingEye", FlyingEye, new Color(1f, 0.86f, 0.42f), EliteMarker.Kind.Elite);
    public static GameObject EliteGoblin => CachedElite("EliteGoblin", Goblin, new Color(1f, 0.86f, 0.42f), EliteMarker.Kind.Elite);
    public static GameObject CrimsonGoblin => CachedElite("CrimsonGoblin", Goblin, new Color(1f, 0.35f, 0.35f), EliteMarker.Kind.Crimson);
    /// 독버섯 = 버섯의 정예(보라 틴트, 정예 규칙 §6.2). 사망 시 독 장판은 아직 없음(보완목록 "시간이 남을 때만").
    public static GameObject PoisonMushroom => CachedElite("PoisonMushroom", Mushroom, new Color(0.78f, 0.55f, 1f), EliteMarker.Kind.Elite);

    static GameObject CachedElite(string key, GameObject source, Color tint, EliteMarker.Kind kind)
    {
        // Unity 객체는 씬이 바뀌면 파괴되므로 == null(Unity 오버로드)로 확인 — ??=는 파괴된 객체를 못 거름
        if (eliteVariants.TryGetValue(key, out var cached) && cached != null)
            return cached;
        var created = CreateEliteVariant(source, tint, kind);
        if (created != null) eliteVariants[key] = created;
        return created;
    }

    static GameObject FindTemplate(string objectName)
    {
        EnemyAI[] enemies = Object.FindObjectsByType<EnemyAI>(FindObjectsInactive.Include);

        // exact name match
        for (int i = 0; i < enemies.Length; i++)
        {
            if (enemies[i] != null && enemies[i].gameObject.name == objectName)
                return DeactivateTemplate(enemies[i].gameObject);
        }

        // StartsWith fallback (e.g. "Skeleton 3" satisfies "Skeleton")
        for (int i = 0; i < enemies.Length; i++)
        {
            if (enemies[i] != null && enemies[i].gameObject.name.StartsWith(objectName))
                return DeactivateTemplate(enemies[i].gameObject);
        }

        return null;
    }

    // Deactivate so physics doesn't move the template and ClearFieldEnemies can't destroy it.
    // SpawnMonster already handles inactive prefabs with SetActive(true) on the clone.
    static GameObject DeactivateTemplate(GameObject go)
    {
        if (go != null && go.activeSelf)
        {
            // freeze rigidbody before deactivating so it stays at its current position
            Rigidbody2D rb = go.GetComponent<Rigidbody2D>();
            if (rb != null) rb.linearVelocity = Vector2.zero;
            go.SetActive(false);
        }
        return go;
    }

    static GameObject FindOrCreateFlyingEye()
    {
        GameObject existing = FindTemplate("FlyingEye");
        if (existing != null)
            return existing;

        var go = new GameObject("FlyingEye");
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        go.layer = enemyLayer >= 0 ? enemyLayer : 6;
        go.tag = "Enemy";
        go.transform.position = new Vector3(-35f, 38f, 0f);
        go.transform.localScale = new Vector3(3.8f, 3.8f, 1f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 10;

        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;

        go.AddComponent<CircleCollider2D>();

        // 2026-09-30 버그수정: Animator를 안 붙이면 EnemyFlyingEyeAI.Awake()가 참조할 애니메이터가
        // 없어서 스프라이트가 영원히 비어있는 채로(투명) 스폰됨 — Goblin 폴백(FindOrCreateGoblin)과
        // 동일하게 Animator + BM_FlyingEye 컨트롤러를 직접 붙여줌.
        var anim = go.AddComponent<Animator>();
        RuntimeAnimatorController ctrl = Resources.Load<RuntimeAnimatorController>("BM/BM_FlyingEye");
        if (ctrl != null)
            anim.runtimeAnimatorController = ctrl;

        go.AddComponent<EnemyFlyingEyeAI>();
        go.SetActive(false);
        return go;
    }

    static GameObject FindOrCreateGoblin()
    {
        GameObject existing = GameObject.Find("Goblin");
        if (existing == null)
        {
            // also check inactive
            EnemyDashAI[] dashAIs = Object.FindObjectsByType<EnemyDashAI>(FindObjectsInactive.Include);
            for (int i = 0; i < dashAIs.Length; i++)
                if (dashAIs[i] != null && dashAIs[i].gameObject.name == "Goblin") { existing = dashAIs[i].gameObject; break; }
        }
        if (existing != null)
            return DeactivateTemplate(existing);

        GameObject sk = Skeleton;
        if (sk == null)
            return null;

        var go = Object.Instantiate(sk, new Vector3(-32f, 38f, 0f), Quaternion.identity);
        go.name = "Goblin";
        go.tag = "Enemy";
        go.SetActive(false);

        if (go.TryGetComponent<EnemyAI>(out var groundAi))
            Object.Destroy(groundAi);

        EnemyDashAI dash = go.GetComponent<EnemyDashAI>();
        if (dash == null)
            dash = go.AddComponent<EnemyDashAI>();
        dash.maxHealth = 60;
        dash.contactDamage = 14;
        dash.moveSpeed = 2.5f;
        dash.attackRange = 1.1f;
        dash.meleeAttackCooldown = 1.05f;

        go.transform.localScale = new Vector3(2.6f, 2.6f, 1f);

        if (go.TryGetComponent<SpriteRenderer>(out var sr))
            sr.color = Color.white;

        if (go.TryGetComponent<Animator>(out var anim))
        {
            RuntimeAnimatorController ctrl = Resources.Load<RuntimeAnimatorController>("BM/BM_Goblin");
            if (ctrl != null)
                anim.runtimeAnimatorController = ctrl;
        }

        return go;
    }

    /// 정예 복제본은 색·크기·EliteMarker만 정한다. 체력·공격·DEF·XP 배율은 스폰 때
    /// CombatBalance.ApplyToSpawnedEnemy가 EliteMarker를 보고 한 번만 적용(기획서 §6.2, B-2).
    static GameObject CreateEliteVariant(GameObject source, Color tint, EliteMarker.Kind kind)
    {
        if (source == null)
            return null;

        var clone = Object.Instantiate(source, source.transform.position, Quaternion.identity);
        clone.name = source.name + "_EliteRuntime";
        clone.SetActive(false);

        if (clone.TryGetComponent<SpriteRenderer>(out var sr))
            sr.color = tint;

        // 체력바 테두리 구분용(금색 정예 / 빨간 크림슨)
        var marker = clone.GetComponent<EliteMarker>() ?? clone.AddComponent<EliteMarker>();
        marker.kind = kind;

        var cfg = CombatBalanceConfig.Active;
        float scaleMul = kind == EliteMarker.Kind.Crimson ? cfg.crimson.scaleMult : cfg.elite.scaleMult;
        clone.transform.localScale = source.transform.localScale * scaleMul;
        return clone;
    }

    public static bool IsOffscreenTemplate(Transform t) =>
        t != null && t.position.y >= TemplatePreserveMinY;
}
