using Drako.Core.Ecs;
using Drako.Game;
using Drako.Server.Game.Components;

namespace Drako.Server.Game.Systems;

/// <summary>
/// A cada tick, tira um input da fila de cada jogador e transforma em velocidade e direção do olhar.
/// Sem input novo (pacote perdido ou atrasado), repete a última direção.
/// </summary>
public sealed class PlayerInputSystem : ISystem
{
    public void Update(World world, float deltaSeconds)
    {
        ComponentStore<Player> players = world.Store<Player>();
        foreach (Entity entity in players.Entities())
        {
            Player player = players.Get(entity);
            if (player.PendingInputs.TryDequeue(out QueuedInput input))
            {
                player.CurrentDirection = input.Direction;
                player.CurrentYaw = input.Yaw;
                player.LastProcessedSequence = input.Sequence;
                players.Set(entity, player);
            }

            world.Set(entity, new Velocity { Value = MovementRules.VelocityFor(player.CurrentDirection) });

            Position position = world.Get<Position>(entity);
            position.Yaw = player.CurrentYaw;
            world.Set(entity, position);
        }
    }
}
