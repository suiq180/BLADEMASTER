using System;

/// <summary>한 판 동안 획득한 스탯 보상(기본 5칸, "인벤토리 칸 +1" 보상으로 늘어남). RunSessionState와 함께 초기화.
/// 2026-11-23: 스킬은 더 이상 칸에 넣지 않는다(배우면 계속 사용, WaveBonusManager.Pick 참고).</summary>
public static class RunInventoryState
{
    public static event Action Changed;

    /// <summary>런 시작 시 칸 수.</summary>
    public const int BaseSlotCount = 5;

    /// <summary>코드상 절대 최대 칸 수(배열·UI를 이 크기로 미리 만든다). 실제 상한은
    /// CombatBalanceConfig.stats.inventorySlotCap이고, 이 값보다 클 수 없다.</summary>
    public const int MaxSlotCount = 8;

    /// <summary>지금 쓸 수 있는 칸 수(기본 + "인벤토리 칸 +1"로 늘린 만큼). 2026-11-23.</summary>
    public static int SlotCount => BaseSlotCount + bonusSlots;

    static int bonusSlots;

    static readonly InventoryEntry[] slots = new InventoryEntry[MaxSlotCount];

    /// <summary>설정 상한(inventorySlotCap)을 코드 최대치 안으로 자른 값.</summary>
    public static int SlotCap =>
        Math.Clamp(CombatBalanceConfig.Active.stats.inventorySlotCap, BaseSlotCount, MaxSlotCount);

    public static bool IsSlotCapacityCapped => SlotCount >= SlotCap;

    /// <summary>"인벤토리 칸 +1" 보상. 상한이면 false(칸 수 그대로).</summary>
    public static bool TryAddBonusSlot()
    {
        if (IsSlotCapacityCapped) return false;
        bonusSlots++;
        Changed?.Invoke();
        return true;
    }

    /// <summary>테스트 치트용: 늘린 칸 1개 회수. 그 칸에 든 보상은 버린다(효과 되돌림은 호출부 책임 — 치트는 신경 안 씀).</summary>
    public static bool TryRemoveBonusSlot()
    {
        if (bonusSlots <= 0) return false;
        bonusSlots--;
        slots[SlotCount] = default;
        Changed?.Invoke();
        return true;
    }

    /// <summary>칸 수를 기본(5칸)으로. 새 런·사망(RunSessionState.MarkDied) 때 호출.
    /// 늘어난 칸에 남은 보상은 다음 GameScene 진입 때 <see cref="Clear"/>가 지운다(그 사이엔 안 보일 뿐 무해).</summary>
    public static void ResetSlotCapacity()
    {
        if (bonusSlots == 0) return;
        for (int i = BaseSlotCount; i < MaxSlotCount; i++)
            slots[i] = default;
        bonusSlots = 0;
        Changed?.Invoke();
    }

    public struct InventoryEntry
    {
        public bool occupied;
        public WaveBonusOffer offer;

        /// <summary>스탯 칸 중복 선택 횟수(2026-10-28, M-3c). 같은 스탯을 또 고르면 새 칸 대신 여기만 +1,
        /// 효과는 기본효과 x stacks. 칸을 버리면(교체) 칸과 함께 사라지므로 다시 집으면 1부터.
        /// (스킬은 2026-11-23부터 칸에 안 들어감)</summary>
        public int stacks;

        public int EffectiveStacks => occupied ? Math.Max(1, stacks) : 0;
    }

    public static void Clear()
    {
        for (int i = 0; i < MaxSlotCount; i++)
            slots[i] = default;
        bonusSlots = 0;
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
