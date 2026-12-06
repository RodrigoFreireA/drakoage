namespace Drako.Core.Ecs;

/// <summary>
/// Contém todas as entidades vivas e um <see cref="ComponentStore{T}"/> por tipo de componente.
/// Não é thread-safe: deve ser usado apenas pela thread da simulação.
/// </summary>
public sealed class World
{
    private int _nextEntityId = 1;
    private readonly HashSet<int> _aliveEntityIds = new();
    private readonly Dictionary<Type, IComponentStore> _storesByComponentType = new();

    public int EntityCount => _aliveEntityIds.Count;

    public Entity CreateEntity()
    {
        var entity = new Entity(_nextEntityId);
        _nextEntityId++;
        _aliveEntityIds.Add(entity.Id);
        return entity;
    }

    public bool IsAlive(Entity entity) => _aliveEntityIds.Contains(entity.Id);

    /// <summary>Remove a entidade e todos os seus componentes. Ids nunca são reutilizados.</summary>
    public void DestroyEntity(Entity entity)
    {
        if (!_aliveEntityIds.Remove(entity.Id))
        {
            return;
        }
        foreach (IComponentStore store in _storesByComponentType.Values)
        {
            store.Remove(entity);
        }
    }

    /// <summary>Devolve o armazenamento do tipo T, criando-o na primeira vez.</summary>
    public ComponentStore<T> Store<T>() where T : struct
    {
        if (_storesByComponentType.TryGetValue(typeof(T), out IComponentStore? existing))
        {
            return (ComponentStore<T>)existing;
        }
        var created = new ComponentStore<T>();
        _storesByComponentType[typeof(T)] = created;
        return created;
    }

    // Atalhos para as operações mais comuns, para o código de jogo ficar curto.
    public void Set<T>(Entity entity, T component) where T : struct => Store<T>().Set(entity, component);
    public T Get<T>(Entity entity) where T : struct => Store<T>().Get(entity);
    public bool Has<T>(Entity entity) where T : struct => Store<T>().Has(entity);
}
