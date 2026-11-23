using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// 맵 3 최종 보스 · 대악마(Boss Demon Slime FREE, chierit, CC BY 4.0) — 주황·빨강. 맵별 몬스터·보스 기획서 §7.3.
/// 무료판 공격 애니가 Cleave 1종뿐이라 나머지 패턴은 이펙트로 만든다: 내려베기 / 화염 기둥 / 돌진.
/// 분노(40%) 후 몸에 burning-aura, 내려베기 직후 충격파(점프로 피함), 화염 기둥 3곳 → 5곳.
public class DemonBossAI : MapBossBase
{
    [Header("내려베기")] public int cleaveDamage = 36; public float cleaveCooldown = 2.8f; public float cleaveReach = 3.5f;
    [Header("화염 기둥")] public int pillarDamage = 30; public float pillarCooldown = 7f;
    [Header("돌진")] public int chargeDamage = 28; public float chargeCooldown = 9f; public float chargeSpeed = 7f;
    [Header("분노 충격파")] public int waveDamage = 20; public float waveSpeed = 9f;

    static readonly Color Fire = new Color(1f, 0.55f, 0.25f);
    float nextCleave, nextPillar, nextCharge;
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
        if (d >= 5f && Time.time >= nextCharge) { yield return Charge(); yield break; }
        if (d < cleaveReach && Time.time >= nextCleave) { yield return Cleave(); yield break; }
        yield return MoveToRange(0f, cleaveReach - 0.6f, 0.5f);
        yield return Idle(0.1f);
    }

    IEnumerator Cleave()
    {
        busy = true;
        Stop(); FacePlayer();
        PlayAnim("Attack");
        // Cleave 1~6프레임에서 0.5초 멈춤 + 몸 붉은 깜빡임(예고) → 10번째 프레임 판정(12fps)
        yield return new WaitForSeconds(6f / 12f);
        anim.speed = 0f;
        yield return BlinkBody(new Color(1f, 0.35f, 0.3f), 0.5f);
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
        foreach (var s in spots) PixelVfx.Play("fire/ground-flames", s, 2.6f, Color.white, duration: 0.8f);
        yield return new WaitForSeconds(0.8f);
        foreach (var s in spots)
        {
            var spot = s;
            bool hit = false;
            void Check() { if (!hit && !IsDead && HitPlayerBox(new Vector2(spot.x, spot.y + 1.6f), new Vector2(0.9f, 3.2f), D(pillarDamage))) hit = true; }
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
        yield return BlinkBody(new Color(1f, 0.35f, 0.3f), 0.6f);
        PlayAnim("Walk", 1.8f);
        var arena = ArenaX(0.8f);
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
        Stop();
        PlayAnim("Idle");
        yield return new WaitForSeconds(0.6f);
        nextCharge = Time.time + chargeCooldown * CooldownMul;
        busy = false;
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
