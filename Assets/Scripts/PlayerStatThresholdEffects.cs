using System.Collections.Generic;
using UnityEngine;

/// <summary>스탯이 일정 이상 쌓이면(마일스톤) 캐릭터 주위에 오오라(소프트 글로우 스프라이트)로 표시한다.
/// 캐릭터 본체 색은 건드리지 않음 — 뒤에 별도 스프라이트를 깔고 색·투명도·크기를 펄스로 조절.
/// 여러 마일스톤이 동시에 활성화돼도 이 오오라 하나에서만 색을 섞어서(순차 블렌드) 서로 안 부딪힌다.</summary>
public class PlayerStatThresholdEffects : MonoBehaviour
{
    public enum StatKind
    {
        AttackDamage,
        HpRegenPerSecond,
        DamageAbsorb,
        IncomingDamageReductionPercent,
    }

    [System.Serializable]
    public class StatMilestone
    {
        public StatKind stat;
        public float threshold;
        public Color glowColor = Color.white;
        [Range(0f, 1f)] public float blendAmount = 0.35f;
    }

    [Tooltip("펄스 속도(Hz)·진폭은 모든 마일스톤 공용 — 숨쉬듯 은은하게.")]
    public float pulseAmplitude = 0.15f;
    public float pulseHz = 1.6f;

    [Tooltip("오오라가 캐릭터 스프라이트보다 얼마나 더 큰가(배율).")]
    public float auraScaleMultiplier = 1.9f;
    [Tooltip("오오라 최대 불투명도(가장 강하게 펄스됐을 때).")]
    [Range(0f, 1f)] public float auraMaxAlpha = 0.65f;
    [Tooltip("펄스에 맞춰 오오라 크기도 살짝 숨쉬듯 커졌다 작아짐(0=크기 고정).")]
    [Range(0f, 0.3f)] public float auraScalePulse = 0.08f;

    public List<StatMilestone> milestones = new List<StatMilestone>
    {
        new StatMilestone { stat = StatKind.AttackDamage, threshold = 40f,
            glowColor = new Color(1f, 0.35f, 0.15f, 1f), blendAmount = 0.35f },
        new StatMilestone { stat = StatKind.DamageAbsorb, threshold = 9f,
            glowColor = new Color(0.55f, 0.78f, 1f, 1f), blendAmount = 0.3f },
        new StatMilestone { stat = StatKind.IncomingDamageReductionPercent, threshold = 25f,
            glowColor = new Color(0.55f, 0.78f, 1f, 1f), blendAmount = 0.3f },
        new StatMilestone { stat = StatKind.HpRegenPerSecond, threshold = 4f,
            glowColor = new Color(0.45f, 0.95f, 0.5f, 1f), blendAmount = 0.3f },
    };

    PlayerController player;
    SpriteRenderer sprite;
    SpriteRenderer auraSprite;
    float auraBaseScale;
    static Sprite s_auraSprite;

    void Awake()
    {
        player = GetComponent<PlayerController>();
        sprite = GetComponent<SpriteRenderer>();
        if (sprite == null) sprite = GetComponentInChildren<SpriteRenderer>();

        BuildAura();
    }

    void BuildAura()
    {
        var auraGo = new GameObject("StatAura");
        auraGo.transform.SetParent(transform, false);
        auraGo.transform.localPosition = Vector3.zero;

        auraSprite = auraGo.AddComponent<SpriteRenderer>();
        auraSprite.sprite = GetAuraSprite();
        auraSprite.color = new Color(1f, 1f, 1f, 0f);

        if (sprite != null)
        {
            auraSprite.sortingLayerID = sprite.sortingLayerID;
            auraSprite.sortingOrder = sprite.sortingOrder - 1;
        }

        float spriteSize = (sprite != null && sprite.sprite != null)
            ? Mathf.Max(sprite.sprite.bounds.size.x, sprite.sprite.bounds.size.y)
            : 1.5f;
        auraBaseScale = spriteSize * auraScaleMultiplier;
        auraGo.transform.localScale = Vector3.one * auraBaseScale;
    }

    void Update()
    {
        if (player == null || auraSprite == null) return;

        float pulse = 1f + pulseAmplitude * Mathf.Sin(Time.time * pulseHz * Mathf.PI * 2f);
        Color blendedColor = Color.black;
        bool active = false;

        for (int i = 0; i < milestones.Count; i++)
        {
            StatMilestone m = milestones[i];
            if (StatValue(m.stat) < m.threshold) continue;

            active = true;
            float blend = Mathf.Clamp01(m.blendAmount * pulse);
            blendedColor = Color.Lerp(blendedColor, m.glowColor, blend);
        }

        if (!active)
        {
            if (auraSprite.color.a > 0.001f)
                auraSprite.color = new Color(blendedColor.r, blendedColor.g, blendedColor.b, 0f);
            return;
        }

        // 알파는 blendAmount(마일스톤 간 색 섞는 비율)와 분리 — 색이 옅게 섞여도 오오라 자체는 뚜렷이 보이게.
        blendedColor.a = Mathf.Clamp01(auraMaxAlpha * pulse);
        auraSprite.color = blendedColor;
        auraSprite.transform.localScale = Vector3.one * auraBaseScale * (1f + auraScalePulse * (pulse - 1f));
    }

    float StatValue(StatKind stat) => stat switch
    {
        StatKind.AttackDamage => player.attackDamage,
        StatKind.HpRegenPerSecond => player.HpRegenPerSecond,
        StatKind.DamageAbsorb => player.FlatDamageAbsorb,
        StatKind.IncomingDamageReductionPercent => player.IncomingDamageReductionBonusPercent,
        _ => 0f,
    };

    /// <summary>중심이 밝고 가장자리로 갈수록 투명해지는 소프트 원형 글로우 텍스처를 1회 생성·캐시.</summary>
    static Sprite GetAuraSprite()
    {
        if (s_auraSprite != null) return s_auraSprite;

        const int size = 128;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Color[] px = new Color[size * size];
        Vector2 center = new Vector2(size / 2f, size / 2f);
        float maxDist = size / 2f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                float t = Mathf.Clamp01(dist / maxDist);
                float alpha = Mathf.Pow(1f - t, 2.2f);
                px[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        tex.SetPixels(px);
        tex.Apply();

        s_auraSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        return s_auraSprite;
    }
}
