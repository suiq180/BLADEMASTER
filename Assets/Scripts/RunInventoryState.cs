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

    public static void ReplaceAt(int index, WaveBonusOffer newOffer, out WaveBonusOffer previous, out bool hadPrevious)
    {
        index = Math.Clamp(index, 0, SlotCount - 1);
        hadPrevious = slots[index].occupied;
        previous = hadPrevious ? slots[index].offer : default;
        slots[index].occupied = true;
        slots[index].offer = newOffer;
        Changed?.Invoke();
    }
}
