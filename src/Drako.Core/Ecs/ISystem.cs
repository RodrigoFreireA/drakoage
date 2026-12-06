namespace Drako.Core.Ecs;

/// <summary>
/// Um sistema contém lógica que roda uma vez por tick sobre os componentes do mundo.
/// </summary>
public interface ISystem
{
    void Update(World world, float deltaSeconds);
}
