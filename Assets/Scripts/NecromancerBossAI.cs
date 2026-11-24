using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// 맵 1 보스 · 강령술사(Evil Wizard 3) — 보라색. 맵별 몬스터·보스 기획서 §7.1.
/// "해골을 부리며 멀리서 쏘는 마법사": 거리 4~6 유지, 마탄 / 밀쳐내기 / 해골 소환. 분노(50%) 후 마탄 3발 부채꼴·소환 2~3.
/// 2026-11-24 저스트회피 기획서 §4.1 — 저스트 회피를 "배우는" 보스: 마탄 속도 7 → 6, 연속 마탄(3발 일직선) 추가,
/// 분노 부채꼴 마탄은 2번(0.5초 간격).
public class NecromancerBossAI : MapBossBase
{
    [Header("마탄")]
    public int boltDamage = 16;
    public float boltCooldown = 2.5f;
    public float boltSpeed = 6f;   // 7 → 6: 날아오는 걸 보고 저스트 타이밍을 잡기 쉽게
    [Header("연속 마탄 (분노 전)")]
    public float volleyCooldown = 6.5f;
    public int volleyCount = 3;
    public float volleyInterval = 0.45f;
    [Tooltip("분노 부채꼴 마탄 반복 횟수·간격")] public int enragedFanRepeats = 2; public float enragedFanInterval = 0.5f;
    [Header("밀쳐내기")]
    public int pushDamage = 20;
    public float pushCooldown = 4f;
    public float pushRadius = 1.6f;
    public float pushStrength = 2.5f;
    [Header("해골 소환")]
    public float summonInterval = 13f;
    public int maxAdds = 4;
    [Header("순간이동 (2026-11-24 플레이 피드백)")]
    [Tooltip("벽·화면 끝에 몰렸는데 플레이어가 이만큼 가까우면 플레이어 반대편으로")] public float cornerTeleportDist = 2.5f;
    [Tooltip("플레이어와 이만큼 멀어지면 플레이어 근처로")] public float farTeleportDist = 9f;
    public float teleportCooldown = 5f;
    [Tooltip("사망 연출(CFXR2 Souls Escape). 임포트 때 연결, 없으면 lit 이펙트로 대체")]
    public GameObject deathFxPrefab;

    float nextBolt, nextPush, nextSummon, nextVolley, nextTeleport;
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
        nextVolley = Time.time + 4f;
        nextTeleport = Time.time + 3f;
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
        // 저스트회피 기획서 §5: 첫 보스 등장 때 처음 1회만 힌트
        if (PlayerPrefs.GetInt(JustHintPrefKey, 0) == 0)
        {
            PlayerPrefs.SetInt(JustHintPrefKey, 1);
            PlayerPrefs.Save();
            SkillUnlockToast.Show("맞기 직전 대시 = 저스트 회피 (스태미나 회복)");
        }
        yield return new WaitForSeconds(0.4f);
        busy = false;
    }

    const string JustHintPrefKey = "BM_JustDodgeHintShown";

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

        // 거리를 두는 보스라 벽으로 밀면 갈 곳이 없어 갇혔음 → 몰리면 플레이어 반대편, 너무 멀면 플레이어 근처로 순간이동
        if (Time.time >= nextTeleport)
        {
            // 몰림 = 플레이어 반대쪽(물러날 쪽)으로 화면 끝까지 1.5도 안 남음(몸이 벽에 막혀 끝까지 못 가므로 여유를 둠)
            var screen = ArenaX(0.4f);
            float awayDir = transform.position.x >= player.position.x ? 1f : -1f;
            float room = awayDir > 0 ? screen.y - transform.position.x : transform.position.x - screen.x;
            bool cornered = room < 1.5f && d < cornerTeleportDist;
            if (cornered || d > farTeleportDist) { yield return Teleport(); yield break; }
        }
        if (Time.time >= nextSummon && adds.Count < maxAdds) { yield return Summon(); yield break; }
        if (d < 1.5f && Time.time >= nextPush) { yield return Push(); yield break; }
        if (!IsEnraged && d >= 2f && Time.time >= nextVolley) { yield return Volley(); yield break; }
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
        // 분노: 부채꼴 3발 × 2번(0.5초 간격). 동시에 오는 3발은 대시 한 번으로 같이 저스트 가능
        int repeats = IsEnraged ? Mathf.Max(1, enragedFanRepeats) : 1;
        for (int r = 0; r < repeats; r++)
        {
            if (r > 0)
            {
                yield return new WaitForSeconds(enragedFanInterval);
                if (IsDead || player == null) break;
                aim = ((Vector2)(PlayerCenter - from)).normalized;
                if (aim.sqrMagnitude < 0.01f) aim = new Vector2(facing, 0f);
            }
            foreach (float a in spread)
            {
                Vector2 v = (Vector2)(Quaternion.Euler(0f, 0f, a) * aim) * boltSpeed;
                BossProjectile.Fire("boss/necro-bolt", from, v, D(boltDamage), 0.4f, "boss/necro-bolt-explode", 2.2f, Color.white);
            }
        }
        yield return new WaitForSeconds(Mathf.Max(0.1f, ClipLength("Attack") - 8f / 12f));
        PlayAnim("Idle");
        nextBolt = Time.time + boltCooldown * CooldownMul;
        busy = false;
    }

    /// 연속 마탄(§4.1 신규, 분노 전): 지팡이 빛 3번 깜빡(0.6초) → 같은 높이로 3발 일직선, 0.45초 간격.
    /// 박자가 늘 같아서 "박자 맞춰 연달아 저스트"를 연습하는 패턴(성공하면 대시 쿨이 초기화돼 연속으로 받을 수 있음).
    IEnumerator Volley()
    {
        busy = true;
        Stop();
        FacePlayer();
        PlayAnim("Attack");
        anim.speed = 0f;   // 지팡이를 든 자세에서 멈추고 예고
        yield return BlinkBody(themeColor, 0.6f);
        anim.speed = 1f;
        Vector3 from = Front(0.9f, 1.35f);
        // 일직선: 첫 발 때 플레이어 몸 높이로 정한 수평 방향을 3발 모두 그대로 씀
        Vector2 dir = new Vector2(facing, 0f);
        float yAim = Mathf.Clamp(PlayerCenter.y, Feet.y + 0.4f, Feet.y + 2.4f);
        from.y = yAim;
        for (int i = 0; i < volleyCount && !IsDead; i++)
        {
            BossProjectile.Fire("boss/necro-bolt", from, dir * boltSpeed, D(boltDamage), 0.4f, "boss/necro-bolt-explode", 2.2f, Color.white);
            if (i < volleyCount - 1) yield return new WaitForSeconds(volleyInterval);
        }
        yield return new WaitForSeconds(0.4f);
        PlayAnim("Idle");
        nextVolley = Time.time + volleyCooldown * CooldownMul;
        nextBolt = Mathf.Max(nextBolt, Time.time + 1f);
        busy = false;
    }

    /// 순간이동: 사라짐(blink-out) → 0.35초 → 플레이어 반대편(몰렸을 때) 또는 플레이어에게서 5 떨어진 곳(멀 때)에 나타남.
    /// 나타난 뒤 0.4초는 공격하지 않음(반격 기회·예측 가능하게).
    IEnumerator Teleport()
    {
        busy = true;
        Stop();
        var arena = ArenaX(1.5f);
        float px = player.position.x;
        float away = transform.position.x >= px ? 1f : -1f;   // 지금 보스가 있는 쪽
        float want = DistX < farTeleportDist ? px - away * 5f : px + away * 5f;   // 몰림 → 반대편, 멂 → 같은 쪽 가까이
        if (want < arena.x || want > arena.y) want = px + (want < arena.x ? 1f : -1f) * 5f;   // 화면 밖이면 반대쪽
        want = Mathf.Clamp(want, arena.x, arena.y);
        PixelVfx.Play("arcane/blink-out", Feet, 2.6f, themeColor);
        yield return new WaitForSeconds(0.2f);
        SetVisible(false);
        yield return new WaitForSeconds(0.35f);
        transform.position = new Vector3(want, transform.position.y, 0f);
        rb.position = transform.position;
        PixelVfx.Play("arcane/teleport-in", Feet, 2.6f, themeColor);
        yield return new WaitForSeconds(0.15f);
        SetVisible(true);
        FacePlayer();
        PlayAnim("Idle");
        yield return new WaitForSeconds(0.4f);
        nextTeleport = Time.time + teleportCooldown;
        nextPush = Mathf.Max(nextPush, Time.time + 0.6f);
        busy = false;
    }

    IEnumerator Push()
    {
        busy = true;
        Stop();
        FacePlayer();
        DangerCircle(BodyCenter, pushRadius, 0.3f);   // 밀쳐내기 범위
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
