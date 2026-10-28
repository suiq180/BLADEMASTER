using System;

/// <summary>한 판 동안 획득한 웨이브 보상 5칸. RunSessionState와 함께 초기화.</summary>
public static class RunInventoryState
{
    public static event Action Changed;

    public const int SlotCount = 5;

    static readonly InventoryEntry[] slots = new InventoryEntry[SlotCount];

    public struct InventoryEntry
    {
        public bool occupied;
        public WaveBonusOffer offer;

        /// <summary>스탯 칸 중복 선택 횟수(2026-10-28, M-3c). 같은 스탯을 또 고르면 새 칸 대신 여기만 +1,
        /// 효과는 기본효과 x stacks. 칸을 버리면(교체) 칸과 함께 사라지므로 다시 집으면 1부터.
        /// 스킬 칸은 강화가 스킬 레벨로 따로 관리되므로 항상 1.</summary>
        public int stacks;

        public int EffectiveStacks => occupied ? Math.Max(1, stacks) : 0;
    }

    public static void Clear()
    {
        for (int i = 0; i < SlotCount; i++)
            slots[i] = default;
        Changed?.Invoke();
    }

    public static bool HasEmptySlot
    {
        get
        {
            for (int i = 0; i < SlotCount; i++)
            {
                if (!slots[i].occupied)
                    return true;
            }

            return false;
        }
    }

    public static int OccupiedCount
    {
        get
        {
            int n = 0;
            for (int i = 0; i < SlotCount; i++)
            {
                if (slots[i].occupied)
                    n++;
            }

            return n;
        }
    }

    public static bool TryAddToFirstEmpty(WaveBonusOffer offer, out int slotIndex)
    {
        for (int i = 0; i < SlotCount; i++)
        {
            if (slots[i].occupied)
                continue;

            slots[i].occupied = true;
            slots[i].offer = offer;
            slots[i].stacks = 1;
            slotIndex = i;
            Changed?.Invoke();
            return true;
        }

        slotIndex = -1;
        return false;
    }

    public static InventoryEntry GetSlot(int index)
    {
        index = Math.Clamp(index, 0, SlotCount - 1);
        return slots[index];
    }

    /// <summary>이미 같은 스킬 종류를 담고 있는 칸을 찾는다(같은 스킬 재선택 시 새 칸 대신 이 칸을 갱신하기 위함).</summary>
    public static bool TryFindSkillSlot(SkillOfferKind kind, out int slotIndex)
    {
        for (int i = 0; i < SlotCount; i++)
        {
            if (slots[i].occupied && slots[i].offer.isSkill && slots[i].offer.skill == kind)
            {
                slotIndex = i;
                return true;
            }
        }

        slotIndex = -1;
        return false;
    }

    /// <summary>이미 같은 스탯을 담고 있는 칸을 찾는다(같은 스탯 재선택 시 새 칸 대신 스택 증폭).</summary>
    public static bool TryFindStatSlot(StatOfferKind kind, out int slotIndex)
    {
        for (int i = 0; i < SlotCount; i++)
        {
            if (slots[i].occupied && !slots[i].offer.isSkill && slots[i].offer.stat == kind)
            {
                slotIndex = i;
                return true;
            }
        }

        slotIndex = -1;
        return false;
    }

    /// <summary>스탯 칸 스택 +1. 호출부가 효과(ApplyOffer)를 한 번 더 적용한다. 상한 없음(소프트캡은 밸런스 패스에서 결정).</summary>
    public static void AddStackAt(int index)
    {
        index = Math.Clamp(index, 0, SlotCount - 1);
        if (!slots[index].occupied) return;

        slots[index].stacks = slots[index].EffectiveStacks + 1;
        Changed?.Invoke();
    }

    /// <summary>같은 스킬 재선택(강화) 시 칸에 표시된 등급을 최고 등급으로 갱신.</summary>
    public static void UpdateSkillTierAt(int index, SkillTier newTier)
    {
        index = Math.Clamp(index, 0, SlotCount - 1);
        if (!slots[index].occupied) return;

        // 2026-10-07 버그수정(코드 리뷰): 호출부(WaveBonusManager.Pick)는 등급표시와 무관하게
        // 매번 실제 스킬 레벨을 올린다. 등급 뱃지가 안 오를 때(이미 최고 등급 재선택 등)도
        // 레벨은 올라갔으니 HUD/인벤토리 갱신 이벤트는 매번 쏴야 한다.
        if (SkillTierUtil.TierRank(newTier) > SkillTierUtil.TierRank(slots[index].offer.skillTier))
        {
            WaveBonusOffer updated = slots[index].offer;
            updated.skillTier = newTier;
            slots[index].offer = updated;
        }

        Changed?.Invoke();
    }

    /// <param name="previousStacks">버려진 칸의 스택 수. 호출부는 그 횟수만큼 효과를 되돌려야 한다(스택 초기화).</param>
    public static void ReplaceAt(int index, WaveBonusOffer newOffer, out WaveBonusOffer previous, out bool hadPrevious,
        out int previousStacks)
    {
        index = Math.Clamp(index, 0, SlotCount - 1);
        hadPrevious = slots[index].occupied;
        previous = hadPrevious ? slots[index].offer : default;
        previousStacks = slots[index].EffectiveStacks;
        slots[index].occupied = true;
        slots[index].offer = newOffer;
        slots[index].stacks = 1;
        Changed?.Invoke();
    }
}
