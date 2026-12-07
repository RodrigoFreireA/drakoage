using Drako.Core.Ecs;
using Drako.Core.Math;
using Drako.Server.Game;
using Drako.Server.Game.Components;

namespace Drako.Tests;

public class CombatTests
{
    [Fact]
    public void CombatAppliesDamageInRangeAndRespectsCooldown()
    {
        GameSimulation simulation = GameSimulation.CreateDefault();
        Entity attacker = simulation.SpawnPlayer(1, "atacante", 500f, 500f);
        Entity target = simulation.SpawnPlayer(2, "alvo", 502f, 500f);
        SetHeight(simulation, target, simulation.World.Get<Position>(attacker).Value.Y);
        Assert.True(simulation.SelectTarget(attacker, target.Id));

        simulation.Tick(0.05f);
        Assert.Equal((ushort)90, simulation.World.Get<Health>(target).Current);
        simulation.Tick(0.05f);
        Assert.Equal((ushort)90, simulation.World.Get<Health>(target).Current);
        for (int i = 0; i < 18; i++) simulation.Tick(0.05f);
        Assert.Equal((ushort)90, simulation.World.Get<Health>(target).Current);
        simulation.Tick(0.05f);
        Assert.Equal((ushort)80, simulation.World.Get<Health>(target).Current);
    }

    [Fact]
    public void CombatDoesNotApplyDamageOutOfRange()
    {
        GameSimulation simulation = GameSimulation.CreateDefault();
        Entity attacker = simulation.SpawnPlayer(1, "atacante", 500f, 500f);
        Entity target = simulation.SpawnPlayer(2, "alvo", 504f, 500f);
        SetHeight(simulation, target, simulation.World.Get<Position>(attacker).Value.Y);
        simulation.SelectTarget(attacker, target.Id);
        simulation.Tick(0.05f);
        Assert.Equal((ushort)100, simulation.World.Get<Health>(target).Current);
        Assert.Empty(simulation.LastTickCombatEvents);
    }

    [Fact]
    public void InvalidTargetIsRejectedAndCleared()
    {
        GameSimulation simulation = GameSimulation.CreateDefault();
        Entity player = simulation.SpawnPlayer(1, "jogador", 500f, 500f);
        Entity other = simulation.SpawnPlayer(2, "outro", 501f, 500f);
        Assert.False(simulation.SelectTarget(player, player.Id));
        Assert.False(simulation.World.Has<Target>(player));
        Assert.True(simulation.SelectTarget(player, other.Id));
        simulation.World.Set(other, new Health());
        Assert.False(simulation.SelectTarget(player, other.Id));
        Assert.False(simulation.World.Has<Target>(player));
    }

    [Fact]
    public void DeathClearsTargetsThatPointToTheDeadEntity()
    {
        GameSimulation simulation = GameSimulation.CreateDefault();
        Entity attacker = simulation.SpawnPlayer(1, "atacante", 500f, 500f);
        Entity doomed = simulation.SpawnPlayer(2, "alvo", 501f, 500f);
        Entity observer = simulation.SpawnPlayer(3, "observador", 502f, 500f);
        SetHeight(simulation, doomed, simulation.World.Get<Position>(attacker).Value.Y);
        Combatant combatant = simulation.World.Get<Combatant>(attacker);
        combatant.Damage = 100;
        simulation.World.Set(attacker, combatant);
        simulation.SelectTarget(attacker, doomed.Id);
        simulation.SelectTarget(observer, doomed.Id);

        simulation.Tick(0.05f);

        Assert.True(simulation.World.Has<Dead>(doomed));
        Assert.False(simulation.World.Has<Target>(observer));
        Assert.True(simulation.LastTickCombatEvents.Single().TargetDied);
    }

    private static void SetHeight(GameSimulation simulation, Entity entity, float height)
    {
        Position position = simulation.World.Get<Position>(entity);
        position.Value = new Vector3(position.Value.X, height, position.Value.Z);
        simulation.World.Set(entity, position);
    }
}
