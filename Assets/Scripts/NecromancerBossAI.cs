using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// 맵 1 보스 · 강령술사(Evil Wizard 3) — 보라색. 맵별 몬스터·보스 기획서 §7.1.
/// "해골을 부리며 멀리서 쏘는 마법사": 거리 4~6 유지, 마탄 / 밀쳐내기 / 해골 소환. 분노(50%) 후 마탄 3발 부채꼴·소환 2~3.
public class NecromancerBossAI : MapBossBase
{
    [Header("마탄")]
    public int boltDamage = 16;
    public float boltCooldown = 2.5f;
    public float boltSpeed = 7f;
    [Header("밀쳐내기")]
    public int pushDamage = 20;
    public float pushCooldown = 4f;
    public float pushRadius = 1.6f;
    public float pushStrength = 2.5f;
    [Header("해골 소환")]
    public float summonInterval = 13f;
    public int maxAdds = 4;
    [Tooltip("사망 연출(CFXR2 Souls Escape). 임포트 때 연결, 없으면 lit 이펙트로 대체")]
    public GameObject deathFxPrefab;

    float nextBolt, nextPush, nextSummon;
    readonly List<GameObject> adds = new();

    protected override void Awake()
    {
        base.Awake();
        displayName = "강령술사";
        themeColor = new Color(0.75f, 0.45f, 1f);
        spriteFacesRight = true;
        moveSpeed = 1.8f;
        enrageHealthRatio = 0.5f;
        nextSummon = Time.time + 6f;
    }

    protected override IEnumerator Intro()
    {
        busy = true;
        SetVisible(false);
        var fx = PixelVfx.Play("shadow/void-implosion@lit", BodyCenterGuess(), 3.5f, themeColor);
        yield return new WaitForSeconds(Mathf.Max(0.3f, PixelVfx.Length("shadow/void-implosion@lit") - 0.15f));
        SetVisible(true);
        FacePlayer();
        PlayAnim("Idle");
        yield return new WaitForSeconds(0.4f);
        busy = false;
    }

    Vector3 BodyCenterGuess() => transform.position + Vector3.up * 1.0f;

    protected override IEnumerator OnEnrage()
    {
        // §7.1 분노 전환: 0.4초 정지 + void-implosion(lit). 슬로모션은 일시정지·레벨업 화면과 timeScale이 겹쳐 뺌
        busy = true;
        PlayAnim("Idle");
        PixelVfx.Play("shadow/void-implosion@lit", BodyCenter, 4f, themeColor);
        Shake(0.15f, 0.25f);
        yield return new WaitForSeconds(0.6f);
        busy = false;
    }

    protected override IEnumerator Think()
    {
        adds.RemoveAll(a => a == null);
        float d = DistX;

        if (Time.time >= nextSummon && adds.Count < maxAdds) { yield return Summon(); yield break; }
        if (d < 1.5f && Time.time >= nextPush) { yield return Push(); yield break; }
        if (d >= 2f && Time.time >= nextBolt) { yield return Bolt(); yield break; }

        // 거리 4~6 유지(가까우면 물러나고, 멀면 다가감)
        yield return MoveToRange(4f, 6f, 0.6f);
        yield return Idle(0.15f);
    }

    IEnumerator Bolt()
    {
        busy = true;
        Stop();
        FacePlayer();
        PlayAnim("Attack");
        // Attack 1~8프레임: 지팡이에 빛이 모임(시트 그대로) → 9번째 프레임(12fps)에 발사
        yield return new WaitForSeconds(8f / 12f);
        Vector3 from = Front(0.9f, 1.35f);
        Vector2 aim = ((Vector2)(PlayerCenter - from)).normalized;
        if (aim.sqrMagnitude < 0.01f) aim = new Vector2(facing, 0f);
        float[] spread = IsEnraged ? new[] { -15f, 0f, 15f } : new[] { 0f };
        foreach (float a in spread)
        {
            Vector2 v = (Vector2)(Quaternion.Euler(0f, 0f, a) * aim) * boltSpeed;
            BossProjectile.Fire("boss/necro-bolt", from, v, D(boltDamage), 0.4f, "boss/necro-bolt-explode", 2.2f, Color.white);
        }
        yield return new WaitForSeconds(Mathf.Max(0.1f, ClipLength("Attack") - 8f / 12f));
        PlayAnim("Idle");
        nextBolt = Time.time + boltCooldown * CooldownMul;
        busy = false;
    }

    IEnumerator Push()
    {
        busy = true;
        Stop();
        FacePlayer();
        yield return BlinkBody(Color.white, 0.3f);   // 예고 0.3초 흰색 깜빡임
        PlayAnim("Attack", 1.6f);
        PixelVfx.Play("impacts/shockwave-ring", Feet + Vector3.up * 0.1f, 3f, themeColor);
        if (HitPlayerCircle(BodyCenter, pushRadius, D(pushDamage)))
        {
            PixelVfx.Play("impacts/hit-spark", PlayerCenter, 2f);
            PushPlayer(DirToPlayer, pushStrength);
        }
        yield return new WaitForSeconds(0.5f);
        PlayAnim("Idle");
        nextPush = Time.time + pushCooldown * CooldownMul;
        busy = false;
    }

    IEnumerator Summon()
    {
        busy = true;
        Stop();
        FacePlayer();
        PlayAnim("Attack", 0.8f);
        int count = IsEnraged ? Random.Range(2, 4) : Random.Range(1, 3);
        count = Mathf.Min(count, maxAdds - adds.Count);
        var arena = ArenaX(1.5f);
        var spots = new List<Vector3>();
        for (int i = 0; i < count; i++)
        {
            float x = transform.position.x + (i % 2 == 0 ? 2.5f : -2.5f) * (1 + i / 2);
            spots.Add(new Vector3(Mathf.Clamp(x, arena.x, arena.y), transform.position.y, 0f));
        }
        // 예고: 소환 위치에 rune-trap 0.8초
        foreach (var s in spots) PixelVfx.Play("arcane/rune-trap", s + Vector3.up * 0.05f, 2.5f, themeColor);
        yield return new WaitForSeconds(0.8f);
        // curse 재생, 해골 얼굴이 나타나는 9번째 프레임에 해골 스폰
        foreach (var s in spots)
        {
            var spot = s;
            PixelVfx.Play("shadow/curse", spot, 2.6f, themeColor)?.OnFrame(8, () => SpawnSkeleton(spot));
        }
        yield return new WaitForSeconds(0.6f);
        PlayAnim("Idle");
        nextSummon = Time.time + summonInterval * (IsEnraged ? 0.85f : 1f);
        busy = false;
    }

    void SpawnSkeleton(Vector3 pos)
    {
        if (IsDead) return;
        var template = CampaignSpawnTemplates.Skeleton;
        if (template == null) return;
        var g = Instantiate(template, pos + Vector3.up * 0.6f, Quaternion.identity);
        g.SetActive(true);
        if (g.TryGetComponent<Collider2D>(out var col)) col.enabled = true;
        if (g.TryGetComponent<Rigidbody2D>(out var r) && r.bodyType != RigidbodyType2D.Dynamic) r.bodyType = RigidbodyType2D.Dynamic;
        // 소환 해골도 스테이지 수치로(웨이브 1 기준)
        CombatBalance.ApplyToSpawnedEnemy(g, 1, CombatBalance.CurrentStage, 1f, 1f, false);
        adds.Add(g);
    }

    protected override void OnDeathFx()
    {
        if (deathFxPrefab != null) Destroy(Instantiate(deathFxPrefab, BodyCenter, Quaternion.identity), 4f);
        else PixelVfx.Play("explosions/implosion@lit", BodyCenter, 3.5f, themeColor);
        // 남은 소환 해골은 바로 쓰러짐
        foreach (var a in adds)
            if (a != null && a.TryGetComponent<IEnemyHealth>(out var h) && !h.IsDead) h.TakeDamage(h.CurrentHealth + 999);
        adds.Clear();
    }
}
