using System.Collections;
using UnityEngine;

/// 맵 2 보스 · 그림자 마법사(Evil Wizard 2) — 남보라. 맵별 몬스터·보스 기획서 §7.2.
/// "어디서 튀어나올지 모르는 그림자": 그림자 손 / 그림자 내려치기 / 그림자 촉수 / 그림자탄 / 순간이동.
/// 분노(50%) 후 촉수 3곳 → 5곳, 순간이동 쿨 8 → 5초.
public class ShadowWizardBossAI : MapBossBase
{
    [Header("그림자 손")] public int handDamage = 22; public float handCooldown = 2.2f;
    [Header("그림자 내려치기")] public int slamDamage = 40; public float slamCooldown = 5f;
    [Header("그림자 촉수")] public int tendrilDamage = 26; public float tendrilCooldown = 7f;
    [Header("그림자탄")] public int boltDamage = 18; public float boltCooldown = 3f; public float boltSpeed = 8f;
    [Header("순간이동")] public float blinkCooldown = 8f; public float blinkCooldownEnraged = 5f;

    float nextHand, nextSlam, nextTendril, nextBolt, nextBlink;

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
        if (Time.time >= nextBlink && d < 5f) { yield return Blink(); yield break; }
        if (Time.time >= nextTendril) { yield return Tendrils(); yield break; }
        if (d < 2.5f && Time.time >= nextSlam) { yield return Slam(); yield break; }
        if (d < 3f && Time.time >= nextHand) { yield return Hand(); yield break; }
        if (d >= 6f && Time.time >= nextBolt) { yield return Bolt(); yield break; }
        yield return MoveToRange(0f, 2.4f, 0.5f);
        yield return Idle(0.1f);
    }

    IEnumerator Hand()
    {
        busy = true;
        Stop(); FacePlayer();
        PlayAnim("Attack");
        // Attack1 1~3프레임 예고 → 4~6프레임 손(10fps)
        yield return new WaitForSeconds(0.3f);
        Vector2 center = Front(1.6f, 0.8f);
        if (HitPlayerBox(center, new Vector2(3.0f, 1.6f), D(handDamage)))
            PixelVfx.Play("melee/shadow-claw", PlayerCenter, 2.4f, themeColor);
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
        if (!IsDead && HitPlayerCircle(spot + Vector3.up * 0.6f, 0.8f, D(tendrilDamage)))
            PixelVfx.Play("impacts/hit-spark", PlayerCenter, 2f, themeColor);
    }

    IEnumerator Bolt()
    {
        busy = true;
        Stop(); FacePlayer();
        yield return BlinkBody(themeColor, 0.3f);   // 0.3초 손에 빛
        PlayAnim("Attack");
        yield return new WaitForSeconds(0.25f);
        Vector3 from = Front(1.0f, 1.0f);
        Vector2 v = new Vector2(facing * boltSpeed, 0f);
        BossProjectile.Fire("shadow/shadow-bolt", from, v, D(boltDamage), 0.5f, "impacts/hit-spark", 2.2f, themeColor);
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
        yield return new WaitForSeconds(0.5f);   // 나타난 뒤 0.5초는 공격 안 함(반격 기회)
        nextBlink = Time.time + (IsEnraged ? blinkCooldownEnraged : blinkCooldown);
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
