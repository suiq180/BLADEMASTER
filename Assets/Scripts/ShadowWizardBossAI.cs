using System.Collections;
using UnityEngine;

/// 맵 2 보스 · 그림자 마법사(Evil Wizard 2) — 남보라. 맵별 몬스터·보스 기획서 §7.2.
/// "어디서 튀어나올지 모르는 그림자": 그림자 손 / 그림자 내려치기 / 그림자 촉수 / 그림자탄 / 순간이동.
/// 분노(50%) 후 촉수 3곳 → 5곳, 순간이동 쿨 8 → 5초.
/// 2026-11-24 저스트회피 기획서 §4.2 — 연타와 기습: 그림자 손 3연타(마지막은 지연 공격), 그림자탄 5발 연사,
/// 순간이동 후 0.4초 예고 → 등 뒤 베기, 분노 시 그림자탄 원형 탄막(12방향 × 2바퀴). 촉수는 위치 패턴(저스트 불가).
public class ShadowWizardBossAI : MapBossBase
{
    [Header("그림자 손")] public int handDamage = 22; public float handCooldown = 2.2f;
    [Header("그림자 내려치기")] public int slamDamage = 40; public float slamCooldown = 5f;
    [Header("그림자 촉수")] public int tendrilDamage = 26; public float tendrilCooldown = 7f;
    [Header("그림자탄")] public int boltDamage = 18; public float boltCooldown = 3f; public float boltSpeed = 8f;
    [Header("순간이동")] public float blinkCooldown = 8f; public float blinkCooldownEnraged = 5f;
    [Header("저스트 회피 패턴 (§4.2)")]
    [Tooltip("그림자 손 3연타 예고: 손 → 손 → 큰 손(지연)")] public float[] handWindups = { 0.4f, 0.4f, 0.6f };
    public int boltBurst = 5; public float boltBurstInterval = 0.3f;
    public float blinkStrikeWindup = 0.4f;
    [Header("분노 · 원형 탄막")] public float ringCooldown = 8f; public int ringDirections = 12; public float ringSpeed = 6f;

    float nextHand, nextSlam, nextTendril, nextBolt, nextBlink, nextRing;

    protected override void Awake()
    {
        base.Awake();
        displayName = "그림자 마법사";
        themeColor = new Color(0.55f, 0.45f, 1f);
        spriteFacesRight = true;
        moveSpeed = 2.4f;
        enrageHealthRatio = 0.5f;
        nextTendril = Time.time + 4f;
        nextBlink = Time.time + 6f;
        nextRing = Time.time + 2f;
    }

    protected override IEnumerator Intro()
    {
        // §7.2 등장: 위에서 Fall 애니로 내려와 착지 + void-implosion(lit)
        busy = true;
        float landY = transform.position.y;
        transform.position += Vector3.up * 6f;
        rb.bodyType = RigidbodyType2D.Kinematic;
        FacePlayer();
        PlayAnim("Fall");
        for (float t = 0f; t < 0.6f; t += Time.deltaTime)
        {
            transform.position = new Vector3(transform.position.x, Mathf.Lerp(landY + 6f, landY, t / 0.6f), 0f);
            yield return null;
        }
        transform.position = new Vector3(transform.position.x, landY, 0f);
        rb.bodyType = RigidbodyType2D.Dynamic;
        PixelVfx.Play("shadow/void-implosion@lit", BodyCenter, 3.5f, themeColor);
        Shake(0.12f, 0.2f);
        PlayAnim("Idle");
        yield return new WaitForSeconds(0.6f);
        busy = false;
    }

    protected override IEnumerator OnEnrage()
    {
        busy = true;
        PlayAnim("Idle");
        PixelVfx.Play("shadow/void-implosion@lit", BodyCenter, 4.5f, themeColor);
        Shake(0.15f, 0.25f);
        yield return new WaitForSeconds(0.6f);
        busy = false;
    }

    protected override IEnumerator Think()
    {
        float d = DistX;
        if (IsEnraged && Time.time >= nextRing) { yield return RingBarrage(); yield break; }
        if (Time.time >= nextBlink && d < 5f) { yield return Blink(); yield break; }
        if (Time.time >= nextTendril) { yield return Tendrils(); yield break; }
        if (d < 2.5f && Time.time >= nextSlam) { yield return Slam(); yield break; }
        if (d < 3f && Time.time >= nextHand) { yield return Hand(); yield break; }
        if (d >= 6f && Time.time >= nextBolt) { yield return Bolt(); yield break; }
        yield return MoveToRange(0f, 2.4f, 0.5f);
        yield return Idle(0.1f);
    }

    /// 그림자 손 3연타: 손 → 손 → (0.2초 더 멈춘 뒤) 큰 손. 마지막 한 방이 지연 공격이라 급하게 누르면 맞는다.
    /// 판정은 각 타 한 프레임(저스트 구간이 끝난 뒤 다시 맞지 않게).
    IEnumerator Hand()
    {
        busy = true;
        Stop(); FacePlayer();
        int hits = handWindups != null && handWindups.Length > 0 ? handWindups.Length : 1;
        for (int i = 0; i < hits && !IsDead; i++)
        {
            bool big = i == hits - 1 && hits > 1;
            FacePlayer();
            PlayAnim("Attack");
            anim.speed = 0f;   // 손을 뻗기 전 자세에서 멈춰 예고(박자를 매번 같게)
            if (big)
            {
                DangerBox(Front(1.8f, 0.8f), new Vector2(3.6f, 2.0f), handWindups[i]);   // 큰 손(지연) 범위
                yield return BlinkBody(themeColor, handWindups[i]);
            }
            else yield return new WaitForSeconds(handWindups[i]);
            anim.speed = 1f;
            Vector2 center = Front(big ? 1.8f : 1.6f, 0.8f);
            Vector2 size = big ? new Vector2(3.6f, 2.0f) : new Vector2(3.0f, 1.6f);
            PixelVfx.Play("melee/shadow-claw", (Vector3)center, big ? 3.0f : 2.2f, themeColor);
            if (HitPlayerBox(center, size, D(handDamage)))
                PixelVfx.Play("impacts/hit-spark", PlayerCenter, 2f, themeColor);
            yield return new WaitForSeconds(0.15f);
        }
        yield return new WaitForSeconds(Mathf.Max(0.1f, ClipLength("Attack") - 0.3f));
        PlayAnim("Idle");
        nextHand = Time.time + handCooldown * CooldownMul;
        busy = false;
    }

    IEnumerator Slam()
    {
        busy = true;
        Stop(); FacePlayer();
        // 예고: 판정 범위(앞뒤 2.0) 바닥에 rune-trap 2개 0.6초
        PixelVfx.Play("arcane/rune-trap", Feet + new Vector3(1.1f, 0.05f, 0f), 2.6f, themeColor);
        PixelVfx.Play("arcane/rune-trap", Feet + new Vector3(-1.1f, 0.05f, 0f), 2.6f, themeColor);
        DangerBox(Feet + Vector3.up * 0.8f, new Vector2(4.0f, 1.6f), 0.6f + 0.4f);   // 내려치기 판정 자리
        yield return new WaitForSeconds(0.6f);
        PlayAnim("Attack2");
        yield return new WaitForSeconds(0.4f);   // 5번째 프레임
        PixelVfx.Play("impacts/ground-slam", Feet + Vector3.up * 0.05f, 2.6f, themeColor);
        Shake(0.1f, 0.15f);
        HitPlayerBox(Feet + Vector3.up * 0.8f, new Vector2(4.0f, 1.6f), D(slamDamage));
        yield return new WaitForSeconds(Mathf.Max(0.1f, ClipLength("Attack2") - 0.4f));
        PlayAnim("Idle");
        nextSlam = Time.time + slamCooldown * CooldownMul;
        busy = false;
    }

    IEnumerator Tendrils()
    {
        busy = true;
        Stop(); FacePlayer();
        PlayAnim("Attack2", 0.6f);
        float px = player.position.x;
        float[] offs = IsEnraged ? new[] { 0f, -2.5f, 2.5f, -5f, 5f } : new[] { 0f, -2.5f, 2.5f };
        var arena = ArenaX(0.5f);
        float groundY = transform.position.y;
        foreach (float o in offs)
        {
            var spot = new Vector3(Mathf.Clamp(px + o, arena.x, arena.y), groundY, 0f);
            // 1~4프레임(바닥에 그림자가 번짐) 뒤 0.4초 멈췄다가 솟음 → 판정은 5번째 프레임부터 한 번
            var fx = PixelVfx.Play("shadow/shadow-tendrils", spot, 2.4f, themeColor);
            DangerCircle(spot + Vector3.up * 0.6f, 0.8f, 0.75f);   // 촉수 판정 자리(솟기 직전까지)
            if (fx == null) continue;
            fx.OnFrame(4, () => StartCoroutine(TendrilHold(fx, spot)));
        }
        yield return new WaitForSeconds(1.4f);
        PlayAnim("Idle");
        nextTendril = Time.time + tendrilCooldown * CooldownMul;
        busy = false;
    }

    IEnumerator TendrilHold(PixelVfxPlayer fx, Vector3 spot)
    {
        // 재생기를 잠깐 멈춰 예고 시간 확보(0.4초)
        if (fx != null) fx.enabled = false;
        yield return new WaitForSeconds(0.4f);
        if (fx != null) fx.enabled = true;
        if (!IsDead && HitPlayerCircle(spot + Vector3.up * 0.6f, 0.8f, D(tendrilDamage), HitKind.Hazard))   // [위] 바닥에서 솟는 범위
            PixelVfx.Play("impacts/hit-spark", PlayerCenter, 2f, themeColor);
    }

    IEnumerator Bolt()
    {
        busy = true;
        Stop(); FacePlayer();
        yield return BlinkBody(themeColor, 0.3f);   // 0.3초 손에 빛
        PlayAnim("Attack");
        yield return new WaitForSeconds(0.25f);
        // §4.2: 1발 → 5발 연사(0.3초 간격, 매번 플레이어 조준). 한 발씩 저스트로 받으면 스태미나가 계속 참
        for (int i = 0; i < Mathf.Max(1, boltBurst) && !IsDead && player != null; i++)
        {
            FacePlayer();
            Vector3 from = Front(1.0f, 1.0f);
            Vector2 aim = ((Vector2)(PlayerCenter - from)).normalized;
            if (aim.sqrMagnitude < 0.01f) aim = new Vector2(facing, 0f);
            BossProjectile.Fire("shadow/shadow-bolt", from, aim * boltSpeed, D(boltDamage), 0.5f, "impacts/hit-spark", 2.2f, themeColor);
            if (i < boltBurst - 1) yield return new WaitForSeconds(boltBurstInterval);
        }
        yield return new WaitForSeconds(0.5f);
        PlayAnim("Idle");
        nextBolt = Time.time + boltCooldown * CooldownMul;
        busy = false;
    }

    IEnumerator Blink()
    {
        busy = true;
        Stop();
        PixelVfx.Play("arcane/blink-out", Feet, 2.6f, themeColor);
        yield return new WaitForSeconds(0.25f);
        SetVisible(false);
        yield return new WaitForSeconds(0.4f);
        // 플레이어 뒤 3.0에 나타남(화면 밖이면 반대편)
        var arena = ArenaX();
        float behind = player.position.x - DirToPlayerFromPlayerFacing() * 3f;
        if (behind < arena.x || behind > arena.y) behind = player.position.x + DirToPlayerFromPlayerFacing() * 3f;
        transform.position = new Vector3(Mathf.Clamp(behind, arena.x, arena.y), transform.position.y, 0f);
        rb.position = transform.position;
        PixelVfx.Play("arcane/teleport-in", Feet, 2.6f, themeColor);
        yield return new WaitForSeconds(0.2f);
        SetVisible(true);
        FacePlayer();
        PlayAnim("Idle");
        // §4.2: 나타난 뒤 0.4초 예고(몸 흰색 깜빡) → 등 뒤 베기 1회. 기습을 저스트로 받으면 바로 반격 기회
        yield return BlinkBody(Color.white, blinkStrikeWindup);
        if (!IsDead)
        {
            FacePlayer();
            PlayAnim("Attack");
            Vector2 center = Front(1.4f, 0.8f);
            PixelVfx.Play("melee/shadow-claw", (Vector3)center, 2.4f, themeColor);
            if (HitPlayerBox(center, new Vector2(2.6f, 1.6f), D(handDamage)))
                PixelVfx.Play("impacts/hit-spark", PlayerCenter, 2f, themeColor);
            yield return new WaitForSeconds(0.5f);
            PlayAnim("Idle");
        }
        nextBlink = Time.time + (IsEnraged ? blinkCooldownEnraged : blinkCooldown);
        busy = false;
    }

    /// 분노 · 그림자탄 원형 탄막(§4.2): 0.7초 예고 → 보스 중심 12방향 2바퀴(두 번째는 15° 틀어서, 0.6초 간격).
    /// 위·아래 탄은 점프로, 플레이어 쪽 탄은 저스트로.
    IEnumerator RingBarrage()
    {
        busy = true;
        Stop(); FacePlayer();
        PlayAnim("Attack2");
        anim.speed = 0f;
        PixelVfx.Play("arcane/magic-circle", BodyCenter, 3f, themeColor, duration: 0.7f);
        yield return BlinkBody(themeColor, 0.7f);
        anim.speed = 1f;
        int n = Mathf.Max(4, ringDirections);
        for (int ring = 0; ring < 2 && !IsDead; ring++)
        {
            float offset = ring == 0 ? 0f : 180f / n;   // 12방향이면 15°
            for (int i = 0; i < n; i++)
            {
                float a = (360f / n * i + offset) * Mathf.Deg2Rad;
                var v = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * ringSpeed;
                BossProjectile.Fire("shadow/shadow-bolt", BodyCenter, v, D(boltDamage), 0.45f, "impacts/hit-spark", 2.0f, themeColor);
            }
            if (ring == 0) yield return new WaitForSeconds(0.6f);
        }
        yield return new WaitForSeconds(0.6f);
        PlayAnim("Idle");
        nextRing = Time.time + ringCooldown;
        busy = false;
    }

    /// 플레이어가 바라보는 방향(+1 오른쪽). 그쪽의 반대가 "뒤".
    float DirToPlayerFromPlayerFacing()
    {
        if (player == null) return 1f;
        var psr = player.GetComponentInChildren<SpriteRenderer>();
        float s = Mathf.Sign(player.localScale.x);
        if (psr != null && psr.flipX) s = -s;
        return s;
    }

    protected override void OnDeathFx() => PixelVfx.Play("explosions/implosion@lit", BodyCenter, 3.5f, themeColor);
}
