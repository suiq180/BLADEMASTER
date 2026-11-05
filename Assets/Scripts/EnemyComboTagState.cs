using System.Collections.Generic;
using UnityEngine;

/// Q/W/E/R 낙인 상태. EnemyBleedDot과 동일한 패턴 — 적 루트에 동적으로 붙는다.
/// 다른 계열 낙인이 덮어 적중하면 반응(추가 피해)이 터지고 낙인은 소모된다.
[DisallowMultipleComponent]
public class EnemyComboTagState : MonoBehaviour
{
    static readonly Collider2D[] SplashScratch = new Collider2D[24];

    const float TintBlend = 0.32f;
    const float TintPulseAmplitude = 0.12f;
    const float TintPulseHz = 2.2f;
    const float ReactionFlashDuration = 0.12f;

    ComboTag activeTag = ComboTag.None;
    float tagExpireTime;
    int lastTagDamage;

    SpriteRenderer[] renderers;
    Color[] baseColors;
    Collider2D deathGuardCollider;
    bool renderersReady;
    bool reactionFlashActive;

    public static void OnSkillHit(GameObject enemyRoot, ComboTag incomingTag, int incomingDamage, bool wasBoss)
    {
        if (enemyRoot == null || incomingTag == ComboTag.None || incomingDamage <= 0) return;

        EnemyComboTagState state = enemyRoot.GetComponent<EnemyComboTagState>();
        if (state == null) state = enemyRoot.AddComponent<EnemyComboTagState>();
        state.Handle(incomingTag, incomingDamage, wasBoss);
    }

    void EnsureRenderersCached()
    {
        if (renderersReady) return;
        renderersReady = true;

        renderers = GetComponentsInChildren<SpriteRenderer>(true);
        if (renderers == null || renderers.Length == 0) return;

        baseColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
            if (renderers[i] != null) baseColors[i] = renderers[i].color;

        deathGuardCollider = GetComponent<Collider2D>();
    }

    /// 죽어서 콜라이더가 꺼진 대상은 더 이상 틴트를 갱신하지 않는다(기존 사망 연출의 색 리셋과 충돌 방지).
    bool IsAliveForTint()
    {
        EnsureRenderersCached();
        if (renderers == null || renderers.Length == 0) return false;
        if (deathGuardCollider != null && !deathGuardCollider.enabled) return false;
        return true;
    }

    void Update()
    {
        if (activeTag == ComboTag.None) return;

        if (!IsAliveForTint())
        {
            activeTag = ComboTag.None;
            return;
        }

        if (Time.time >= tagExpireTime)
        {
            ClearTint();
            activeTag = ComboTag.None;
            return;
        }

        if (reactionFlashActive) return;
        ApplyPulsingTint(ComboTagTable.TagColor(activeTag));
    }

    void ApplyPulsingTint(Color tagColor)
    {
        float pulse = 1f + TintPulseAmplitude * Mathf.Sin(Time.time * TintPulseHz * Mathf.PI * 2f);
        float blend = Mathf.Clamp01(TintBlend * pulse);

        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;
            renderers[i].color = Color.Lerp(baseColors[i], tagColor, blend);
        }
    }

    void ClearTint()
    {
        if (renderers == null || baseColors == null) return;
        for (int i = 0; i < renderers.Length; i++)
            if (renderers[i] != null) renderers[i].color = baseColors[i];
    }

    void Handle(ComboTag incomingTag, int incomingDamage, bool wasBoss)
    {
        bool hasActive = activeTag != ComboTag.None && Time.time < tagExpireTime;

        if (!hasActive || activeTag == incomingTag)
        {
            activeTag = incomingTag;
            lastTagDamage = incomingDamage;
            tagExpireTime = Time.time + ComboTagTable.TagDuration(incomingTag);
            return;
        }

        if (ComboTagTable.TryGet(activeTag, incomingTag, out ComboReaction reaction))
            ExecuteReaction(reaction, incomingDamage, wasBoss);

        activeTag = ComboTag.None;
        ClearTint();
    }

    void ExecuteReaction(ComboReaction reaction, int incomingDamage, bool wasBoss)
    {
        int avgDmg = Mathf.RoundToInt((lastTagDamage + incomingDamage) * 0.5f);
        int bonus = Mathf.Max(1, Mathf.RoundToInt(avgDmg * reaction.DamageMultiplier));

        switch (reaction.Archetype)
        {
            case ComboArchetype.Execute:
                EnemyDamageBridge.ApplyDamage(gameObject, new DamageInfo(bonus, DamageSource.Reaction), out _);
                break;
            case ComboArchetype.Burst:
                EnemyDamageBridge.ApplyDamage(gameObject, new DamageInfo(bonus, DamageSource.Reaction), out _);
                SplashDamage(Mathf.Max(1, Mathf.RoundToInt(bonus * 0.5f)), reaction.Radius, int.MaxValue);
                break;
            case ComboArchetype.Chain:
                SplashDamage(bonus, reaction.Radius, reaction.ChainTargets);
                break;
        }

        // 2026-10-07 버그수정(코드 리뷰): 여기서 NotifyCombatHit을 또 부르면, 이 반응을 유발한
        // 스킬의 호출부(ApplyDamage가 true를 반환한 뒤)가 이미 같은 wasBoss로 호출하는 것과
        // 같은 프레임에 두 번 겹쳐서 히트스탑/카메라 셰이크가 불필요하게 재시작됨. 호출부가
        // 이미 처리하므로 여기서는 제거.
        if (IsAliveForTint())
        {
            StartCoroutine(ReactionFlashRoutine());
            ComboReactionPopup.Spawn(transform.position + Vector3.up * 1.1f, reaction.DisplayName, Color.white);
        }
    }

    System.Collections.IEnumerator ReactionFlashRoutine()
    {
        reactionFlashActive = true;
        for (int i = 0; i < renderers.Length; i++)
            if (renderers[i] != null) renderers[i].color = Color.white;

        yield return new WaitForSeconds(ReactionFlashDuration);

        reactionFlashActive = false;
        ClearTint();
    }

    void OnDisable() => ClearTint();

    /// 자기 자신은 제외하고 주변 적에게 dmg를 뿌린다. Execute/Chain 공용.
    void SplashDamage(int dmg, float radius, int maxTargets)
    {
        if (dmg <= 0 || radius <= 0f) return;
        PlayerController pc = PlayerController.Instance;
        if (pc == null) return;

        int n = OverlapQuery2D.Circle(transform.position, radius, pc.enemyLayer, SplashScratch);
        int hitCount = 0;
        var struckRoots = new HashSet<GameObject>();

        for (int i = 0; i < n && hitCount < maxTargets; i++)
        {
            Collider2D col = SplashScratch[i];
            if (col == null) continue;

            GameObject root = col.transform.root.gameObject;
            if (root == gameObject) continue;
            if (!struckRoots.Add(root)) continue;

            if (EnemyDamageBridge.ApplyDamage(root, new DamageInfo(dmg, DamageSource.Reaction), out _))
                hitCount++;
        }
    }
}
