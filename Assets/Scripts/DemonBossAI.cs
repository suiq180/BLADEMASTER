using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// 맵 3 최종 보스 · 대악마(Boss Demon Slime FREE, chierit, CC BY 4.0) — 주황·빨강. 맵별 몬스터·보스 기획서 §7.3.
/// 무료판 공격 애니가 Cleave 1종뿐이라 나머지 패턴은 이펙트로 만든다: 내려베기 / 화염 기둥 / 돌진.
/// 분노(40%) 후 몸에 burning-aura, 내려베기 직후 충격파(점프로 피함), 화염 기둥 3곳 → 5곳.
/// 2026-11-24 저스트회피 기획서 §4.3 — 최종 시험: 내려베기 3연속(빠른 베기 2번 → 지연 큰 내려베기), 돌진 왕복,
/// 화염구 탄막(8발, 분노 14발) 추가. 화염 기둥은 위치 패턴(저스트 불가).
public class DemonBossAI : MapBossBase
{
    [Header("내려베기")] public int cleaveDamage = 36; public float cleaveCooldown = 2.8f; public float cleaveReach = 3.5f;
    [Header("화염 기둥")] public int pillarDamage = 30; public float pillarCooldown = 7f;
    [Header("돌진")] public int chargeDamage = 28; public float chargeCooldown = 9f; public float chargeSpeed = 7f;
    [Header("분노 충격파")] public int waveDamage = 20; public float waveSpeed = 9f;
    [Header("내려베기 3연속 (§4.3)")] public float quickSlashWindup = 0.5f; public float quickSlashInterval = 0.35f; public float finisherHold = 0.3f;
    [Header("돌진 왕복")] public float chargeTurnPause = 0.5f;
    [Header("화염구 탄막")] public int fireballDamage = 22; public float fireballCooldown = 9f;
    public int fireballCount = 8; public float fireballInterval = 0.25f;
    public int fireballCountEnraged = 14; public float fireballIntervalEnraged = 0.2f;
    public float fireballWarn = 0.5f; public float fireballFallSpeed = 14f;

    static readonly Color Fire = new Color(1f, 0.55f, 0.25f);
    float nextCleave, nextPillar, nextCharge, nextFireballs;
    PixelVfxPlayer aura;

    protected override void Awake()
    {
        base.Awake();
        displayName = "대악마";
        themeColor = Fire;
        spriteFacesRight = false;
        moveSpeed = 1.6f;
        enrageHealthRatio = 0.4f;
        nextPillar = Time.time + 5f;
        nextCharge = Time.time + 8f;
        nextFireballs = Time.time + 6f;
    }

    protected override IEnumerator Intro()
    {
        // §7.3 등장: 이름 + 경고 → fire-nova(lit) + 화면 흔들림
        busy = true;
        FacePlayer();
        PlayAnim("Idle");
        SetVisible(false);
        yield return new WaitForSeconds(0.8f);
        PixelVfx.Play("explosions/fire-nova@lit", Feet + Vector3.up * 1.2f, 5f);
        Shake(0.25f, 0.4f);
        yield return new WaitForSeconds(0.15f);
        SetVisible(true);
        yield return new WaitForSeconds(0.8f);
        busy = false;
    }

    protected override IEnumerator OnEnrage()
    {
        busy = true;
        PlayAnim("Idle");
        yield return new WaitForSeconds(0.5f);
        PixelVfx.Play("explosions/fire-nova@lit", BodyCenter, 5f);
        Shake(0.2f, 0.3f);
        aura = PixelVfx.Play("status/burning-aura", Feet, 5.5f, Color.white, duration: 9999f, sortingOrder: 12, follow: transform);
        yield return new WaitForSeconds(0.4f);
        busy = false;
    }

    protected override IEnumerator Think()
    {
        float d = DistX;
        if (Time.time >= nextPillar) { yield return Pillars(); yield break; }
        if (Time.time >= nextFireballs) { yield return Fireballs(); yield break; }
        if (d >= 5f && Time.time >= nextCharge) { yield return Charge(); yield break; }
        if (d < cleaveReach && Time.time >= nextCleave) { yield return Cleave(); yield break; }
        yield return MoveToRange(0f, cleaveReach - 0.6f, 0.5f);
        yield return Idle(0.1f);
    }

    IEnumerator Cleave()
    {
        busy = true;
        Stop(); FacePlayer();
        // §4.3: 빠른 베기 2번(0.35초 간격) → 칼을 높이 든 채 멈춤 → 큰 내려베기(지연 공격). 각 판정은 한 프레임.
        yield return BlinkBody(new Color(1f, 0.35f, 0.3f), quickSlashWindup);
        for (int i = 0; i < 2 && !IsDead; i++)
        {
            if (i > 0) yield return new WaitForSeconds(quickSlashInterval);
            FacePlayer();
            PlayAnim("Attack", 2.4f);
            yield return new WaitForSeconds(0.12f);
            Vector3 qtip = Front(cleaveReach * 0.7f, 0.6f);
            PixelVfx.Play("fire/fireball-impact", qtip, 2.0f, Color.white, flipX: facing < 0);
            if (HitPlayerBox(Front(cleaveReach * 0.4f, 1.0f), new Vector2(cleaveReach * 0.8f, 2.0f), D(cleaveDamage)))
                PixelVfx.Play("impacts/hit-spark", PlayerCenter, 2f, Fire);
        }
        if (IsDead) yield break;
        yield return new WaitForSeconds(finisherHold);
        FacePlayer();
        // 큰 내려베기 범위 전조(판정까지 약 0.65초) + 분노면 양옆으로 나갈 충격파 줄
        float finisherWarn = 6f / 12f + 0.15f + 3f / 12f;
        DangerBox(Front(cleaveReach * 0.5f, 1.0f), new Vector2(cleaveReach, 2.0f), finisherWarn);
        if (IsEnraged)
        {
            var arenaW = ArenaX(0f);
            float tipX = Front(cleaveReach * 0.85f, 0f).x, y = transform.position.y + 0.35f;
            DangerBox(new Vector2((arenaW.x + tipX) * 0.5f, y), new Vector2(Mathf.Abs(tipX - arenaW.x), 0.7f), finisherWarn);
            DangerBox(new Vector2((arenaW.y + tipX) * 0.5f, y), new Vector2(Mathf.Abs(arenaW.y - tipX), 0.7f), finisherWarn);
        }
        PlayAnim("Attack");
        // 큰 내려베기: Cleave 1~6프레임 → 멈춤 + 붉은 깜빡임(예고) → 10번째 프레임 판정(12fps).
        // 빠른 베기 뒤 0.3초 + 들어 올림 0.5초 ≈ 0.65초 뒤 판정 → 급하게 누르면 저스트 구간이 먼저 끝남.
        yield return new WaitForSeconds(6f / 12f);
        anim.speed = 0f;
        yield return BlinkBody(new Color(1f, 0.35f, 0.3f), 0.15f);
        anim.speed = 1f;
        yield return new WaitForSeconds(3f / 12f);
        Vector3 tip = Front(cleaveReach * 0.85f, 0.2f);
        PixelVfx.Play("fire/fireball-impact", tip + Vector3.up * 0.4f, 2.8f, Color.white, flipX: facing < 0);
        PixelVfx.Play("impacts/shockwave-ring", tip, 3f, Fire);
        Shake(0.12f, 0.15f);
        if (HitPlayerBox(Front(cleaveReach * 0.5f, 1.0f), new Vector2(cleaveReach, 2.0f), D(cleaveDamage)))
            PixelVfx.Play("impacts/hit-spark", PlayerCenter, 2f, Fire);
        if (IsEnraged) StartCoroutine(Shockwaves(tip.x));
        yield return new WaitForSeconds(Mathf.Max(0.1f, ClipLength("Attack") - 9f / 12f));
        PlayAnim("Idle");
        nextCleave = Time.time + cleaveCooldown * CooldownMul;
        busy = false;
    }

    /// 분노: 내려베기 직후 바닥을 따라 양쪽으로 나가는 충격파(낮아서 점프로 피함).
    IEnumerator Shockwaves(float originX)
    {
        float y = transform.position.y;
        var waves = new List<(PixelVfxPlayer fx, float dir, bool hit)>
        {
            (PixelVfx.Play("lucifer/wave-big-left", new Vector3(originX, y, 0f), 3f, Color.white, duration: 3f), -1f, false),
            (PixelVfx.Play("lucifer/wave-big-right", new Vector3(originX, y, 0f), 3f, Color.white, duration: 3f), 1f, false),
        };
        var arena = ArenaX(-1f);
        for (float t = 0f; t < 3f; t += Time.deltaTime)
        {
            bool any = false;
            for (int i = 0; i < waves.Count; i++)
            {
                var w = waves[i];
                if (w.fx == null || !w.fx.IsPlaying) continue;
                any = true;
                var p = w.fx.transform.position + new Vector3(w.dir * waveSpeed * Time.deltaTime, 0f, 0f);
                w.fx.transform.position = p;
                if (!w.hit && HitPlayerBox(new Vector2(p.x, y + 0.35f), new Vector2(0.8f, 0.7f), D(waveDamage))) w.hit = true;
                if (p.x < arena.x || p.x > arena.y) w.fx.Stop();
                waves[i] = w;
            }
            if (!any) break;
            yield return null;
        }
    }

    IEnumerator Pillars()
    {
        busy = true;
        Stop(); FacePlayer();
        PlayAnim("Idle");
        float px = player.position.x;
        float[] offs = IsEnraged ? new[] { 0f, -2.5f, 2.5f, -5f, 5f } : new[] { 0f, -2.5f, 2.5f };
        var arena = ArenaX(0.5f);
        float groundY = transform.position.y;
        var spots = new List<Vector3>();
        foreach (float o in offs) spots.Add(new Vector3(Mathf.Clamp(px + o, arena.x, arena.y), groundY, 0f));
        // 예고: 바닥에 ground-flames(반복) 0.8초
        foreach (var s in spots)
        {
            PixelVfx.Play("fire/ground-flames", s, 2.6f, Color.white, duration: 0.8f);
            DangerBox(new Vector2(s.x, s.y + 1.6f), new Vector2(0.9f, 3.2f), 0.8f + 0.25f);   // 기둥 판정 자리
        }
        yield return new WaitForSeconds(0.8f);
        foreach (var s in spots)
        {
            var spot = s;
            bool hit = false;
            void Check() { if (!hit && !IsDead && HitPlayerBox(new Vector2(spot.x, spot.y + 1.6f), new Vector2(0.9f, 3.2f), D(pillarDamage), HitKind.Hazard)) hit = true; }   // [위]
            // 불길이 가장 높은 5~12프레임만 판정
            var fx = PixelVfx.Play("fire/fire-pillar", spot, 2.8f);
            fx?.OnFrame(4, Check).OnFrame(7, Check).OnFrame(10, Check);
        }
        Shake(0.08f, 0.3f);
        yield return new WaitForSeconds(1.2f);
        nextPillar = Time.time + pillarCooldown * CooldownMul;
        busy = false;
    }

    IEnumerator Charge()
    {
        busy = true;
        Stop(); FacePlayer();
        float dir = DirToPlayer;
        // 예고 0.6초: 몸 붉은 깜빡임 + 발밑 dash-dust
        PixelVfx.Play("smoke/dash-dust", Feet, 3f, Color.white, flipX: dir < 0);
        ChargeLane(dir, 0.6f);
        yield return BlinkBody(new Color(1f, 0.35f, 0.3f), 0.6f);
        var arena = ArenaX(0.8f);
        // §4.3: 왕복 — 화면 끝에서 0.5초 멈췄다가 반대로 한 번 더. 몸통을 저스트로 뚫고 지나가는 게 정답.
        for (int leg = 0; leg < 2 && !IsDead; leg++)
        {
            if (leg == 1)
            {
                Stop();
                PlayAnim("Idle");
                dir = -dir;
                Face(dir);
                PixelVfx.Play("smoke/dash-dust", Feet, 3f, Color.white, flipX: dir < 0);
                ChargeLane(dir, chargeTurnPause);
                yield return BlinkBody(new Color(1f, 0.35f, 0.3f), chargeTurnPause);
            }
            PlayAnim("Walk", 1.8f);
            bool hit = false;
            float nextDust = 0f;
            for (float t = 0f; t < 2.5f; t += Time.fixedDeltaTime)
            {
                if ((dir > 0 && transform.position.x >= arena.y) || (dir < 0 && transform.position.x <= arena.x)) break;
                rb.linearVelocity = new Vector2(dir * chargeSpeed, rb.linearVelocity.y);
                if (t >= nextDust) { PixelVfx.Play("smoke/dash-dust", Feet, 2.5f, Color.white, flipX: dir < 0); nextDust = t + 0.2f; }
                if (!hit && HitPlayerBox(BodyCenter, body != null ? (Vector2)body.bounds.size : new Vector2(2f, 3f), D(chargeDamage)))
                {
                    hit = true;
                    PixelVfx.Play("fire/fireball-impact", PlayerCenter, 2.5f, Color.white, flipX: dir < 0);
                    PushPlayer(dir, 3f);
                }
                yield return new WaitForFixedUpdate();
            }
        }
        Stop();
        PlayAnim("Idle");
        yield return new WaitForSeconds(0.6f);
        nextCharge = Time.time + chargeCooldown * CooldownMul;
        busy = false;
    }

    /// 화염구 탄막(§4.3 신규): 손을 들고(0.5초 예고) 화염구를 위로 뿌린 뒤, 0.25초 간격으로 플레이어 머리 위에서 떨어뜨림.
    /// 떨어질 자리에 0.5초 예고 원. 분노 때 14발·0.2초 간격. 하나씩 저스트로 받거나 옆으로 피함.
    IEnumerator Fireballs()
    {
        busy = true;
        Stop(); FacePlayer();
        PlayAnim("Idle");
        PixelVfx.Play("explosions/fire-nova", BodyTopPoint(), 2.2f);
        yield return BlinkBody(new Color(1f, 0.6f, 0.3f), 0.5f);
        int count = IsEnraged ? fireballCountEnraged : fireballCount;
        float interval = IsEnraged ? fireballIntervalEnraged : fireballInterval;
        float groundY = transform.position.y;
        for (int i = 0; i < count && !IsDead && player != null; i++)
        {
            float x = player.position.x + Random.Range(-0.8f, 0.8f);
            StartCoroutine(DropFireball(new Vector3(x, groundY, 0f)));
            yield return new WaitForSeconds(interval);
        }
        yield return new WaitForSeconds(0.6f);
        nextFireballs = Time.time + fireballCooldown * CooldownMul;
        busy = false;
    }

    Vector3 BodyTopPoint() => new Vector3(transform.position.x, BodyTop + 0.3f, 0f);

    IEnumerator DropFireball(Vector3 groundSpot)
    {
        // 예고 원: 떨어질 자리 바닥에 작은 불꽃(반복) fireballWarn초
        PixelVfx.Play("fire/ground-flames", groundSpot, 1.6f, Color.white, duration: fireballWarn);
        // 예고가 끝나는 순간 머리 높이(바닥 + 1.2)에 닿도록 위에서 출발
        float drop = 7f;
        float travel = drop / Mathf.Max(1f, fireballFallSpeed);
        yield return new WaitForSeconds(Mathf.Max(0f, fireballWarn - travel));
        if (IsDead) yield break;
        var from = new Vector3(groundSpot.x, groundSpot.y + 1.2f + drop, 0f);
        BossProjectile.Fire("projectiles/fireball-flight", from, new Vector2(0f, -fireballFallSpeed), D(fireballDamage), 0.45f,
            "fire/fireball-impact", 2.2f, Color.white, flipForLeft: false, life: (drop + 1.2f) / Mathf.Max(1f, fireballFallSpeed));   // 바닥에 닿으면 터짐
    }

    /// 돌진 경로(보스 위치 → 화면 끝, 몸 높이) 전조.
    void ChargeLane(float dir, float seconds)
    {
        var arena = ArenaX(0.8f);
        float end = dir > 0 ? arena.y : arena.x;
        Vector2 size = body != null ? (Vector2)body.bounds.size : new Vector2(2f, 3f);
        float x0 = transform.position.x;
        DangerBox(new Vector2((x0 + end) * 0.5f, BodyCenter.y), new Vector2(Mathf.Abs(end - x0) + size.x, size.y), seconds);
    }

    protected override void OnDeathFx()
    {
        if (aura != null) aura.Stop();
        StartCoroutine(DeathSequence());
    }

    IEnumerator DeathSequence()
    {
        // Death 22프레임 동안 몸 여기저기 big-explosion 3번(0.6초 간격) → 마지막에 lava-burst(lit)
        var b = body != null && body.enabled ? body.bounds : new Bounds(transform.position + Vector3.up * 1.5f, new Vector3(2f, 3f, 0f));
        for (int i = 0; i < 3; i++)
        {
            var p = new Vector3(Random.Range(b.min.x, b.max.x), Random.Range(b.min.y, b.max.y), 0f);
            PixelVfx.Play("explosions/big-explosion@lit", p, 2.5f);
            Shake(0.12f, 0.15f);
            yield return new WaitForSeconds(0.6f);
        }
        PixelVfx.Play("fire/lava-burst@lit", transform.position, 4f);
    }
}
