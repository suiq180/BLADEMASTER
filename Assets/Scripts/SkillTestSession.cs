using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// SkillTestEntry 씬 등에서 GameScene을 샌드박스로 열 때 사용하는 정적 상태.
/// 타이틀로 돌아오면 웨이브 멈춤 플래그를 해제합니다.
/// </summary>
public static class SkillTestSession
{
    const string TitleSceneName = "TitleScene";

    public static bool FreezeWaveProgression { get; private set; }

    /// <summary>SkillTestEntry 경유 샌드박스일 때만 켜짐. 스킬 쿨타임 검사를 건너뜁니다(스태미나·기타 조건은 유지).</summary>
    public static bool IgnoreSkillCooldowns { get; private set; }

    static bool pendingPlayerSandboxSetup;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void HookTitleClearsSandbox()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == TitleSceneName)
        {
            ClearSandbox();
            RunSessionState.Clear();
            // 인벤토리·레벨 초기화는 GameSceneRunBootstrap이 단 한 곳에서 결정(2026-09-30).
        }
        // SkillTestEntry → GameScene 시 이전 씬에서 만든 HUD가 파괴된 뒤에도 HUD가 반드시 있도록 보강
        HudCanvasRuntimeBootstrap.EnsureRuntimeHudCanvas();
    }

    /// <summary>SkillTestEntry 진입 직후 GameScene 로드 전에 호출.</summary>
    public static void EnterSkillSandboxMode()
    {
        FreezeWaveProgression = true;
        IgnoreSkillCooldowns = true;
        pendingPlayerSandboxSetup = true;
        // 스킬 테스트 HUD는 매 진입 시 표시(F1로 끈 상태가 저장돼 있으면 빈 화면이 될 수 있음)
        PlayerPrefs.SetInt("BM_UI_SkillTestHudPanel", 1);
        // GameScene에 AudioManager가 없을 수 있음 → AudioManager 런타임 부트스트랩과 별개로, 테스트에선 스킬 VFX를 본다.
        SkillFxTuning.SuppressAllSkillVfx = false;
    }

    public static void ClearSandbox()
    {
        FreezeWaveProgression = false;
        IgnoreSkillCooldowns = false;
        pendingPlayerSandboxSetup = false;
        // 일반 게임과 동일하게 스킬 VFX는 표시(검기난무 등). 전역 끄기는 인스펙터/디버그에서만 SkillFxTuning 사용.
        SkillFxTuning.SuppressAllSkillVfx = false;
    }

    public static void TryApplySandboxToPlayer(PlayerController pc)
    {
        if (!pendingPlayerSandboxSetup || pc == null)
            return;

        pendingPlayerSandboxSetup = false;

        PlayerSkillUnlocks g = pc.GetComponent<PlayerSkillUnlocks>();
        if (g == null) g = pc.gameObject.AddComponent<PlayerSkillUnlocks>();

        g.crossSlashUnlocked = true;
        g.crossSlashSkillLevel = Mathf.Max(g.crossSlashSkillLevel, 3);
        g.crossSlashTier = SkillTier.Epic;

        g.bladeBoltUnlocked = true;
        g.bladeBoltSkillLevel = Mathf.Max(g.bladeBoltSkillLevel, 4);
        g.bladeBoltTier = SkillTier.Rare;

        g.slashDashUnlocked = true;
        g.slashDashSkillLevel = Mathf.Max(g.slashDashSkillLevel, 4);
        g.slashDashTier = SkillTier.Rare;

        g.bladeStormUnlocked = true;
        g.bladeStormSkillLevel = Mathf.Max(g.bladeStormSkillLevel, 4);
        g.bladeStormTier = SkillTier.Legendary;

        pc.HealToFull();
        pc.RefillStamina();

        PlayerSlashDashSkill slash = pc.GetComponent<PlayerSlashDashSkill>();
        if (slash != null) slash.ApplyProgressionFromUnlocks();

        Debug.Log("[SkillTest] 샌드박스: 스킬 전부 해금 · 스킬 쿨 무시 · 웨이브 클리어 없음(무한 첫 웨이브). 타이틀로 돌아가면 일반 모드로 초기화됩니다.");
    }

    /// <summary>스킬 TryCast 앞에서 사용. 샌드박스면 항상 false(막히지 않음).</summary>
    public static bool SkillCooldownBlocks(float lastCastTime, float cooldownSeconds) =>
        !IgnoreSkillCooldowns && Time.time - lastCastTime < cooldownSeconds;

    /// <summary>UI용 남은 쿨. 샌드박스면 0.</summary>
    public static float SkillCooldownRemainingDisplay(float lastCastTime, float cooldownSeconds) =>
        IgnoreSkillCooldowns ? 0f : Mathf.Max(0f, cooldownSeconds - (Time.time - lastCastTime));

    /// <summary>UI용 0~1 진행. 샌드박스면 1(준비됨).</summary>
    public static float SkillCooldownNormalizedDisplay(float lastCastTime, float cooldownSeconds) =>
        IgnoreSkillCooldowns ? 1f : Mathf.Clamp01((Time.time - lastCastTime) / Mathf.Max(0.01f, cooldownSeconds));
}
