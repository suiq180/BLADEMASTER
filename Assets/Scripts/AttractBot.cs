using System.Collections.Generic;
using UnityEngine;

/// 어트랙트 모드 데모용 간단한 플레이어 AI(보완목록 BT-1). <see cref="PlayerInputSource"/>로 "누른 키"를 대신 만든다.
/// 플레이어 컨트롤러·스킬보다 먼저 돌아야 같은 프레임에 입력이 읽힘 → 실행 순서 -50.
/// 행동: 가장 가까운 적에게 다가가 평타, 몰려 있으면 Q·R, 중거리면 W·E, 멀면 대시로 접근,
/// 바로 앞 적이 "!" 예고를 띄우면 가끔 대시로 빠짐, 머리 위 날개눈은 점프 공격.
[DefaultExecutionOrder(-50)]
public class AttractBot : MonoBehaviour
{
    const float ScanInterval = 0.15f, ScanRadius = 30f, TemplateMinY = 18f;
    const float MeleeRange = 1.6f, SkillPressInterval = 0.35f, DashInterval = 2.2f;

    public float Horizontal { get; private set; }

    readonly HashSet<KeyCode> pressed = new HashSet<KeyCode>();
    int pressedFrame = -1;

    PlayerController pc;
    PlayerSkillUnlocks unlocks;
    PlayerCrossSlashSkill q;
    PlayerBladeBoltSkill w;
    PlayerSlashDashSkill e;
    PlayerDualSkillsGH r;
    SpriteRenderer sprite;

    Transform target;
    float nextScan, nextSkillAt, nextDashAt, nextJumpAt;
    int nearbyCount;
    static readonly Collider2D[] Scratch = new Collider2D[64];

    public bool Pressed(KeyCode key) => pressedFrame == Time.frameCount && pressed.Contains(key);

    void Awake()
    {
        pc = GetComponent<PlayerController>();
        unlocks = GetComponent<PlayerSkillUnlocks>();
        q = GetComponent<PlayerCrossSlashSkill>();
        w = GetComponent<PlayerBladeBoltSkill>();
        e = GetComponent<PlayerSlashDashSkill>();
        r = GetComponent<PlayerDualSkillsGH>();
        sprite = GetComponent<SpriteRenderer>();
    }

    void OnDestroy()
    {
        if (PlayerInputSource.Bot == this) PlayerInputSource.Bot = null;
    }

    void Press(KeyCode k) => pressed.Add(k);

    void Update()
    {
        pressed.Clear();
        pressedFrame = Time.frameCount;
        Horizontal = 0f;
        if (!AttractMode.Active || pc == null || pc.IsDead || Time.timeScale == 0f) return;
        if (unlocks == null) unlocks = GetComponent<PlayerSkillUnlocks>();

        if (Time.time >= nextScan) { nextScan = Time.time + ScanInterval; Scan(); }

        Vector2 me = transform.position;
        if (target == null)
        {
            // 적이 없으면 경기장 가운데 쪽으로 천천히
            if (Mathf.Abs(me.x) > 2f) Horizontal = -Mathf.Sign(me.x);
            return;
        }

        Vector2 t = target.position;
        float dx = t.x - me.x, adx = Mathf.Abs(dx), dy = t.y - me.y;
        float toward = Mathf.Sign(dx);
        bool facingTarget = sprite == null || (sprite.flipX ? dx < 0f : dx > 0f);

        // 바로 앞 적이 "!"를 띄우면 40% 확률로 반대쪽으로 대시해 피함(보여 주기용)
        if (adx < 2.2f && Time.time >= nextDashAt && target.TryGetComponent<EnemyAttackTelegraph>(out var tel) && tel.IsShowing)
        {
            nextDashAt = Time.time + DashInterval;
            if (Random.value < 0.4f) { Horizontal = -toward; Press(pc.dashKey); return; }
        }

        // 이동: 근접 거리 밖이면 다가감, 안이면 멈춰서 공격(등지고 있으면 한 프레임 돌아봄)
        if (adx > MeleeRange) Horizontal = toward;
        else if (!facingTarget) Horizontal = toward;

        // 멀면 대시로 접근
        if (adx > 6f && Time.time >= nextDashAt) { nextDashAt = Time.time + DashInterval; Press(pc.dashKey); }

        // 머리 위 날개눈: 점프
        if (dy > 1.3f && adx < 2.5f && Time.time >= nextJumpAt) { nextJumpAt = Time.time + 0.6f; Press(pc.jumpKey); }

        if (adx <= MeleeRange + 0.3f && Mathf.Abs(dy) < 2.2f) Press(pc.attackKey);

        if (Time.time >= nextSkillAt && facingTarget) TryUseSkill(adx);
    }

    void TryUseSkill(float adx)
    {
        bool used = false;
        if (Ready(r, unlocks != null && unlocks.bladeStormUnlocked) && nearbyCount >= 3) { Press(r.stormSkillKey); used = true; }
        else if (Ready(q, unlocks != null && unlocks.crossSlashUnlocked) && adx < 2.6f && nearbyCount >= 1) { Press(q.skillKey); used = true; }
        else if (Ready(e, unlocks != null && unlocks.slashDashUnlocked) && adx > 2f && adx < 5f) { Press(e.skillKey); used = true; }
        else if (Ready(w, unlocks != null && unlocks.bladeBoltUnlocked) && adx > 2.5f && adx < 9f) { Press(w.skillKey); used = true; }
        if (used) nextSkillAt = Time.time + SkillPressInterval;
    }

    static bool Ready(MonoBehaviour skill, bool unlocked)
    {
        if (skill == null || !unlocked) return false;
        return skill switch
        {
            PlayerCrossSlashSkill s => s.CooldownRemaining <= 0f,
            PlayerBladeBoltSkill s => s.CooldownRemaining <= 0f,
            PlayerSlashDashSkill s => s.CooldownRemaining <= 0f,
            PlayerDualSkillsGH s => s.StormCooldownRemaining <= 0f,
            _ => false
        };
    }

    void Scan()
    {
        target = null;
        nearbyCount = 0;
        Vector2 me = transform.position;
        int n = Physics2D.OverlapCircleNonAlloc(me, ScanRadius, Scratch, pc.enemyLayer);
        float best = float.MaxValue;
        for (int i = 0; i < n; i++)
        {
            Collider2D c = Scratch[i];
            if (c == null || c.transform.position.y >= TemplateMinY) continue;   // 오프스크린 템플릿 제외
            IEnemyHealth h = EnemyDamageBridge.ResolveTarget(c.gameObject);
            if (h == null || h.IsDead || !(h is Component comp) || !comp.gameObject.activeInHierarchy) continue;
            float d = Mathf.Abs(comp.transform.position.x - me.x);
            if (d < 2.6f) nearbyCount++;
            if (d < best) { best = d; target = comp.transform; }
        }
    }
}
