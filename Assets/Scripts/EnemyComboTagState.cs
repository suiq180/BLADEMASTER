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

    /// 콤보 반응이 터졌을 때(튜토리얼 안내 등). 인자 = 반응 이름.
    public static event System.Action<string> ReactionTriggered;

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

        // 이펙트 위치는 피해를 넣기 전에 잡는다(피해로 죽으면 콜라이더가 꺼짐)
        Vector3 center = BodyCenter();
        Vector3 feet = BodyFeet();
        List<Vector3> chained = null;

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
                chained = new List<Vector3>();
                SplashDamage(bonus, reaction.Radius, reaction.ChainTargets, chained);
                break;
        }

        ComboReactionFx.Play(this, reaction, center, feet, wasBoss, chained);
        ReactionTriggered?.Invoke(reaction.DisplayName);

        // 2026-10-07 버그수정(코드 리뷰): 여기서 NotifyCombatHit을 또 부르면, 이 반응을 유발한
        // 스킬의 호출부(ApplyDamage가 true를 반환한 뒤)가 이미 같은 wasBoss로 호출하는 것과
        // 같은 프레임에 두 번 겹쳐서 히트스탑/카메라 셰이크가 불필요하게 재시작됨. 호출부가
        // 이미 처리하므로 여기서는 제거.
        if (IsAliveForTint())
        {
            StartCoroutine(ReactionFlashRoutine());
            // 글자색 = 이펙트 색. 큰 적(보스)은 몸 한가운데를 가리지 않게 몸 위쪽에
            var col = GetComponent<Collider2D>();
            Vector3 popupPos = col != null && col.enabled && col.bounds.size.y > 2f
                ? new Vector3(col.bounds.center.x, col.bounds.max.y + 0.3f, 0f)
                : transform.position + Vector3.up * 1.1f;
            ComboReactionPopup.Spawn(popupPos, reaction.DisplayName, reaction.Tint);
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

    Vector3 BodyCenter()
    {
        var c = GetComponent<Collider2D>();
        return c != null && c.enabled ? (Vector3)c.bounds.center : transform.position + Vector3.up * 0.8f;
    }

    Vector3 BodyFeet()
    {
        var c = GetComponent<Collider2D>();
        return c != null && c.enabled ? new Vector3(c.bounds.center.x, c.bounds.min.y, 0f) : transform.position;
    }

    /// 자기 자신은 제외하고 주변 적에게 dmg를 뿌린다. Burst/Chain 공용. hitCenters를 주면 맞은 적 몸 중심을 담는다(전파 선용).
    void SplashDamage(int dmg, float radius, int maxTargets, List<Vector3> hitCenters = null)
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

            Vector3 hitCenter = col.bounds.center;   // 피해 전에(죽으면 콜라이더가 꺼짐)
            if (EnemyDamageBridge.ApplyDamage(root, new DamageInfo(dmg, DamageSource.Reaction), out _))
            {
                hitCount++;
                hitCenters?.Add(hitCenter);
            }
        }
    }
}

/// 콤보 반응 이펙트(콤보반응_이펙트_기획 2026-11-24 §3·§4).
/// 단일 = 대상 몸에 강한 한 방(보스면 1.5배), 폭발 = 판정 반경과 같은 크기, 전파 = 대상 → 맞은 적 선 + 적중.
/// 동시 재생 상한 8개(넘으면 메인만, 보조 생략). 기존 하얀 번쩍임·이름 팝업은 그대로.
public static class ComboReactionFx
{
    const int MaxConcurrent = 8;
    const int SortingOrder = 40;   // 적(10대)보다 앞, 데미지 숫자(500)보다 뒤
    const float BossSingleMul = 1.5f;
    static int active;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnLoad()
    {
        active = 0;
        // 씬이 바뀌면 재생 중이던 이펙트의 끝 콜백이 안 올 수 있어 카운터를 비움
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(UnityEngine.SceneManagement.Scene s, UnityEngine.SceneManagement.LoadSceneMode m) => active = 0;

    public static void Play(MonoBehaviour host, ComboReaction r, Vector3 center, Vector3 feet, bool boss, List<Vector3> chained)
    {
        if (string.IsNullOrEmpty(r.MainVfx)) return;
        bool withSub = active < MaxConcurrent;
        if (AudioManager.Instance != null) AudioManager.Instance.PlayComboReaction(r.Archetype);

        switch (r.Archetype)
        {
            case ComboArchetype.Execute:
            {
                float s = r.VfxScale * (boss ? BossSingleMul : 1f);
                Track(Centered(r.MainVfx, center, s, r.Tint, SortingOrder));
                if (!withSub || string.IsNullOrEmpty(r.SubVfx)) break;
                if (r.MainVfx == "melee/sword-combo")
                {
                    // 연쇄베기: 불꽃 2번(0.15초 간격)
                    Track(Centered(r.SubVfx, center + Jitter(), 2.2f, r.Tint, SortingOrder + 1));
                    if (host != null) host.StartCoroutine(Delayed(0.15f, () => Track(Centered(r.SubVfx, center + Jitter(), 2.2f, r.Tint, SortingOrder + 1))));
                }
                else
                {
                    Track(Centered(r.SubVfx, center, (boss ? BossSingleMul : 1f) * 2.4f, r.Tint, SortingOrder + 1));
                }
                if (r.MainVfx == "impacts/blood-splat" && CameraFollow.Instance != null)
                    CameraFollow.Instance.Shake(0.08f, 0.1f);   // 출혈폭발: 가장 센 반응이라 약하게 흔들림
                break;
            }
            case ComboArchetype.Burst:
            {
                // 폭발: 이펙트 지름 = 판정 지름(보스여도 키우지 않음 — 범위를 오해하지 않게)
                if (r.MainVfx == "lightning/static-burst")
                    Track(Centered(r.MainVfx, center, FitDiameter(r.MainVfx, r.Radius * 2f), r.Tint, SortingOrder));
                else
                    Track(Centered(r.MainVfx, center, r.VfxScale, r.Tint, SortingOrder));
                if (withSub && !string.IsNullOrEmpty(r.SubVfx))
                    Track(PixelVfx.Play(r.SubVfx, feet + Vector3.up * 0.05f, FitDiameter(r.SubVfx, r.Radius * 2f), r.Tint, sortingOrder: SortingOrder - 1));
                break;
            }
            case ComboArchetype.Chain:
            {
                if (chained == null) break;
                foreach (var target in chained)
                {
                    Line(r.MainVfx, center, target, r.Tint);
                    if (withSub && !string.IsNullOrEmpty(r.SubVfx))
                        Track(Centered(r.SubVfx, target, r.VfxScale, r.Tint, SortingOrder + 1));
                }
                break;
            }
        }
    }

    /// 가로로 긴 번개 이펙트를 a → b로 늘리고 회전. 2배 넘게 늘려야 하면 두 장을 이어 붙임.
    static void Line(string vfx, Vector3 a, Vector3 b, Color tint)
    {
        var clip = PixelVfx.Get(vfx);
        if (clip == null || clip.frames == null || clip.frames.Length == 0) return;
        float baseW = Mathf.Max(0.01f, clip.frames[0].bounds.size.x);
        Vector3 d = b - a;
        float dist = d.magnitude;
        if (dist < 0.05f) return;
        float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        const float thickness = 2.0f;
        int pieces = dist / baseW > 2f * thickness ? 2 : 1;
        float pieceLen = dist / pieces;
        for (int i = 0; i < pieces; i++)
        {
            Vector3 mid = a + d * ((i + 0.5f) / pieces);
            var p = PixelVfx.Play(vfx, mid, thickness, tint, sortingOrder: SortingOrder);
            if (p == null) continue;
            p.Rotate(ang);
            var sc = new Vector3(pieceLen / baseW, thickness, 1f);
            p.transform.localScale = sc;
            // 그림의 눈에 보이는 가운데가 두 적 사이 가운데에 오게(피벗이 가운데가 아닌 시트 보정)
            Vector3 off = Vector3.Scale(clip.frames[0].bounds.center, sc);
            p.transform.position = mid - Quaternion.Euler(0f, 0f, ang) * off;
            Track(p);
        }
    }

    /// 그림의 가운데(피벗이 아님)가 pos에 오게 재생. PVFX 시트마다 피벗이 달라(바닥·위쪽) 그대로 두면 몸 아래에 그려짐.
    static PixelVfxPlayer Centered(string vfx, Vector3 pos, float scale, Color tint, int order)
    {
        var p = PixelVfx.Play(vfx, pos, scale, tint, sortingOrder: order);
        var clip = p != null ? PixelVfx.Get(vfx) : null;
        if (clip != null && clip.frames.Length > 0)
            p.transform.position = pos - (Vector3)(clip.frames[0].bounds.center * scale);
        return p;
    }

    static float FitDiameter(string vfx, float diameter)
    {
        var clip = PixelVfx.Get(vfx);
        if (clip == null || clip.frames == null || clip.frames.Length == 0) return 2.5f;
        return diameter / Mathf.Max(0.01f, clip.frames[0].bounds.size.x);
    }

    static Vector3 Jitter() => new Vector3(Random.Range(-0.25f, 0.25f), Random.Range(-0.25f, 0.25f), 0f);

    static void Track(PixelVfxPlayer p)
    {
        if (p == null) return;
        active++;
        p.OnFinished(() => active = Mathf.Max(0, active - 1));
    }

    static System.Collections.IEnumerator Delayed(float seconds, System.Action action)
    {
        yield return new WaitForSeconds(seconds);
        action?.Invoke();
    }
}
