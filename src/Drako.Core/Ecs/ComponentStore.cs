namespace Drako.Core.Ecs;

/// <summary>
/// Guarda todos os componentes de um único tipo T, indexados pelo id da entidade.
/// Componentes são structs: para alterar, leia com Get, mude a cópia e grave de volta com Set.
/// </summary>
public sealed class ComponentStore<T> : IComponentStore where T : struct
{
    private readonly Dictionary<int, T> _componentsByEntityId = new();

    public int Count => _componentsByEntityId.Count;

    public void Set(Entity entity, T component) => _componentsByEntityId[entity.Id] = component;

    public bool Has(Entity entity) => _componentsByEntityId.ContainsKey(entity.Id);

    /// <summary>Lança exceção se a entidade não tiver o componente. Use TryGet quando ele for opcional.</summary>
    public T Get(Entity entity) => _componentsByEntityId[entity.Id];

    public bool TryGet(Entity entity, out T component) => _componentsByEntityId.TryGetValue(entity.Id, out component);

    public void Remove(Entity entity) => _componentsByEntityId.Remove(entity.Id);

    /// <summary>
    /// Lista das entidades que têm este componente. Devolve uma cópia para que o chamador
    /// possa chamar Set durante o laço sem invalidar a enumeração.
    /// </summary>
    public List<Entity> Entities()
    {
        var entities = new List<Entity>(_componentsByEntityId.Count);
        foreach (int id in _componentsByEntityId.Keys)
        {
            entities.Add(new Entity(id));
        }
        return entities;
    }
}
