using UnityEngine;

/// <summary>
/// 스테이지 사이 진행 이어받기(2026-11-23 버그수정, 전투밸런스 기획서 §7.1).
/// "다음 스테이지로"는 GameScene을 다시 불러와 플레이어가 새로 만들어지는데, 그동안 레벨·인벤토리 칸만 남고
/// 스탯 효과와 스킬 해금은 옛 플레이어와 함께 사라졌다. 여기서 새 플레이어에 다시 입힌다.
/// - 스탯: 인벤토리가 원본이다(칸의 스탯 × 스택 = 지금 효과, 교체하면 되돌림). 그대로 다시 적용.
/// - 스킬: 레벨이 칸에 안 남으므로(칸은 최고 등급만) 배울 때마다 PlayerSkillUnlocks를 통째로 저장해 두고 복원.
/// 새 런(사망·다시하기·튜토리얼·스킬 테스트)이면 GameSceneRunBootstrap이 초기화와 함께 저장본도 지운다.
/// </summary>
public static class RunCarryState
{
    static string skillJson;
    static bool restorePending;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnLoad()
    {
        skillJson = null;
        restorePending = false;
    }

    /// <summary>스킬을 배우거나 강화할 때마다 호출(WaveBonusManager.ApplySkillOffer).</summary>
    public static void SaveSkills(PlayerSkillUnlocks gates)
    {
        if (gates != null) skillJson = JsonUtility.ToJson(gates);
    }

    /// <summary>GameSceneRunBootstrap이 이번 GameScene 진입의 초기화 여부를 정한 직후(sceneLoaded, 플레이어 Start 전).</summary>
    public static void OnProgressDecided(bool reset)
    {
        if (reset) skillJson = null;
        restorePending = !reset && !SkillTestSession.FreezeWaveProgression;
    }

    /// <summary>PlayerController.Start에서 호출. 이어받는 진입이면 스킬 복원 + 인벤 스탯 재적용 후 체력·스태미나 가득.</summary>
    public static void TryRestore(PlayerController pc)
    {
        if (!restorePending || pc == null) return;
        restorePending = false;

        PlayerSkillUnlocks gates = pc.GetComponent<PlayerSkillUnlocks>();
        if (gates != null && !string.IsNullOrEmpty(skillJson))
            gates.RestoreFromJson(skillJson);

        WaveBonusManager bonus = WaveBonusManager.Ensure();
        PlayerDualSkillsGH bladeStorm = pc.GetComponent<PlayerDualSkillsGH>();
        for (int i = 0; i < RunInventoryState.SlotCount; i++)
        {
            RunInventoryState.InventoryEntry e = RunInventoryState.GetSlot(i);
            if (!e.occupied || e.offer.isSkill) continue;   // 스킬은 위에서 통째로 복원(다시 적용하면 레벨이 또 오름)
            for (int s = 0; s < e.EffectiveStacks; s++)
                bonus.ApplyOffer(e.offer, pc, bladeStorm);
        }

        pc.HealToFull();
        pc.RefillStamina();
    }
}
