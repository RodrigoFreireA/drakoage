using Drako.Core.Ecs;
using Drako.Core.Math;
using Drako.Game;
using Drako.Protocol.Messages;
using Drako.Server.Game.Components;
using Drako.Server.Game.Systems;
using Drako.Server.Persistence;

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
        // Jogadores só se movem ao consumir um frame; MovementSystem fica disponível para entidades não jogador.
        _systems = new List<ISystem>
        {
            new PlayerInputSystem(terrain),
            new MovementSystem(terrain),
        };
    }

    public World World { get; } = new();
    public Terrain Terrain { get; }
    public uint CurrentTick { get; private set; }

    public static GameSimulation CreateDefault() => new GameSimulation(MovementRules.CreateWorldTerrain());

    /// <summary>Cria a entidade de um jogador parado no ponto (x, z), já apoiada no terreno.</summary>
    public Entity SpawnPlayer(int peerId, long accountId, string name, float x, float z, float yaw = 0f)
    {
        Entity entity = World.CreateEntity();
        World.Set(entity, new Position { Value = new Vector3(x, Terrain.HeightAt(x, z), z), Yaw = yaw });
        World.Set(entity, new Player
        {
            PeerId = peerId,
            Name = name,
            AccountId = accountId,
            PendingInputs = new Queue<QueuedInput>(),
        });
        return entity;
    }

    public Entity SpawnPlayer(int peerId, string name, float x, float z) => SpawnPlayer(peerId, peerId, name, x, z);

    public CharacterRecord CaptureCharacter(Entity entity)
    {
        Player player = World.Get<Player>(entity);
        Position position = World.Get<Position>(entity);
        return new CharacterRecord(player.AccountId, player.Name, position.Value.X, position.Value.Y, position.Value.Z, position.Yaw);
    }

    public void RemoveEntity(Entity entity) => World.DestroyEntity(entity);

    /// <summary>
    /// Enfileira frames novos em ordem. Retorna quantos foram aceitos.
    /// </summary>
    public int ApplyInput(Entity entity, InputCommandMessage input)
    {
        if (!World.Has<Player>(entity))
        {
            return 0;
        }
        Player player = World.Get<Player>(entity);
        int accepted = 0;
        foreach (InputFrame frame in input.Frames)
        {
            if (frame.Sequence <= player.LastReceivedSequence ||
                !float.IsFinite(frame.DirectionX) || !float.IsFinite(frame.DirectionY) ||
                !float.IsFinite(frame.DirectionZ) || !float.IsFinite(frame.Yaw))
            {
                continue;
            }

            if (player.PendingInputs.Count >= Player.MaxQueuedInputs)
            {
                player.PendingInputs.Dequeue(); // Fila cheia: remove o frame mais antigo para preservar os recentes.
            }
            Vector3 direction = MovementRules.SanitizeDirection(frame.DirectionX, frame.DirectionZ);
            player.PendingInputs.Enqueue(new QueuedInput(frame.Sequence, direction, frame.Yaw));
            player.LastReceivedSequence = frame.Sequence;
            accepted++;
        }
        World.Set(entity, player);
        return accepted;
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
        uint lastProcessedInput = World.Has<Player>(viewer) ? World.Get<Player>(viewer).LastProcessedSequence : 0;
        return new SnapshotMessage(CurrentTick, lastProcessedInput, visible);
    }
}
