namespace Drako.Game;

public static class WolfLootRules
{
    public static IReadOnlyList<ItemStack> Roll(uint tick, int entityId)
    {
        int seed = unchecked((int)(tick * 2654435761u ^ (uint)entityId * 2246822519u));
        var random = new Random(seed);
        var loot = new List<ItemStack> { new(3, (ushort)random.Next(1, 4)) };
        if (random.Next(100) < 60) loot.Add(new ItemStack(1, 1));
        if (random.Next(100) < 25) loot.Add(new ItemStack(2, 1));
        return loot;
    }
}
