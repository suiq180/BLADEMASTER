using UnityEngine;

/// <summary>평타 데미지가 일정 이상(스탯 누적)이면 플레이어 스프라이트에 붉은 기운이 펄스로 번진다.</summary>
public class PlayerDamagePowerGlow : MonoBehaviour
{
    [Tooltip("평타 데미지가 이 값 이상이면 발동. 기본 평타 데미지(22)에 '평타 데미지 +4' 스탯을 5번쯤 쌓으면 넘는 수준.")]
    public int damageThreshold = 40;
    [Tooltip("최대로 섞이는 색 비율(0~1). 펄스로 이 값 주변을 오르내림.")]
    [Range(0f, 1f)] public float blendAmount = 0.35f;
    public float pulseAmplitude = 0.15f;
    public float pulseHz = 1.6f;
    public Color glowColor = new Color(1f, 0.35f, 0.15f, 1f);

    PlayerController player;
    SpriteRenderer sprite;
    Color baseColor;
    bool haveBaseColor;
    bool active;

    void Awake()
    {
        player = GetComponent<PlayerController>();
        sprite = GetComponent<SpriteRenderer>();
        if (sprite == null) sprite = GetComponentInChildren<SpriteRenderer>();
    }

    void Update()
    {
        if (player == null || sprite == null) return;

        if (!haveBaseColor)
        {
            baseColor = sprite.color;
            haveBaseColor = true;
        }

        bool shouldGlow = player.attackDamage >= damageThreshold;
        if (!shouldGlow)
        {
            if (active)
            {
                sprite.color = baseColor;
                active = false;
            }
            return;
        }

        active = true;
        float pulse = 1f + pulseAmplitude * Mathf.Sin(Time.time * pulseHz * Mathf.PI * 2f);
        float blend = Mathf.Clamp01(blendAmount * pulse);
        sprite.color = Color.Lerp(baseColor, glowColor, blend);
    }
}
