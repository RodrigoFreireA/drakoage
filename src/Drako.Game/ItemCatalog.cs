namespace Drako.Game;

public readonly record struct ItemDefinition(ushort ItemId, string Name, ushort MaxStack);

public static class ItemCatalog
{
    public static IReadOnlyList<ItemDefinition> Items { get; } = new[]
    {
        new ItemDefinition(1, "Pele de lobo", 20),
        new ItemDefinition(2, "Presa de lobo", 20),
        new ItemDefinition(3, "Moeda de cobre", 999),
    };

    public static ItemDefinition? Find(ushort itemId)
    {
        foreach (ItemDefinition item in Items)
            if (item.ItemId == itemId) return item;
        return null;
    }
}
