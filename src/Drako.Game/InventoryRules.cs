namespace Drako.Game;

public readonly record struct ItemStack(ushort ItemId, ushort Quantity);

public static class InventoryRules
{
    public const int SlotCount = 20;

    public static ushort HowManyFit(IReadOnlyList<ItemStack?> slots, ushort itemId, ushort quantity)
    {
        ItemDefinition? item = ItemCatalog.Find(itemId);
        if (item == null || slots.Count != SlotCount) return 0;
        int fit = 0;
        foreach (ItemStack? slot in slots)
            if (slot == null) fit += item.Value.MaxStack;
            else if (slot.Value.ItemId == itemId) fit += item.Value.MaxStack - slot.Value.Quantity;
        return (ushort)Math.Min(quantity, fit);
    }

    public static ushort Add(IList<ItemStack?> slots, ushort itemId, ushort quantity)
    {
        ItemDefinition? item = ItemCatalog.Find(itemId);
        if (item == null || slots.Count != SlotCount) return quantity;
        int remaining = quantity;
        for (int i = 0; i < slots.Count && remaining > 0; i++)
            if (slots[i] is ItemStack stack && stack.ItemId == itemId && stack.Quantity < item.Value.MaxStack)
            {
                int moved = Math.Min(remaining, item.Value.MaxStack - stack.Quantity);
                slots[i] = stack with { Quantity = (ushort)(stack.Quantity + moved) };
                remaining -= moved;
            }
        for (int i = 0; i < slots.Count && remaining > 0; i++)
            if (slots[i] == null)
            {
                int moved = Math.Min(remaining, item.Value.MaxStack);
                slots[i] = new ItemStack(itemId, (ushort)moved);
                remaining -= moved;
            }
        return (ushort)remaining;
    }

    public static ushort Remove(IList<ItemStack?> slots, ushort itemId, ushort quantity)
    {
        int remaining = quantity;
        for (int i = 0; i < slots.Count && remaining > 0; i++)
            if (slots[i] is ItemStack stack && stack.ItemId == itemId)
            {
                int removed = Math.Min(remaining, stack.Quantity);
                remaining -= removed;
                slots[i] = removed == stack.Quantity ? null : stack with { Quantity = (ushort)(stack.Quantity - removed) };
            }
        return (ushort)remaining;
    }
}
