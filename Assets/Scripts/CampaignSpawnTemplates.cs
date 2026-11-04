using UnityEngine;

/// <summary>GameScene 오프스크린(y≈36) 적 템플릿·엘리트 변형.</summary>
public static class CampaignSpawnTemplates
{
    const float TemplatePreserveMinY = 18f;

    static GameObject skeletonPrefab;
    static GameObject flyingEye;
    static GameObject goblin;

    public static void ResetCache()
    {
        skeletonPrefab = null;
        flyingEye = null;
        goblin = null;
    }

    // 2026-10-07: 전엔 씬 오프스크린(y≈36)에 놓인 "Skeleton" 오브젝트를 찾아 템플릿으로 썼음 —
    // 씬을 열 때마다 보이는 원본 몬스터가 불편하다는 피드백으로 Resources 프리팹으로 교체.
    public static GameObject Skeleton => skeletonPrefab ??= Resources.Load<GameObject>("Enemies/Skeleton");
    public static GameObject FlyingEye => flyingEye ??= FindOrCreateFlyingEye();
    public static GameObject Goblin => goblin ??= FindOrCreateGoblin();

    public static GameObject EliteSkeleton => CreateEliteVariant(Skeleton, new Color(1f, 0.86f, 0.42f), 1.35f, 1.15f);
    public static GameObject EliteFlyingEye => CreateEliteVariant(FlyingEye, new Color(1f, 0.86f, 0.42f), 1.3f, 1.1f);
    public static GameObject EliteGoblin => CreateEliteVariant(Goblin, new Color(1f, 0.86f, 0.42f), 1.35f, 1.12f);
    public static GameObject CrimsonGoblin => CreateEliteVariant(Goblin, new Color(1f, 0.35f, 0.35f), 1.5f, 1.2f);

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

    static GameObject CreateEliteVariant(GameObject source, Color tint, float hpMul, float scaleMul)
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
        marker.kind = tint.g < 0.5f ? EliteMarker.Kind.Crimson : EliteMarker.Kind.Elite;

        if (clone.TryGetComponent<EnemyAI>(out var ground))
        {
            ground.maxHealth = Mathf.Max(1, Mathf.RoundToInt(ground.maxHealth * hpMul));
            ground.attackDamage = Mathf.Max(1, Mathf.RoundToInt(ground.attackDamage * 1.1f));
        }

        if (clone.TryGetComponent<EnemyFlyingEyeAI>(out var eye))
            eye.maxHealth = Mathf.Max(1, Mathf.RoundToInt(eye.maxHealth * hpMul));

        if (clone.TryGetComponent<EnemyDashAI>(out var dash))
        {
            dash.maxHealth = Mathf.Max(1, Mathf.RoundToInt(dash.maxHealth * hpMul));
            dash.contactDamage = Mathf.Max(1, Mathf.RoundToInt(dash.contactDamage * 1.15f));
        }

        clone.transform.localScale = source.transform.localScale * scaleMul;
        return clone;
    }

    public static bool IsOffscreenTemplate(Transform t) =>
        t != null && t.position.y >= TemplatePreserveMinY;
}
