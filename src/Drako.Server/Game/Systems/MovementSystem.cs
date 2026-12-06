using Drako.Core.Ecs;
using Drako.Game;
using Drako.Server.Game.Components;

namespace Drako.Server.Game.Systems;

/// <summary>
/// Move toda entidade que tem Position e Velocity, usando as mesmas regras que o cliente usa na predição
/// (<see cref="MovementRules.Move"/>): dentro do mapa e colada no chão.
/// </summary>
public sealed class MovementSystem : ISystem
{
    private readonly Terrain _terrain;

    public MovementSystem(Terrain terrain)
    {
        _terrain = terrain;
    }

    public void Update(World world, float deltaSeconds)
    {
        ComponentStore<Velocity> velocities = world.Store<Velocity>();
        ComponentStore<Position> positions = world.Store<Position>();

        foreach (Entity entity in velocities.Entities())
        {
            if (!positions.TryGet(entity, out Position position))
            {
                continue;
            }
            position.Value = MovementRules.Move(position.Value, velocities.Get(entity).Value, deltaSeconds, _terrain);
            positions.Set(entity, position);
        }
    }
}
