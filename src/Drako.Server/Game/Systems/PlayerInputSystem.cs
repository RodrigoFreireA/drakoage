using Drako.Core.Ecs;
using Drako.Game;
using Drako.Server.Game.Components;

namespace Drako.Server.Game.Systems;

/// <summary>Concede crédito por tick e aplica somente frames disponíveis, um passo por frame.</summary>
public sealed class PlayerInputSystem : ISystem
{
    private readonly Terrain _terrain;

    public PlayerInputSystem(Terrain terrain)
    {
        _terrain = terrain;
    }

    public void Update(World world, float deltaSeconds)
    {
        ComponentStore<Player> players = world.Store<Player>();
        ComponentStore<Position> positions = world.Store<Position>();
        foreach (Entity entity in players.Entities())
        {
            Player player = players.Get(entity);
            player.InputCredit = MathF.Min(player.InputCredit + 1f, Player.MaxInputCredit);
            Position position = positions.Get(entity);
            while (player.InputCredit >= 1f && player.PendingInputs.TryDequeue(out QueuedInput input))
            {
                position.Value = MovementRules.Move(position.Value, MovementRules.VelocityFor(input.Direction), deltaSeconds, _terrain);
                position.Yaw = input.Yaw;
                player.LastProcessedSequence = input.Sequence;
                player.InputCredit -= 1f;
            }
            positions.Set(entity, position);
            players.Set(entity, player);
        }
    }
}
