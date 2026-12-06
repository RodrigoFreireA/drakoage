using Drako.Core.Ecs;
using Drako.Server.Game.Components;

namespace Drako.Server.Game.Systems;

/// <summary>Transforma o último input de cada jogador em velocidade e direção do olhar.</summary>
public sealed class PlayerInputSystem : ISystem
{
    public void Update(World world, float deltaSeconds)
    {
        ComponentStore<Player> players = world.Store<Player>();
        foreach (Entity entity in players.Entities())
        {
            Player player = players.Get(entity);

            var velocity = new Velocity { Value = player.InputDirection * WorldSettings.PlayerSpeedMetersPerSecond };
            world.Set(entity, velocity);

            Position position = world.Get<Position>(entity);
            position.Yaw = player.InputYaw;
            world.Set(entity, position);
        }
    }
}
