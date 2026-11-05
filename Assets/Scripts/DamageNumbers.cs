using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// 몬스터가 받는 피해 숫자(전투밸런스 기획서 §8.3). 플레이어가 받는 피해는 표시하지 않음.
/// 일반 흰색 / 치명 노랑→주황 + "!" + 살짝 커졌다 줄어듦 / 출혈 진홍(작게). 콤보 반응은 기존 팝업이 담당.
/// 같은 대상에 0.1초 안에 들어온 일반 타격은 숫자 하나로 합침(치명은 합치지 않음). 최대 40개 풀링.
public class DamageNumbers : MonoBehaviour
{
    const int MaxNumbers = 40;
    const float MergeWindow = 0.1f, Lifetime = 0.6f, Rise = 0.6f, BleedRise = 0.3f, SideJitter = 0.2f, AboveHead = 0.05f;
    // 월드 TMP 글자 크기(카메라 orthographic 5, 1080p 기준 대략 22 / 28 / 18px)
    const float NormalSize = 2.1f, CritSize = 2.7f, BleedSize = 1.7f;
    const int SortingOrder = 500;
    static readonly Color NormalColor = Color.white;
    static readonly Color CritTop = new Color32(0xFF, 0xE0, 0x40, 0xFF);
    static readonly Color CritBottom = new Color32(0xFF, 0xB0, 0x20, 0xFF);
    static readonly Color BleedColor = new Color32(0xC0, 0x30, 0x3A, 0xFF);

    enum Kind { Normal, Crit, Bleed }

    class Number
    {
        public TextMeshPro tmp;
        public Kind kind;
        public int value;
        public float born;
        public Vector3 start;
        public IEnemyHealth target;
    }

    readonly List<Number> live = new List<Number>();
    readonly Stack<Number> pool = new Stack<Number>();

    void OnEnable() => EnemyDamageBridge.EnemyDamaged += OnDamaged;
    void OnDisable() => EnemyDamageBridge.EnemyDamaged -= OnDamaged;

    void OnDamaged(IEnemyHealth target, GameObject go, DamageInfo info, DamageResult result)
    {
        if (!CombatFeedbackSettings.DamageNumbersEnabled) return;
        if (info.source == DamageSource.Reaction) return;   // 반응명 팝업(ComboReactionPopup)이 따로 뜸
        Component comp = target as Component;
        if (comp == null) return;

        Kind kind = info.source == DamageSource.Bleed ? Kind.Bleed : result.isCrit ? Kind.Crit : Kind.Normal;

        if (kind == Kind.Normal)
        {
            // 0.1초 안에 같은 대상에 들어온 일반 타격 합치기(R 5틱·Q 2축 겹침 방지)
            for (int i = live.Count - 1; i >= 0; i--)
            {
                Number n = live[i];
                if (n.target == target && n.kind == Kind.Normal && Time.time - n.born <= MergeWindow)
                {
                    n.value += result.final;
                    n.tmp.text = n.value.ToString();
                    return;
                }
            }
        }

        if (live.Count >= MaxNumbers) Recycle(live[0]);   // 넘치면 가장 오래된 것부터

        Number num = pool.Count > 0 ? pool.Pop() : Create();
        num.kind = kind;
        num.value = result.final;
        num.born = Time.time;
        num.target = target;
        num.start = CombatFeedbackHost.TopOf(comp, AboveHead) + new Vector3(Random.Range(-SideJitter, SideJitter), 0f, 0f);
        Style(num);
        num.tmp.transform.position = num.start;
        num.tmp.gameObject.SetActive(true);
        live.Add(num);
    }

    void Style(Number n)
    {
        TextMeshPro t = n.tmp;
        t.enableVertexGradient = n.kind == Kind.Crit;
        switch (n.kind)
        {
            case Kind.Crit:
                t.text = n.value + "!";
                t.fontSize = CritSize;
                t.fontStyle = FontStyles.Bold;
                t.color = Color.white;
                t.colorGradient = new VertexGradient(CritTop, CritTop, CritBottom, CritBottom);
                break;
            case Kind.Bleed:
                t.text = n.value.ToString();
                t.fontSize = BleedSize;
                t.fontStyle = FontStyles.Normal;
                t.color = BleedColor;
                break;
            default:
                t.text = n.value.ToString();
                t.fontSize = NormalSize;
                t.fontStyle = FontStyles.Bold;
                t.color = NormalColor;
                break;
        }
    }

    void LateUpdate()
    {
        for (int i = live.Count - 1; i >= 0; i--)
        {
            Number n = live[i];
            float k = (Time.time - n.born) / Lifetime;
            if (k >= 1f) { Recycle(n); continue; }

            float rise = n.kind == Kind.Bleed ? BleedRise : Rise;
            n.tmp.transform.position = n.start + Vector3.up * (rise * (1f - (1f - k) * (1f - k)));   // ease-out

            float scale = 1f;
            if (n.kind == Kind.Crit)
            {
                float p = (Time.time - n.born) / 0.1f;   // 0.1초 동안 1.3배로 커졌다 줄어듦
                if (p < 1f) scale = 1f + 0.3f * Mathf.Sin(p * Mathf.PI);
            }
            n.tmp.transform.localScale = Vector3.one * scale;
            n.tmp.alpha = k < 0.55f ? 1f : 1f - (k - 0.55f) / 0.45f;
        }
    }

    void Recycle(Number n)
    {
        live.Remove(n);
        n.target = null;
        n.tmp.gameObject.SetActive(false);
        pool.Push(n);
    }

    Number Create()
    {
        var go = new GameObject("DamageNumber");
        go.transform.SetParent(transform, false);
        var tmp = go.AddComponent<TextMeshPro>();
        tmp.font = HudFontResolver.GetFont();
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.enableWordWrapping = false;
        tmp.outlineWidth = 0.22f;
        tmp.outlineColor = new Color(0f, 0f, 0f, 0.85f);
        tmp.renderer.sortingOrder = SortingOrder;
        go.SetActive(false);
        return new Number { tmp = tmp };
    }
}
