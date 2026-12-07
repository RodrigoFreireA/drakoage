using Drako.Core.Ecs;
using Drako.Game;
using Drako.Protocol;
using Drako.Protocol.Messages;
using Drako.Server.Game.Components;

namespace Drako.Server.Game;

/// <summary>
/// Decide quais entidades um jogador deve receber: só as que estão no bloco 3x3 de chunks
/// ao redor dele. Assim o tráfego não cresce com o tamanho do mundo.
/// </summary>
public static class InterestArea
{
    /// <summary>
    /// Entidades visíveis para o viewer (inclui ele mesmo), da mais próxima para a mais distante,
    /// limitadas a maxEntities.
    /// </summary>
    public static List<EntityState> CollectVisible(World world, Entity viewer, int maxEntities)
    {
        ComponentStore<Position> positions = world.Store<Position>();
        Position viewerPosition = positions.Get(viewer);
        ChunkCoord viewerChunk = ChunkCoord.FromPosition(viewerPosition.Value.X, viewerPosition.Value.Z);

        // Percorre todas as entidades. Com milhares de entidades, trocar por um índice por chunk.
        var visible = new List<EntityState>();
        foreach (Entity entity in positions.Entities())
        {
            Position position = positions.Get(entity);
            ChunkCoord chunk = ChunkCoord.FromPosition(position.Value.X, position.Value.Z);
            if (chunk.IsNeighborOf(viewerChunk))
            {
                Health health = world.Has<Health>(entity) ? world.Get<Health>(entity) : default;
                EntityKind kind = world.Has<Player>(entity) ? EntityKind.Player : world.Has<Loot>(entity) ? EntityKind.Loot : EntityKind.Monster;
                visible.Add(new EntityState(entity.Id, position.Value.X, position.Value.Y, position.Value.Z, position.Yaw, kind, health.Current, health.Max));
            }
        }

        visible.Sort((a, b) => DistanceSquared(a, viewerPosition).CompareTo(DistanceSquared(b, viewerPosition)));
        if (visible.Count > maxEntities)
        {
            visible.RemoveRange(maxEntities, visible.Count - maxEntities);
        }
        return visible;
    }

    private static float DistanceSquared(EntityState state, Position position)
    {
        float dx = state.X - position.Value.X;
        float dz = state.Z - position.Value.Z;
        return dx * dx + dz * dz;
    }
}
