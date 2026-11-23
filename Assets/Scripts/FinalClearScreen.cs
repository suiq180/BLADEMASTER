using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// 스테이지 클리어 화면(GameHudRoot.BuildEndScreens가 만듦). 전투밸런스 기획서 §7.1:
/// 스테이지 1·2 클리어 → "다음 스테이지로"(기본 선택) + "타이틀로"(런 유지).
/// 스테이지 3 클리어 → 런 완료 화면(총 처치·최종 레벨·플레이 시간·빌드 요약) + "타이틀로".
public class FinalClearScreen : MonoBehaviour
{
    public TMP_Text title;
    public TMP_Text stats;
    public RectTransform panel;
    public GameObject nextButton;
    public GameObject titleButton;

    public void Configure(bool runComplete, string campaignLabel, int stageKills)
    {
        if (nextButton != null) nextButton.SetActive(!runComplete);

        if (runComplete)
        {
            if (title != null) title.text = "런 완료!";
            if (panel != null) panel.sizeDelta = new Vector2(760f, 600f);
            SetY(title, 230f);
            if (stats != null)
            {
                stats.rectTransform.anchoredPosition = new Vector2(0f, 10f);
                stats.rectTransform.sizeDelta = new Vector2(0f, 320f);
                stats.text = BuildRunSummary();
            }
            SetY(titleButton, -240f);
            Select(titleButton);
            BoothMode.AttachAutoReturn(gameObject, panel, HudFontResolver.GetFont(), new Vector2(0f, -285f));   // 부스 모드: 10초 뒤 타이틀
        }
        else
        {
            if (title != null) title.text = "스테이지 클리어!";
            if (stats != null)
            {
                string label = string.IsNullOrEmpty(campaignLabel) ? "" : campaignLabel + "\n";
                stats.text = $"{label}처치 {stageKills}  ·  레벨 {RunLevelState.Level}\n<size=22><color=#9AD4FF>레벨·스킬·인벤은 다음 스테이지로 이어집니다</color></size>";
            }
            Select(nextButton);
        }
    }

    static string BuildRunSummary()
    {
        var sb = new StringBuilder();
        int secs = Mathf.RoundToInt(RunSessionState.RunPlaySeconds);
        sb.AppendLine($"총 처치 {RunSessionState.RunKills}  ·  최종 레벨 {RunLevelState.Level}  ·  플레이 {secs / 60}분 {secs % 60:00}초");
        sb.AppendLine();

        var pc = PlayerController.Instance;
        var gates = pc != null ? pc.GetComponent<PlayerSkillUnlocks>() : null;
        if (gates != null)
        {
            sb.Append("<color=#9AD4FF><b>스킬</b></color>  ");
            sb.Append(Skill("Q", gates.crossSlashUnlocked, gates.crossSlashTier, gates.crossSlashSkillLevel)).Append("   ");
            sb.Append(Skill("W", gates.bladeBoltUnlocked, gates.bladeBoltTier, gates.bladeBoltSkillLevel)).Append("   ");
            sb.Append(Skill("E", gates.slashDashUnlocked, gates.slashDashTier, gates.slashDashSkillLevel)).Append("   ");
            sb.AppendLine(Skill("R", gates.bladeStormUnlocked, gates.bladeStormTier, gates.bladeStormSkillLevel));
        }
        if (pc != null)
        {
            sb.Append("<color=#9AD4FF><b>스탯</b></color>  ");
            sb.AppendLine($"공격력 {pc.AttackPower}  ·  최대 체력 {pc.maxHealth}");
            sb.Append($"치명 확률 {pc.CritChance * 100f:0}%  ·  치명 피해 {pc.CritDamage * 100f:0}%  ·  관통 {pc.DefensePenetration * 100f:0}%");
        }
        return sb.ToString();
    }

    static string Skill(string key, bool unlocked, SkillTier tier, int level)
    {
        if (!unlocked) return $"<color=#666666>{key} -</color>";
        string hex = ColorUtility.ToHtmlStringRGB(SkillTierUtil.GetColor(tier));
        return $"<color=#{hex}>{key} {SkillTierUtil.ShortKo(tier)} Lv{Mathf.Max(1, level)}</color>";
    }

    static void SetY(Component c, float y)
    {
        if (c == null) return;
        var rt = (RectTransform)c.transform;
        rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, y);
    }

    static void SetY(GameObject g, float y)
    {
        if (g != null) SetY(g.transform, y);
    }

    static void Select(GameObject g)
    {
        if (g != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(g);
    }
}
