using UnityEngine;

/// 개구리 투척병 물약(맵별 몬스터·보스 기획서 §5.1). 목표 지점까지 포물선으로 날아가 떨어진 곳에 독 장판을 남긴다.
/// 날아가는 동안은 맞지 않음 — 피해는 장판에서만(피할 시간을 줌).
public class PotionLob : MonoBehaviour
{
    Vector3 from, to;
    float flight, arcHeight, t;
    Sprite[] poolFrames;
    float poolDuration, poolDps, poolRadius, poolScale;

    public static void Throw(Vector3 from, Vector3 groundTarget, Sprite potion, float scale, float flightTime, float arcHeight,
        Sprite[] poolFrames, float poolDuration, float poolDps, float poolRadius, float poolScale)
    {
        var go = new GameObject("PotionLob");
        go.transform.position = from;
        go.transform.localScale = Vector3.one * scale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = potion;
        sr.sortingOrder = 20;
        var p = go.AddComponent<PotionLob>();
        p.from = from; p.to = groundTarget; p.flight = Mathf.Max(0.2f, flightTime); p.arcHeight = arcHeight;
        p.poolFrames = poolFrames; p.poolDuration = poolDuration; p.poolDps = poolDps; p.poolRadius = poolRadius; p.poolScale = poolScale;
    }

    void Update()
    {
        t += Time.deltaTime / flight;
        float k = Mathf.Clamp01(t);
        Vector3 pos = Vector3.Lerp(from, to, k);
        pos.y += arcHeight * 4f * k * (1f - k);
        transform.position = pos;
        transform.Rotate(0f, 0f, -540f * Time.deltaTime);
        if (k >= 1f)
        {
            PoisonPool.Spawn(to, poolFrames, poolDuration, poolDps, poolRadius, poolScale);
            Destroy(gameObject);
        }
    }
}

/// 바닥 독 장판. 반경 안에 있는 플레이어에게 0.5초마다 피해(초당 poolDps).
public class PoisonPool : MonoBehaviour
{
    Sprite[] frames;
    float duration, dps, radius, age, nextTick;
    SpriteRenderer sr;
    const float Tick = 0.5f, FrameTime = 0.08f;

    public static void Spawn(Vector3 groundPos, Sprite[] frames, float duration, float dps, float radius, float scale)
    {
        var go = new GameObject("PoisonPool");
        go.transform.position = groundPos;
        go.transform.localScale = Vector3.one * scale;
        var p = go.AddComponent<PoisonPool>();
        p.sr = go.AddComponent<SpriteRenderer>();
        p.sr.sortingOrder = 5;
        p.frames = frames; p.duration = duration; p.dps = dps; p.radius = radius;
        p.nextTick = 0.15f;   // 떨어지자마자 바로 맞지 않게 아주 짧은 여유
        if (frames != null && frames.Length > 0) p.sr.sprite = frames[0];
    }

    void Update()
    {
        age += Time.deltaTime;
        if (frames != null && frames.Length > 0)
        {
            // 폭발 프레임을 한 번 재생한 뒤 마지막 몇 프레임을 반복(장판 유지)
            int i = Mathf.FloorToInt(age / FrameTime);
            int loopFrom = Mathf.Max(0, frames.Length - 3);
            if (i >= frames.Length) i = loopFrom + (i - frames.Length) % (frames.Length - loopFrom);
            sr.sprite = frames[i];
        }
        if (age >= nextTick)
        {
            nextTick += Tick;
            var pc = PlayerController.Instance;
            if (pc != null && Mathf.Abs(pc.transform.position.x - transform.position.x) <= radius
                && Mathf.Abs(pc.transform.position.y - transform.position.y) <= radius + 1.2f)
                pc.TakeDamage(Mathf.Max(1, Mathf.RoundToInt(dps * Tick)), HitKind.Hazard);   // 독 장판: 위치로 피함(저스트 불가)
        }
        if (age >= duration)
        {
            float a = Mathf.Clamp01(1f - (age - duration) / 0.3f);
            sr.color = new Color(1f, 1f, 1f, a);
            if (a <= 0f) Destroy(gameObject);
        }
    }
}
