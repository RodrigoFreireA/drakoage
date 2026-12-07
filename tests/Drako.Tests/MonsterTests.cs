using Drako.Core.Ecs;
using Drako.Core.Math;
using Drako.Game;
using Drako.Protocol;
using Drako.Protocol.Messages;
using Drako.Server.Game;
using Drako.Server.Game.Components;

namespace Drako.Tests;

public class MonsterTests
{
    [Fact]
    public void MonsterAggrosNearestPlayerInsideRangeOnly()
    {
        GameSimulation simulation = GameSimulation.CreateDefault();
        Entity monster = simulation.SpawnMonster(20f, 20f);
        Entity player = simulation.SpawnPlayer(1, "perto", 29f, 20f);

        simulation.Tick(0.05f);

        Assert.Equal(MonsterState.Chase, simulation.World.Get<Monster>(monster).State);
        Assert.Equal(player.Id, simulation.World.Get<Target>(monster).EntityId);

        GameSimulation outside = GameSimulation.CreateDefault();
        Entity distantMonster = outside.SpawnMonster(20f, 20f);
        outside.SpawnPlayer(1, "longe", 31f, 20f);
        outside.Tick(0.05f);
        Assert.Equal(MonsterState.Idle, outside.World.Get<Monster>(distantMonster).State);
    }

    [Fact]
    public void MonsterChasesAndAttacksPlayer()
    {
        GameSimulation simulation = GameSimulation.CreateDefault();
        Entity monster = simulation.SpawnMonster(200f, 200f);
        Entity player = simulation.SpawnPlayer(1, "alvo", 206f, 200f);

        for (int i = 0; i < 100 && simulation.World.Get<Health>(player).Current == 100; i++)
            simulation.Tick(0.05f);

        Assert.Equal(MonsterState.Chase, simulation.World.Get<Monster>(monster).State);
        Assert.True(simulation.World.Get<Health>(player).Current < 100);
    }

    [Fact]
    public void MonsterReturnsToSpawnAndRestoresHealthAfterLeavingLeash()
    {
        GameSimulation simulation = GameSimulation.CreateDefault();
        Entity monster = simulation.SpawnMonster(100f, 100f);
        Position position = simulation.World.Get<Position>(monster);
        position.Value = new Vector3(126f, simulation.Terrain.HeightAt(126f, 100f), 100f);
        simulation.World.Set(monster, position);
        Health health = simulation.World.Get<Health>(monster);
        health.Current = 20;
        simulation.World.Set(monster, health);
        simulation.World.Set(monster, new Target { EntityId = simulation.SpawnPlayer(1, "jogador", 120f, 100f).Id });
        Monster state = simulation.World.Get<Monster>(monster);
        state.State = MonsterState.Chase;
        simulation.World.Set(monster, state);

        for (int i = 0; i < 200 && simulation.World.Get<Monster>(monster).State != MonsterState.Idle; i++)
            simulation.Tick(0.05f);

        Assert.Equal(MonsterState.Idle, simulation.World.Get<Monster>(monster).State);
        Assert.Equal((ushort)40, simulation.World.Get<Health>(monster).Current);
        Assert.False(simulation.World.Has<Target>(monster));
    }

    [Fact]
    public void DeadMonsterRespawnsAfterSixHundredTicksAtItsSpawn()
    {
        GameSimulation simulation = GameSimulation.CreateDefault();
        Entity monster = simulation.SpawnMonster(300f, 300f);
        Entity player = simulation.SpawnPlayer(1, "caçador", 301f, 300f);
        Combatant weapon = simulation.World.Get<Combatant>(player);
        weapon.Damage = 40;
        simulation.World.Set(player, weapon);
        Assert.True(simulation.SelectTarget(player, monster.Id));
        simulation.Tick(0.05f);
        Assert.False(simulation.World.IsAlive(monster));

        for (int i = 0; i < 599; i++) simulation.Tick(0.05f);
        Assert.DoesNotContain(simulation.World.Store<Monster>().Entities(), e =>
            simulation.World.Get<Monster>(e).SpawnPoint.X == 300f && simulation.World.Get<Monster>(e).SpawnPoint.Z == 300f);

        simulation.Tick(0.05f);
        Entity respawn = simulation.World.Store<Monster>().Entities().Single(e =>
            simulation.World.Get<Monster>(e).SpawnPoint.X == 300f && simulation.World.Get<Monster>(e).SpawnPoint.Z == 300f);
        Position respawnPosition = simulation.World.Get<Position>(respawn);
        Assert.Equal(300f, respawnPosition.Value.X);
        Assert.Equal(simulation.Terrain.HeightAt(300f, 300f), respawnPosition.Value.Y);
    }

    [Fact]
    public void MonstersStayInsideMapAndOnTerrainAndAppearInSnapshot()
    {
        GameSimulation simulation = GameSimulation.CreateDefault();
        Entity viewer = simulation.SpawnPlayer(1, "viewer", 500f, 500f);
        Entity monster = simulation.SpawnMonster(-5f, 500f);
        simulation.Tick(0.05f);
        Position position = simulation.World.Get<Position>(monster);
        Assert.InRange(position.Value.X, 0f, simulation.Terrain.SizeMeters);
        Assert.InRange(position.Value.Z, 0f, simulation.Terrain.SizeMeters);
        Assert.Equal(simulation.Terrain.HeightAt(position.Value.X, position.Value.Z), position.Value.Y);

        Entity nearby = simulation.SpawnMonster(501f, 500f);
        EntityState state = simulation.BuildSnapshotFor(viewer).Entities.Single(e => e.EntityId == nearby.Id);
        Assert.Equal(EntityKind.Monster, state.Kind);
        Assert.Equal(MonsterRules.WolfHealth, state.Health);
    }
}
