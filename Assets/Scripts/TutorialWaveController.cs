using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 튜토리얼 런(GATE S-3, 2026-10-28). 타이틀 → (첫 실행이면) 튜토리얼 → 스테이지 선택 순서.
/// 이동 → 점프 → 평타(더미 처치) → 대시 → 저스트 회피 → 레벨업 3택(2회, 두 번째에 스킬 Q) → Q 스킬 → 콤보 낙인(Q→W) → 물약 → 진짜 적 1마리 → 보스 열화판.
/// 각 단계를 해내야 다음 안내로 넘어간다. StageManager가 튜토리얼 런(RunSessionState.TutorialRun)의 1웨이브에서 생성.
/// 끝나면 완료를 저장하고 스테이지 선택으로 이동. 도중에 죽거나 재시작하면 튜토리얼을 처음부터 다시 한다.
/// </summary>
public class TutorialWaveController : MonoBehaviour
{
    public const string PrefKeyDone = "BM_TutorialDone";
    public const string StageSelectSceneName = "StageSelectScene";
    const int StepCount = 11;

    const float MoveDistanceGoal = 3f;
    const float JumpHeightGoal = 0.6f;
    const float StepCompleteHold = 0.9f;
    const float BossMultiplier = 1f / 3f;
    const float FinishHoldSeconds = 2.5f;

    StageManager stageManager;
    PlayerController player;
    GameObject uiRoot;
    GameObject guideBox;
    Text stepText;
    Text bodyText;
    readonly List<GameObject> spawned = new List<GameObject>();

    public static bool IsDone => PlayerPrefs.GetInt(PrefKeyDone, 0) == 1;

    public static bool ShouldRun => RunSessionState.TutorialRun && !SkillTestSession.FreezeWaveProgression;

    public static void MarkDone()
    {
        PlayerPrefs.SetInt(PrefKeyDone, 1);
        PlayerPrefs.Save();
    }

    public static TutorialWaveController Begin(StageManager owner)
    {
        var go = new GameObject("[TutorialWave]");
        var ctrl = go.AddComponent<TutorialWaveController>();
        ctrl.stageManager = owner;
        return ctrl;
    }

    void Start()
    {
        player = ResolvePlayer();
        BuildUi();
        StartCoroutine(CoRun());
    }

    PlayerController ResolvePlayer()
    {
        if (stageManager != null && stageManager.player != null &&
            stageManager.player.TryGetComponent(out PlayerController pc))
            return pc;
        return FindAnyObjectByType<PlayerController>();
    }

    const string Sub = "<size=24><color=#9FB3C8>";
    const string SubEnd = "</color></size>";

    IEnumerator CoRun()
    {
        // 1. 이동
        Show(1, "← → 방향키로 이동해 보세요");
        float lastX = player.transform.position.x;
        float moved = 0f;
        while (moved < MoveDistanceGoal)
        {
            float x = player.transform.position.x;
            moved += Mathf.Abs(x - lastX);
            lastX = x;
            yield return null;
        }
        yield return CoStepDone();

        // 2. 점프
        Show(2, $"<b>Space</b> 키로 점프해 보세요\n{Sub}두 번 누르면 공중에서 한 번 더 뛰어요{SubEnd}");
        float groundY = player.transform.position.y;
        while (player.transform.position.y < groundY + JumpHeightGoal)
            yield return null;
        yield return CoStepDone();

        // 3. 평타
        Show(3, $"<b>A</b> 키로 평타! 연습용 더미를 쓰러뜨리세요\n{Sub}더미는 공격하지 않아요{SubEnd}");
        yield return CoWaitDead(Spawn(true));
        yield return CoStepDone();

        // 4. 대시
        Show(4, $"<b>Shift</b> 키로 대시해 보세요\n{Sub}대시로 적의 공격을 피할 수 있어요{SubEnd}");
        while (!player.IsDashing)
            yield return null;
        yield return CoStepDone();

        // 5. 저스트 회피(저스트회피 기획서 §5) — 느린 탄 3발씩, 한 번 성공하면 다음으로. 실패해도 계속 쏴 줌(피해 없음).
        Show(5, $"탄이 몸에 닿기 <b>직전</b>에 <b>Shift</b>! = 저스트 회피\n{Sub}성공하면 스태미나가 차고 바로 다시 대시할 수 있어요. 너무 일찍 누르면 맞아요{SubEnd}");
        yield return CoJustDodgePractice();
        yield return CoStepDone();

        // 6. 레벨업 3택 2회 — 실제 게임처럼 레벨 2는 스탯, 레벨 3은 첫 스킬(교차 베기 Q)이 확정으로 나온다.
        Show(6, $"레벨업! 보상 3개 중 하나를 고르세요\n{Sub}두 번째 선택에서는 스킬 '교차 베기'를 골라 보세요{SubEnd}");
        RunLevelState.AddXp(Mathf.Max(1, RunLevelState.XpToNext - RunLevelState.XpIntoLevel));
        RunLevelState.AddXp(Mathf.Max(1, RunLevelState.XpToNext - RunLevelState.XpIntoLevel));
        float waitStart = Time.unscaledTime;
        while (!IsSelecting() && Time.unscaledTime - waitStart < 1f)
            yield return null;
        while (IsSelecting() || RunLevelState.PendingLevelUps > 0)
            yield return null;
        EnsureCrossSlashUnlocked();
        yield return CoStepDone();

        // 7. 스킬 Q
        Show(7, $"<b>Q</b> 키로 스킬 '교차 베기'를 써 보세요\n{Sub}스킬은 스태미나를 쓰고, 쓰고 나면 잠시 쿨타임이 돌아요{SubEnd}");
        Spawn(true);
        PlayerCrossSlashSkill crossSlash = player.GetComponent<PlayerCrossSlashSkill>();
        while (crossSlash != null && crossSlash.CooldownRemaining <= 0f)
            yield return null;
        yield return CoStepDone();
        ClearSpawned();

        // 8. 콤보 낙인(2026-11-24 플레이 피드백) — 튜토리얼에서만 W(원거리 검기)를 잠깐 줌(튜토리얼 끝나면 런이 초기화됨).
        EnsureBladeBoltUnlocked();
        Show(8, $"<b>콤보 낙인</b>: 스킬에 맞은 적에게 색 낙인이 남아요\n{Sub}<b>Q</b>로 맞힌 적을 다른 스킬 <b>W</b>로 맞히면 콤보 반응이 터져요(서로 다른 낙인 2개 = 반응){SubEnd}");
        yield return CoComboPractice();
        yield return CoStepDone();
        ClearSpawned();

        // 9. 물약 — 체력을 절반 깎아 두고 X로 회복.
        player.TakeDamage(Mathf.Max(1, player.maxHealth / 2), HitKind.Scripted);
        float potionBefore = player.LastPotionTime;
        Show(9, $"체력이 깎였어요! <b>X</b> 키로 물약을 마셔 회복하세요\n{Sub}물약은 쓰고 나면 쿨타임이 있어요{SubEnd}");
        while (Mathf.Approximately(player.LastPotionTime, potionBefore))
            yield return null;
        yield return CoStepDone();

        // 10. 진짜 적
        Show(10, $"이번엔 진짜 적이에요! 쓰러뜨리세요\n{Sub}공격 모션이 보이면 대시로 피하세요{SubEnd}");
        yield return CoWaitDead(Spawn(false));
        yield return CoStepDone();

        // 11. 보스 열화판
        player.HealToFull();
        Show(11, $"마지막! 약해진 보스를 쓰러뜨리세요\n{Sub}실제 보스는 이보다 3배 강해요{SubEnd}");
        BossAI boss = stageManager.SpawnTutorialBoss(BossMultiplier);
        while (boss != null && boss.isActiveAndEnabled && !boss.IsDead)
            yield return null;

        // 완료 → 스테이지 선택
        Show(0, $"<color=#8DFFB0>튜토리얼 완료!</color>\n{Sub}이제 스테이지를 골라 모험을 시작하세요{SubEnd}");
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayWaveClear();
        MarkDone();
        RunSessionState.EndTutorialRun();
        yield return new WaitForSecondsRealtime(FinishHoldSeconds);
        Time.timeScale = 1f;
        SceneManager.LoadScene(StageSelectSceneName);
    }

    /// 저스트 회피 연습: 플레이어 앞쪽에서 느린 탄(피해 0)을 3발씩 쏜다. 한 번 성공할 때까지 반복.
    IEnumerator CoJustDodgePractice()
    {
        int before = player.JustDodgeCount;
        while (player != null && player.JustDodgeCount == before)
        {
            for (int i = 0; i < 3 && player.JustDodgeCount == before; i++)
            {
                if (IsSelecting()) { yield return null; i--; continue; }
                Collider2D col = player.GetComponent<Collider2D>();
                Vector3 target = col != null ? (Vector3)col.bounds.center : player.transform.position + Vector3.up;
                float side = player.GetComponent<SpriteRenderer>() is SpriteRenderer psr && psr.flipX ? -1f : 1f;
                Vector3 from = target + new Vector3(side * 7f, 0f, 0f);
                BossProjectile.Fire("boss/necro-bolt", from, new Vector2(-side * 4f, 0f), 0, 0.4f,
                    "boss/necro-bolt-explode", 2.2f, Color.white, life: 3f);
                yield return new WaitForSeconds(1.4f);
            }
            yield return new WaitForSeconds(0.6f);
        }
    }

    GameObject Spawn(bool trainingDummy)
    {
        GameObject go = stageManager.SpawnTutorialEnemy(trainingDummy);
        if (go != null)
            spawned.Add(go);
        return go;
    }

    void ClearSpawned()
    {
        foreach (GameObject go in spawned)
            if (go != null)
                Destroy(go);
        spawned.Clear();
    }

    static IEnumerator CoWaitDead(GameObject enemy)
    {
        Collider2D col = enemy != null ? enemy.GetComponent<Collider2D>() : null;
        while (enemy != null && enemy.activeInHierarchy && (col == null || col.enabled))
            yield return null;
    }

    /// 콤보 연습: 더미에 콤보 반응이 한 번 터질 때까지(더미가 쓰러지면 새로 세움).
    IEnumerator CoComboPractice()
    {
        bool fired = false;
        void OnReaction(string name) => fired = true;
        EnemyComboTagState.ReactionTriggered += OnReaction;
        try
        {
            GameObject dummy = SpawnComboDummy();
            while (!fired)
            {
                if (dummy == null || !dummy.activeInHierarchy || (dummy.TryGetComponent<Collider2D>(out var c) && !c.enabled))
                {
                    yield return new WaitForSeconds(0.6f);
                    dummy = SpawnComboDummy();
                }
                yield return null;
            }
        }
        finally
        {
            EnemyComboTagState.ReactionTriggered -= OnReaction;
        }
        yield return new WaitForSeconds(0.6f);   // 반응 이펙트를 볼 시간
    }

    /// 콤보 연습용 더미 — 일반 해골(HP 50)은 Q 한 방에 죽어 W를 맞힐 수 없으므로 체력을 크게 줌(2026-11-25 플레이 피드백).
    const int ComboDummyHealth = 1500;

    GameObject SpawnComboDummy()
    {
        GameObject go = Spawn(true);
        if (go != null)
        {
            foreach (var h in go.GetComponents<IEnemyHealth>())
                if (h is Behaviour b && b.enabled)
                    h.SetMaxHealth(ComboDummyHealth, true);
        }
        return go;
    }

    void EnsureBladeBoltUnlocked()
    {
        PlayerSkillUnlocks gates = player.GetComponent<PlayerSkillUnlocks>();
        if (gates == null || gates.bladeBoltUnlocked)
            return;
        WaveBonusManager.Ensure().ApplyOffer(WaveBonusOffer.Skill(SkillOfferKind.BladeBolt, SkillTier.Common),
            player, player.GetComponent<PlayerDualSkillsGH>());
        SkillUnlockToast.Show("원거리 검기(W) 사용 가능! (튜토리얼)");
    }

    /// <summary>레벨 3 선택에서 스탯을 골랐거나 자동 선택으로 스킬을 놓쳤어도 6단계를 진행할 수 있게 Q를 지급.</summary>
    void EnsureCrossSlashUnlocked()
    {
        PlayerSkillUnlocks gates = player.GetComponent<PlayerSkillUnlocks>();
        if (gates == null || gates.crossSlashUnlocked)
            return;

        WaveBonusManager.Ensure().ApplyOffer(WaveBonusOffer.Skill(SkillOfferKind.CrossSlash, SkillTier.Common),
            player, player.GetComponent<PlayerDualSkillsGH>());
        SkillUnlockToast.Show("교차 베기(Q) 사용 가능!");
    }

    static bool IsSelecting() => WaveBonusManager.Instance != null && WaveBonusManager.Instance.IsSelecting;

    IEnumerator CoStepDone()
    {
        if (bodyText != null)
            bodyText.text = "<color=#8DFFB0>완료!</color>";
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayWaveClear();
        yield return new WaitForSeconds(StepCompleteHold);
    }

    void Show(int step, string body)
    {
        if (stepText != null)
            stepText.text = step > 0 ? $"튜토리얼  {step} / {StepCount}" : "튜토리얼";
        if (bodyText != null)
            bodyText.text = body;
    }

    void Update()
    {
        // 레벨업 3택 패널이 안내 박스와 겹치므로 선택 중엔 숨긴다(패널 자체에 조작 안내가 있음).
        if (guideBox != null)
            guideBox.SetActive(!IsSelecting());
    }

    void OnDestroy()
    {
        if (uiRoot != null)
            Destroy(uiRoot);
    }

    // ── UI (SkillUnlockToast와 같은 런타임 생성 방식) ─────────────────────
    void BuildUi()
    {
        uiRoot = new GameObject("TutorialGuide (Runtime)");
        var canvas = uiRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30500;
        var scaler = uiRoot.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Font font = HudFontResolver.GetLegacyFont();

        var box = NewChild(uiRoot.transform, "Box");
        box.gameObject.AddComponent<Image>().color = new Color(0.05f, 0.08f, 0.14f, 0.86f);
        box.anchorMin = new Vector2(0.5f, 1f);
        box.anchorMax = new Vector2(0.5f, 1f);
        box.pivot = new Vector2(0.5f, 1f);
        // 상단 웨이브 HUD 바로 아래, 좌측 조작키 패널보다 위.
        box.sizeDelta = new Vector2(700f, 124f);
        box.anchoredPosition = new Vector2(0f, -162f);
        guideBox = box.gameObject;

        stepText = NewText(box, "Step", font, 24, new Color(1f, 0.82f, 0.48f, 1f), FontStyle.Bold);
        var stepRt = (RectTransform)stepText.transform;
        stepRt.anchorMin = new Vector2(0f, 1f);
        stepRt.anchorMax = new Vector2(1f, 1f);
        stepRt.pivot = new Vector2(0.5f, 1f);
        stepRt.sizeDelta = new Vector2(0f, 36f);
        stepRt.anchoredPosition = new Vector2(0f, -10f);

        bodyText = NewText(box, "Body", font, 32, Color.white, FontStyle.Bold);
        var bodyRt = (RectTransform)bodyText.transform;
        bodyRt.anchorMin = Vector2.zero;
        bodyRt.anchorMax = Vector2.one;
        bodyRt.offsetMin = new Vector2(20f, 10f);
        bodyRt.offsetMax = new Vector2(-20f, -44f);
    }

    static Text NewText(Transform parent, string name, Font font, int size, Color color, FontStyle style)
    {
        var t = NewChild(parent, name).gameObject.AddComponent<Text>();
        t.font = font;
        t.fontSize = size;
        t.fontStyle = style;
        t.color = color;
        t.alignment = TextAnchor.MiddleCenter;
        t.supportRichText = true;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    static RectTransform NewChild(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }
}
