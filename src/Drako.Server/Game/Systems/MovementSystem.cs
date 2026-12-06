using Drako.Core.Ecs;
using Drako.Core.Math;
using Drako.Server.Game.Components;

namespace Drako.Server.Game.Systems;

/// <summary>
/// Move toda entidade que tem Position e Velocity. Mantém a entidade dentro do mapa
/// e colada no chão (a altura Y vem sempre do terreno).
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

            Vector3 moved = position.Value + velocities.Get(entity).Value * deltaSeconds;
            float x = Math.Clamp(moved.X, 0f, _terrain.SizeMeters);
            float z = Math.Clamp(moved.Z, 0f, _terrain.SizeMeters);
            position.Value = new Vector3(x, _terrain.HeightAt(x, z), z);

            positions.Set(entity, position);
        }
    }
}
