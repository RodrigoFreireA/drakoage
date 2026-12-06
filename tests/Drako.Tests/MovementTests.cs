using Drako.Core.Ecs;
using Drako.Game;
using Drako.Protocol.Messages;
using Drako.Server.Game;
using Drako.Server.Game.Components;

namespace Drako.Tests;

public class MovementTests
{
    private const float TickSeconds = 0.05f;

    /// <summary>Simula um cliente bem comportado: um input por tick, com sequência crescente.</summary>
    private static void WalkTicks(GameSimulation simulation, Entity player, int ticks, float directionX, float directionZ, uint firstSequence = 1)
    {
        for (int i = 0; i < ticks; i++)
        {
            simulation.ApplyInput(player, new InputCommandMessage(firstSequence + (uint)i, directionX, 0f, directionZ, 0f));
            simulation.Tick(TickSeconds);
        }
    }

    [Fact]
    public void PlayerMovesAtFiveMetersPerSecond()
    {
        GameSimulation simulation = GameSimulation.CreateDefault();
        Entity player = simulation.SpawnPlayer(peerId: 1, "a", x: 500f, z: 500f);

        WalkTicks(simulation, player, 20, 1f, 0f); // 1 segundo

        Position position = simulation.World.Get<Position>(player);
        Assert.Equal(505f, position.Value.X, precision: 3);
        Assert.Equal(500f, position.Value.Z, precision: 3);
    }

    [Fact]
    public void PlayerFollowsTerrainHeight()
    {
        GameSimulation simulation = GameSimulation.CreateDefault();
        Entity player = simulation.SpawnPlayer(1, "a", 300f, 300f);

        WalkTicks(simulation, player, 37, 0.6f, 0.8f);

        Position position = simulation.World.Get<Position>(player);
        float expectedHeight = simulation.Terrain.HeightAt(position.Value.X, position.Value.Z);
        Assert.Equal(expectedHeight, position.Value.Y, precision: 4);
    }

    [Fact]
    public void PlayerCannotLeaveTheMap()
    {
        GameSimulation simulation = GameSimulation.CreateDefault();
        Entity player = simulation.SpawnPlayer(1, "a", 2f, WorldSettings.MapSizeMeters - 2f);

        // Anda para -X e +Z por 2 segundos (10 m), mas a borda está a 2 m.
        WalkTicks(simulation, player, 40, -0.7071f, 0.7071f);

        Position position = simulation.World.Get<Position>(player);
        Assert.Equal(0f, position.Value.X);
        Assert.Equal(WorldSettings.MapSizeMeters, position.Value.Z);
    }

    [Fact]
    public void OversizedDirectionIsClampedToMaxSpeed()
    {
        GameSimulation simulation = GameSimulation.CreateDefault();
        Entity player = simulation.SpawnPlayer(1, "a", 500f, 500f);

        WalkTicks(simulation, player, 20, 100f, 0f); // tentativa de speed hack

        Assert.Equal(505f, simulation.World.Get<Position>(player).Value.X, precision: 3);
    }

    [Fact]
    public void OldOrInvalidInputIsIgnored()
    {
        GameSimulation simulation = GameSimulation.CreateDefault();
        Entity player = simulation.SpawnPlayer(1, "a", 500f, 500f);

        Assert.True(simulation.ApplyInput(player, new InputCommandMessage(5, 1f, 0f, 0f, 0f)));
        Assert.False(simulation.ApplyInput(player, new InputCommandMessage(4, -1f, 0f, 0f, 0f)));        // mais velho
        Assert.False(simulation.ApplyInput(player, new InputCommandMessage(6, float.NaN, 0f, 0f, 0f))); // NaN

        Assert.Single(simulation.World.Get<Player>(player).PendingInputs);
    }

    [Fact]
    public void ServerAppliesOneQueuedInputPerTickInOrder()
    {
        GameSimulation simulation = GameSimulation.CreateDefault();
        Entity player = simulation.SpawnPlayer(1, "a", 500f, 500f);

        // Dois inputs chegam juntos (rajada da rede): devem valer em dois ticks seguidos, não se sobrescrever.
        simulation.ApplyInput(player, new InputCommandMessage(1, 1f, 0f, 0f, 0f));
        simulation.ApplyInput(player, new InputCommandMessage(2, 0f, 0f, 1f, 0f));

        simulation.Tick(TickSeconds);
        Assert.Equal(1u, simulation.World.Get<Player>(player).LastProcessedSequence);
        simulation.Tick(TickSeconds);
        Assert.Equal(2u, simulation.World.Get<Player>(player).LastProcessedSequence);

        Position position = simulation.World.Get<Position>(player);
        Assert.Equal(500.25f, position.Value.X, precision: 3);
        Assert.Equal(500.25f, position.Value.Z, precision: 3);
    }

    [Fact]
    public void WithoutNewInputTheLastDirectionContinues()
    {
        GameSimulation simulation = GameSimulation.CreateDefault();
        Entity player = simulation.SpawnPlayer(1, "a", 500f, 500f);

        simulation.ApplyInput(player, new InputCommandMessage(1, 1f, 0f, 0f, 0f));
        simulation.Tick(TickSeconds);
        simulation.Tick(TickSeconds); // input do tick 2 "se perdeu"

        Assert.Equal(500.5f, simulation.World.Get<Position>(player).Value.X, precision: 3);
    }

    [Fact]
    public void InputFloodDoesNotSpeedUpThePlayer()
    {
        GameSimulation simulation = GameSimulation.CreateDefault();
        Entity player = simulation.SpawnPlayer(1, "a", 500f, 500f);

        for (uint sequence = 1; sequence <= 100; sequence++)
        {
            simulation.ApplyInput(player, new InputCommandMessage(sequence, 1f, 0f, 0f, 0f));
        }
        simulation.Tick(TickSeconds);

        Assert.Equal(500.25f, simulation.World.Get<Position>(player).Value.X, precision: 3);
        Assert.True(simulation.World.Get<Player>(player).PendingInputs.Count < Player.MaxQueuedInputs);
    }

    [Fact]
    public void SnapshotReportsLastProcessedInput()
    {
        GameSimulation simulation = GameSimulation.CreateDefault();
        Entity player = simulation.SpawnPlayer(1, "a", 500f, 500f);

        WalkTicks(simulation, player, 3, 1f, 0f, firstSequence: 10);

        Assert.Equal(12u, simulation.BuildSnapshotFor(player).LastProcessedInputSequence);
    }
}
