using Drako.Game;
using Drako.Server.Game;
using Drako.Server.Game.Components;
using Drako.Core.Math;
using Drako.Core.Ecs;

namespace Drako.Tests;

public sealed class InventoryTests
{
    [Fact]
    public void WolfLootIsRepeatableForTickAndEntity()
    {
        Assert.Equal(WolfLootRules.Roll(42, 9), WolfLootRules.Roll(42, 9));
        int skins = 0;
        int fangs = 0;
        for (uint tick = 1; tick <= 1000; tick++)
        {
            IReadOnlyList<ItemStack> drops = WolfLootRules.Roll(tick, 9);
            Assert.InRange(drops.Single(item => item.ItemId == 3).Quantity, (ushort)1, (ushort)3);
            if (drops.Any(item => item.ItemId == 1)) skins++;
            if (drops.Any(item => item.ItemId == 2)) fangs++;
        }
        Assert.InRange(skins, 550, 650);
        Assert.InRange(fangs, 200, 300);
    }

    [Fact]
    public void InventoryStacksAndReportsRemainderWhenFull()
    {
        var slots = new ItemStack?[InventoryRules.SlotCount];
        Assert.Equal(0, InventoryRules.Add(slots, 1, 25));
        Assert.Equal(new ItemStack(1, 20), slots[0]);
        Assert.Equal(new ItemStack(1, 5), slots[1]);
        for (int i = 0; i < slots.Length; i++) slots[i] = new ItemStack(1, 20);
        Assert.Equal((ushort)3, InventoryRules.Add(slots, 2, 3));
        Assert.Equal((ushort)0, InventoryRules.HowManyFit(slots, 2, 3));
    }

    [Fact]
    public void PickupChecksRangeOwnerAndLeavesRemainder()
    {
        var simulation = GameSimulation.CreateDefault();
        var owner = simulation.SpawnPlayer(1, "dono", 10, 10);
        var other = simulation.SpawnPlayer(2, "outro", 10, 10);
        Inventory inventory = simulation.World.Get<Inventory>(owner);
        for (int i = 0; i < inventory.Slots.Length; i++) inventory.Slots[i] = new ItemStack(2, 20);
        inventory.Slots[0] = new ItemStack(1, 15);
        simulation.World.Set(owner, inventory);
        Entity lootEntity = simulation.World.CreateEntity();
        simulation.World.Set(lootEntity, new Position { Value = new Vector3(10, simulation.Terrain.HeightAt(10, 10), 10) });
        simulation.World.Set(lootEntity, new Loot { Items = new List<ItemStack> { new(1, 10) }, OwnerEntityId = owner.Id, CreatedTick = 0, ExpireTick = 1200 });

        Assert.False(simulation.PickupLoot(other, lootEntity.Id));
        Assert.True(simulation.PickupLoot(owner, lootEntity.Id));
        Assert.Equal((ushort)5, simulation.World.Get<Loot>(lootEntity).Items[0].Quantity);
    }

    [Fact]
    public void PickupOutsideThreeMetersIsRejected()
    {
        var simulation = GameSimulation.CreateDefault();
        var player = simulation.SpawnPlayer(1, "jogador", 10, 10);
        Entity lootEntity = simulation.World.CreateEntity();
        simulation.World.Set(lootEntity, new Position { Value = new Vector3(20, simulation.Terrain.HeightAt(20, 10), 10) });
        simulation.World.Set(lootEntity, new Loot { Items = new List<ItemStack> { new(3, 1) }, OwnerEntityId = player.Id, CreatedTick = 0, ExpireTick = 1200 });
        Assert.False(simulation.PickupLoot(player, lootEntity.Id));
    }
}
