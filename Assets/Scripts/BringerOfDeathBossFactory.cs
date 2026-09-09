using UnityEngine;

/// <summary>Bringer Of Death 보스 프리팹(런타임 템플릿) 생성.</summary>
public static class BringerOfDeathBossFactory
{
    const string TemplateName = "BringerOfDeathBoss";

    public static GameObject CreateTemplate(Vector3 position, float moveSpeedMultiplier)
    {
        GameObject existing = GameObject.Find(TemplateName);
        if (existing != null && existing.GetComponent<BringerOfDeathBossAI>() != null)
            return existing;

        RuntimeAnimatorController controller = BringerOfDeathBossUtil.LoadAnimatorController();
        Sprite idleSprite = BringerOfDeathBossUtil.LoadIdleSprite();
        if (controller == null)
        {
            Debug.LogWarning("[BringerOfDeathBossFactory] Animator controller not found.");
            return null;
        }

        var go = new GameObject(TemplateName);
        go.tag = "Enemy";
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        if (enemyLayer >= 0)
            go.layer = enemyLayer;

        go.transform.position = position;
        go.transform.localScale = Vector3.one * 2.6f;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = idleSprite;
        sr.sortingOrder = 4;

        var anim = go.AddComponent<Animator>();
        anim.runtimeAnimatorController = controller;

        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 3f;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.9f, 1.35f);
        col.offset = new Vector2(0f, 0.65f);

        var attackPoint = new GameObject("AttackPoint").transform;
        attackPoint.SetParent(go.transform, false);
        attackPoint.localPosition = new Vector3(1.1f, 0.5f, 0f);

        var boss = go.AddComponent<BringerOfDeathBossAI>();
        boss.attackPoint = attackPoint;
        boss.moveSpeed = 2.35f * Mathf.Max(0.5f, moveSpeedMultiplier);
        boss.maxHealth = 1850;
        boss.meleeDamage = 30;
        boss.castAoeDamage = 26;
        boss.spellBoltDamage = 17;

        go.SetActive(false);
        return go;
    }

    public static void ApplyGroundPhysics(GameObject go)
    {
        if (go == null)
            return;

        if (!go.TryGetComponent<Rigidbody2D>(out Rigidbody2D rb))
            rb = go.AddComponent<Rigidbody2D>();

        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation | RigidbodyConstraints2D.FreezePositionY;
    }

    public static void ApplyBodyCollider(GameObject go)
    {
        if (go == null)
            return;

        foreach (Collider2D col in go.GetComponents<Collider2D>())
        {
            if (col != null)
                col.isTrigger = true;
        }
    }
}
