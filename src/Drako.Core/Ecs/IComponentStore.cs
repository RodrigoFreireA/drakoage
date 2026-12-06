namespace Drako.Core.Ecs;

/// <summary>
/// Parte não genérica de um <see cref="ComponentStore{T}"/>.
/// Existe só para o <see cref="World"/> conseguir remover uma entidade de todos os armazenamentos.
/// </summary>
public interface IComponentStore
{
    void Remove(Entity entity);
}
