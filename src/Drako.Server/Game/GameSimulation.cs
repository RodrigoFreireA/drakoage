using Drako.Core.Ecs;
using Drako.Core.Math;
using Drako.Protocol.Messages;
using Drako.Server.Game.Components;
using Drako.Server.Game.Systems;

namespace Drako.Server.Game;

/// <summary>
/// O mundo do jogo sem nada de rede: entidades, terreno e a ordem dos sistemas por tick.
/// A camada de rede (<see cref="Network.GameServer"/>) só chama os métodos públicos daqui.
/// </summary>
public sealed class GameSimulation
{
    private readonly List<ISystem> _systems;

    public GameSimulation(Terrain terrain)
    {
        Terrain = terrain;
        // A ordem importa: primeiro o input vira velocidade, depois a velocidade move a posição.
        _systems = new List<ISystem>
        {
            new PlayerInputSystem(),
            new MovementSystem(terrain),
        };
    }

    public World World { get; } = new();
    public Terrain Terrain { get; }
    public uint CurrentTick { get; private set; }

    public static GameSimulation CreateDefault()
    {
        var terrain = new Terrain(WorldSettings.TerrainSeed, WorldSettings.MapSizeMeters, WorldSettings.MaxTerrainHeightMeters);
        return new GameSimulation(terrain);
    }

    /// <summary>Cria a entidade de um jogador parado no ponto (x, z), já apoiada no terreno.</summary>
    public Entity SpawnPlayer(int peerId, string name, float x, float z)
    {
        Entity entity = World.CreateEntity();
        World.Set(entity, new Position { Value = new Vector3(x, Terrain.HeightAt(x, z), z), Yaw = 0f });
        World.Set(entity, new Velocity { Value = Vector3.Zero });
        World.Set(entity, new Player { PeerId = peerId, Name = name, InputDirection = Vector3.Zero, LastInputSequence = 0 });
        return entity;
    }

    public void RemoveEntity(Entity entity) => World.DestroyEntity(entity);

    /// <summary>
    /// Guarda o input para o próximo tick. Retorna false se ele foi descartado
    /// (fora de ordem, repetido ou com números inválidos).
    /// </summary>
    public bool ApplyInput(Entity entity, InputCommandMessage input)
    {
        if (!World.Has<Player>(entity))
        {
            return false;
        }
        if (!float.IsFinite(input.DirectionX) || !float.IsFinite(input.DirectionZ) || !float.IsFinite(input.Yaw))
        {
            return false;
        }

        Player player = World.Get<Player>(entity);
        if (input.Sequence <= player.LastInputSequence)
        {
            return false;
        }

        // Só X e Z importam para andar: a altura é decidida pelo terreno.
        // Direção com comprimento maior que 1 é reduzida para impedir andar mais rápido que o permitido.
        var direction = new Vector3(input.DirectionX, 0f, input.DirectionZ);
        if (direction.Length() > 1f)
        {
            direction = direction.Normalized();
        }

        player.InputDirection = direction;
        player.InputYaw = input.Yaw;
        player.LastInputSequence = input.Sequence;
        World.Set(entity, player);
        return true;
    }

    /// <summary>Avança a simulação um tick fixo.</summary>
    public void Tick(float deltaSeconds)
    {
        CurrentTick++;
        foreach (ISystem system in _systems)
        {
            system.Update(World, deltaSeconds);
        }
    }

    public SnapshotMessage BuildSnapshotFor(Entity viewer)
    {
        List<EntityState> visible = InterestArea.CollectVisible(World, viewer, SnapshotMessage.MaxEntities);
        return new SnapshotMessage(CurrentTick, visible);
    }
}
