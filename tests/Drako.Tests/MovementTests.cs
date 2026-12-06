using Drako.Core.Ecs;
using Drako.Protocol.Messages;
using Drako.Server.Game;
using Drako.Server.Game.Components;

namespace Drako.Tests;

public class MovementTests
{
    private const float TickSeconds = 0.05f;

    private static void RunTicks(GameSimulation simulation, int count)
    {
        for (int i = 0; i < count; i++)
        {
            simulation.Tick(TickSeconds);
        }
    }

    [Fact]
    public void PlayerMovesAtFiveMetersPerSecond()
    {
        GameSimulation simulation = GameSimulation.CreateDefault();
        Entity player = simulation.SpawnPlayer(peerId: 1, "a", x: 500f, z: 500f);

        simulation.ApplyInput(player, new InputCommandMessage(1, 1f, 0f, 0f, 0f));
        RunTicks(simulation, 20); // 1 segundo

        Position position = simulation.World.Get<Position>(player);
        Assert.Equal(505f, position.Value.X, precision: 3);
        Assert.Equal(500f, position.Value.Z, precision: 3);
    }

    [Fact]
    public void PlayerFollowsTerrainHeight()
    {
        GameSimulation simulation = GameSimulation.CreateDefault();
        Entity player = simulation.SpawnPlayer(1, "a", 300f, 300f);

        simulation.ApplyInput(player, new InputCommandMessage(1, 0.6f, 0f, 0.8f, 0f));
        RunTicks(simulation, 37);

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
        simulation.ApplyInput(player, new InputCommandMessage(1, -0.7071f, 0f, 0.7071f, 0f));
        RunTicks(simulation, 40);

        Position position = simulation.World.Get<Position>(player);
        Assert.Equal(0f, position.Value.X);
        Assert.Equal(WorldSettings.MapSizeMeters, position.Value.Z);
    }

    [Fact]
    public void OversizedDirectionIsClampedToMaxSpeed()
    {
        GameSimulation simulation = GameSimulation.CreateDefault();
        Entity player = simulation.SpawnPlayer(1, "a", 500f, 500f);

        simulation.ApplyInput(player, new InputCommandMessage(1, 100f, 0f, 0f, 0f)); // tentativa de speed hack
        RunTicks(simulation, 20);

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

        Assert.Equal(1f, simulation.World.Get<Player>(player).InputDirection.X);
    }
}
