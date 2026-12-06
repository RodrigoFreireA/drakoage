using Drako.Core.Ecs;
using Drako.Game;
using Drako.Protocol.Messages;
using Drako.Server.Game;

namespace Drako.Tests;

public class InterestAreaTests
{
    [Fact]
    public void ChunkCoordUsesThirtyTwoMeterSquares()
    {
        Assert.Equal(new ChunkCoord(0, 0), ChunkCoord.FromPosition(0f, 31.9f));
        Assert.Equal(new ChunkCoord(1, 2), ChunkCoord.FromPosition(32f, 64f));
    }

    [Fact]
    public void SnapshotContainsOnlyEntitiesInNeighborChunks()
    {
        GameSimulation simulation = GameSimulation.CreateDefault();
        // Viewer no chunk (16, 16) = metros 512..544.
        Entity viewer = simulation.SpawnPlayer(1, "viewer", 520f, 520f);
        Entity sameChunk = simulation.SpawnPlayer(2, "mesmo", 530f, 530f);
        Entity neighborChunk = simulation.SpawnPlayer(3, "vizinho", 490f, 570f);   // chunk (15, 17)
        Entity farChunk = simulation.SpawnPlayer(4, "longe", 600f, 520f);          // chunk (18, 16): 2 chunks de distância

        SnapshotMessage snapshot = simulation.BuildSnapshotFor(viewer);
        var ids = snapshot.Entities.Select(e => e.EntityId).ToList();

        Assert.Contains(viewer.Id, ids);
        Assert.Contains(sameChunk.Id, ids);
        Assert.Contains(neighborChunk.Id, ids);
        Assert.DoesNotContain(farChunk.Id, ids);
        Assert.Equal(viewer.Id, ids[0]); // o próprio jogador é o mais próximo
    }

    [Fact]
    public void SnapshotIsLimitedToMaxEntities()
    {
        GameSimulation simulation = GameSimulation.CreateDefault();
        Entity viewer = simulation.SpawnPlayer(0, "viewer", 520f, 520f);
        for (int i = 1; i <= SnapshotMessage.MaxEntities + 10; i++)
        {
            simulation.SpawnPlayer(i, "npc", 520f + i * 0.1f, 520f);
        }

        SnapshotMessage snapshot = simulation.BuildSnapshotFor(viewer);

        Assert.Equal(SnapshotMessage.MaxEntities, snapshot.Entities.Count);
    }
}
