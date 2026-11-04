using System.Collections.Generic;
using UnityEngine;

/// 일반·정예 몬스터 머리 위 체력바(전투밸런스 기획서 §8.1). 보스는 <see cref="BossHealthBarHud"/>가 담당.
/// 처음 맞았을 때부터 보이고, 3초 동안 안 맞으면 0.3초에 걸쳐 사라짐. 사망 시 즉시 숨김. 풀링.
public class EnemyHealthBars : MonoBehaviour
{
    const float Width = 0.9f, EliteWidth = 1.1f, Height = 0.08f, Border = 0.016f;
    const float AboveHead = 0.25f, DelayedShrinkSeconds = 0.4f, IdleHideSeconds = 3f, FadeSeconds = 0.3f;
    const int SortingOrder = 450;   // 몬스터 스프라이트 위, 데미지 숫자(500)·HUD 아래
    static readonly Color BgColor = new Color(0f, 0f, 0f, 0.7f);
    static readonly Color FillColor = new Color32(0xE0, 0x40, 0x40, 0xFF);
    static readonly Color DelayedColor = new Color(1f, 1f, 1f, 0.9f);
    static readonly Color EliteBorder = new Color(1f, 0.82f, 0.25f, 1f);
    static readonly Color CrimsonBorder = new Color(0.9f, 0.12f, 0.12f, 1f);

    class Bar
    {
        public GameObject root;
        public SpriteRenderer border, bg, delayed, fill;
        public IEnemyHealth target;
        public Component targetComp;
        public float width, lastHitTime, delayedFrom, delayedTo, delayedStart, shownRatio;
    }

    readonly Dictionary<IEnemyHealth, Bar> active = new Dictionary<IEnemyHealth, Bar>();
    readonly Stack<Bar> pool = new Stack<Bar>();
    readonly List<IEnemyHealth> removeScratch = new List<IEnemyHealth>();

    void OnEnable() => EnemyDamageBridge.EnemyDamaged += OnDamaged;
    void OnDisable() => EnemyDamageBridge.EnemyDamaged -= OnDamaged;

    void OnDamaged(IEnemyHealth target, GameObject go, DamageInfo info, DamageResult result)
    {
        if (target == null || target.IsBoss) return;
        if (!active.TryGetValue(target, out Bar bar))
        {
            bar = Rent();
            bar.target = target;
            bar.targetComp = target as Component;
            var marker = go.GetComponent<EliteMarker>();
            bar.width = marker != null ? EliteWidth : Width;
            bar.border.enabled = marker != null;
            if (marker != null) bar.border.color = marker.kind == EliteMarker.Kind.Crimson ? CrimsonBorder : EliteBorder;
            float before = Mathf.Clamp01((target.CurrentHealth + result.final) / (float)Mathf.Max(1, target.MaxHealth));
            bar.shownRatio = before;
            bar.delayedTo = before;
            Layout(bar);
            active[target] = bar;
        }

        float ratio = Mathf.Clamp01(target.CurrentHealth / (float)Mathf.Max(1, target.MaxHealth));
        // 지연 바: 현재 보이는 위치에서 새 체력까지 0.4초 동안 따라 줄어듦
        bar.delayedFrom = CurrentDelayed(bar);
        bar.delayedTo = ratio;
        bar.delayedStart = Time.time;
        bar.shownRatio = ratio;
        bar.lastHitTime = Time.time;
        SetAlpha(bar, 1f);

        if (result.killed || target.IsDead) Release(target);
    }

    static float CurrentDelayed(Bar b)
    {
        float t = Mathf.Clamp01((Time.time - b.delayedStart) / DelayedShrinkSeconds);
        return Mathf.Lerp(b.delayedFrom, b.delayedTo, t);
    }

    void LateUpdate()
    {
        removeScratch.Clear();
        foreach (var kv in active)
        {
            Bar b = kv.Value;
            if (b.targetComp == null || !b.targetComp.gameObject.activeInHierarchy || b.target.IsDead)
            {
                removeScratch.Add(kv.Key);
                continue;
            }

            float idle = Time.time - b.lastHitTime;
            if (idle > IdleHideSeconds + FadeSeconds) { removeScratch.Add(kv.Key); continue; }
            SetAlpha(b, idle > IdleHideSeconds ? 1f - (idle - IdleHideSeconds) / FadeSeconds : 1f);

            // 월드 좌표로 따라감 — 몬스터의 회전·좌우 반전은 따라가지 않음
            b.root.transform.position = CombatFeedbackHost.TopOf(b.targetComp, AboveHead);
            b.fill.transform.localScale = new Vector3(b.width * b.shownRatio, Height, 1f);
            b.delayed.transform.localScale = new Vector3(b.width * Mathf.Max(b.shownRatio, CurrentDelayed(b)), Height, 1f);
        }
        foreach (var t in removeScratch) Release(t);
    }

    void Layout(Bar b)
    {
        float left = -b.width * 0.5f;
        b.border.transform.localPosition = new Vector3(left - Border, 0f, 0f);
        b.border.transform.localScale = new Vector3(b.width + Border * 2f, Height + Border * 2f, 1f);
        b.bg.transform.localPosition = new Vector3(left, 0f, 0f);
        b.bg.transform.localScale = new Vector3(b.width, Height, 1f);
        b.delayed.transform.localPosition = new Vector3(left, 0f, 0f);
        b.fill.transform.localPosition = new Vector3(left, 0f, 0f);
    }

    static void SetAlpha(Bar b, float a)
    {
        a = Mathf.Clamp01(a);
        Tint(b.border, a); Tint(b.bg, a); Tint(b.delayed, a); Tint(b.fill, a);
    }

    static void Tint(SpriteRenderer sr, float a)
    {
        Color c = sr.color;
        float baseA = sr.name == "Bg" ? BgColor.a : sr.name == "Delayed" ? DelayedColor.a : 1f;
        c.a = baseA * a;
        sr.color = c;
    }

    Bar Rent()
    {
        Bar b = pool.Count > 0 ? pool.Pop() : Create();
        b.root.SetActive(true);
        return b;
    }

    void Release(IEnemyHealth target)
    {
        if (!active.TryGetValue(target, out Bar b)) return;
        active.Remove(target);
        b.target = null; b.targetComp = null;
        b.root.SetActive(false);
        pool.Push(b);
    }

    Bar Create()
    {
        var root = new GameObject("EnemyHealthBar");
        root.transform.SetParent(transform, false);
        var b = new Bar { root = root };
        b.border = Part(root, "Border", EliteBorder, 0);
        b.bg = Part(root, "Bg", BgColor, 1);
        b.delayed = Part(root, "Delayed", DelayedColor, 2);
        b.fill = Part(root, "Fill", FillColor, 3);
        return b;
    }

    static SpriteRenderer Part(GameObject root, string name, Color color, int orderOffset)
    {
        var go = new GameObject(name);
        go.transform.SetParent(root.transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = CombatFeedbackSettings.PixelLeft;
        sr.color = color;
        sr.sortingOrder = SortingOrder + orderOffset;
        return sr;
    }
}
