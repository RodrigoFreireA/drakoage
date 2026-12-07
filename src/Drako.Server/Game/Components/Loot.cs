using Drako.Game;

namespace Drako.Server.Game.Components;

public struct Loot
{
    public required List<ItemStack> Items { get; init; }
    public required int OwnerEntityId { get; init; }
    public required uint ExpireTick { get; init; }
    public required uint CreatedTick { get; init; }
}
