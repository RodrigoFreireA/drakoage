using Drako.Game;

namespace Drako.Server.Game.Components;

public struct Inventory
{
    public Inventory() { }
    public ItemStack?[] Slots { get; } = new ItemStack?[InventoryRules.SlotCount];
}
