using Drako.Core.Ecs;

namespace Drako.Tests;

public class EcsTests
{
    private struct Health
    {
        public int Value;
    }

    private struct Tag
    {
    }

    private sealed class DamageSystem : ISystem
    {
        public void Update(World world, float deltaSeconds)
        {
            ComponentStore<Health> healths = world.Store<Health>();
            foreach (Entity entity in healths.Entities())
            {
                Health health = healths.Get(entity);
                health.Value -= 1;
                healths.Set(entity, health);
            }
        }
    }

    [Fact]
    public void CreatedEntitiesHaveUniqueIds()
    {
        var world = new World();
        Entity a = world.CreateEntity();
        Entity b = world.CreateEntity();

        Assert.NotEqual(a, b);
        Assert.True(world.IsAlive(a));
        Assert.Equal(2, world.EntityCount);
    }

    [Fact]
    public void ComponentsAreStoredPerType()
    {
        var world = new World();
        Entity entity = world.CreateEntity();

        world.Set(entity, new Health { Value = 10 });

        Assert.True(world.Has<Health>(entity));
        Assert.False(world.Has<Tag>(entity));
        Assert.Equal(10, world.Get<Health>(entity).Value);
    }

    [Fact]
    public void DestroyEntityRemovesAllItsComponents()
    {
        var world = new World();
        Entity entity = world.CreateEntity();
        world.Set(entity, new Health { Value = 10 });
        world.Set(entity, new Tag());

        world.DestroyEntity(entity);

        Assert.False(world.IsAlive(entity));
        Assert.False(world.Has<Health>(entity));
        Assert.False(world.Has<Tag>(entity));
        Assert.Equal(0, world.EntityCount);
    }

    [Fact]
    public void SystemUpdatesOnlyEntitiesWithItsComponent()
    {
        var world = new World();
        Entity withHealth = world.CreateEntity();
        Entity withoutHealth = world.CreateEntity();
        world.Set(withHealth, new Health { Value = 5 });
        world.Set(withoutHealth, new Tag());

        new DamageSystem().Update(world, 0.05f);

        Assert.Equal(4, world.Get<Health>(withHealth).Value);
        Assert.False(world.Has<Health>(withoutHealth));
    }
}
