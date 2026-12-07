using System.Diagnostics;
using Drako.Client.Network;
using Drako.Client.Prediction;
using Drako.Core.Math;
using Drako.Core.Time;
using Drako.Game;
using Drako.Protocol.Messages;

namespace Drako.Client;

/// <summary>
/// Junta rede, predição do próprio jogador e interpolação dos outros. Janela e bot usam esta classe
/// e só decidem de onde vem o input e o que fazer com o resultado.
/// </summary>
public sealed class ClientSession
{
    private readonly GameClient _client;
    private readonly FixedTickLoop _tickLoop = new();
    private readonly LocalPlayerPredictor _predictor;
    private readonly SnapshotInterpolator _interpolator;
    private readonly PredictionStats _predictionStats = new();
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private double _lastUpdateSeconds;

    public ClientSession(string accountName, string password, NetworkSimulationSettings? simulationSettings = null)
    {
        _client = new GameClient(accountName, password, simulationSettings);
        _client.SnapshotReceived += OnSnapshotReceived;
        _client.CombatEventReceived += OnCombatEventReceived;
        _predictor = new LocalPlayerPredictor(MovementRules.CreateWorldTerrain(), (float)_tickLoop.TickSeconds);
        _interpolator = new SnapshotInterpolator(_tickLoop.TickSeconds);
    }

    public GameClient Network => _client;

    public double NowSeconds => _clock.Elapsed.TotalSeconds;

    public float CurrentYaw { get; private set; }

    /// <summary>Posição prevista do próprio jogador; null até o primeiro snapshot.</summary>
    public Vector3? PredictedSelfPosition => _predictor.HasPosition ? _predictor.Position : null;

    public float LastPredictionErrorMeters { get; private set; }

    public int PendingInputCount => _predictor.PendingInputCount;

    public PredictionStats PredictionStats => _predictionStats;
    public int? SelectedTargetId { get; private set; }
    public event Action<CombatEventMessage>? CombatEventReceived;
    public InventoryUpdateMessage? Inventory => _client.LatestInventoryUpdate;

    public void PickupNearestLoot()
    {
        if (_client.LatestSnapshot == null || PredictedSelfPosition is not Vector3 me) return;
        EntityState? loot = _client.LatestSnapshot.Entities.Where(state => state.Kind == Drako.Protocol.EntityKind.Loot)
            .OrderBy(state => DistanceSquared(state, me)).Cast<EntityState?>().FirstOrDefault();
        if (loot is EntityState state) _client.SendPickupLoot(state.EntityId);
    }

    public void Connect(string host, int port) => _client.Connect(host, port);

    public void Disconnect() => _client.Disconnect();

    /// <summary>
    /// Chame a cada frame com a direção desejada (comprimento até 1).
    /// Recebe pacotes e, a cada tick de 50 ms, envia o input e já o aplica na predição.
    /// </summary>
    public void Update(float directionX, float directionZ)
    {
        _client.PollNetwork();

        if (directionX != 0f || directionZ != 0f)
        {
            CurrentYaw = MathF.Atan2(directionX, directionZ);
        }

        double now = NowSeconds;
        _tickLoop.Advance(now - _lastUpdateSeconds, _ =>
        {
            uint? sequence = _client.SendInput(directionX, directionZ, CurrentYaw);
            if (sequence != null)
            {
                _predictor.ApplyLocalInput(sequence.Value, MovementRules.SanitizeDirection(directionX, directionZ));
            }
        });
        _lastUpdateSeconds = now;
    }

    /// <summary>Outros jogadores, interpolados no passado recente. Não inclui o próprio jogador.</summary>
    public List<EntityState> OtherEntities()
    {
        List<EntityState> states = _interpolator.StatesAt(NowSeconds);
        states.RemoveAll(state => state.EntityId == _client.MyEntityId);
        return states;
    }

    public void SelectNextTarget()
    {
        if (_client.LatestSnapshot == null || PredictedSelfPosition is not Vector3 me)
        {
            return;
        }
        List<EntityState> candidates = _client.LatestSnapshot.Entities
            .Where(state => state.EntityId != _client.MyEntityId && state.Health > 0)
            .Where(state => DistanceSquared(state, me) <= 900f)
            .OrderBy(state => DistanceSquared(state, me)).ToList();
        if (candidates.Count == 0)
        {
            return;
        }
        int current = candidates.FindIndex(state => state.EntityId == SelectedTargetId);
        SelectedTargetId = candidates[(current + 1) % candidates.Count].EntityId;
        _client.SendSelectTarget(SelectedTargetId.Value);
    }

    public void ClearTarget()
    {
        SelectedTargetId = null;
        _client.SendSelectTarget(0);
    }

    private static float DistanceSquared(EntityState state, Vector3 position)
    {
        float x = state.X - position.X;
        float y = state.Y - position.Y;
        float z = state.Z - position.Z;
        return x * x + y * y + z * z;
    }

    private void OnSnapshotReceived(SnapshotMessage snapshot)
    {
        _interpolator.Add(snapshot, NowSeconds);

        EntityState? mine = _client.FindMyState();
        if (mine == null)
        {
            return;
        }
        var serverPosition = new Vector3(mine.Value.X, mine.Value.Y, mine.Value.Z);
        LastPredictionErrorMeters = _predictor.Reconcile(serverPosition, snapshot.LastProcessedInputSequence);
        _predictionStats.RecordReconciliation(LastPredictionErrorMeters);
    }

    private void OnCombatEventReceived(CombatEventMessage combatEvent)
    {
        if (combatEvent.TargetDied && SelectedTargetId == combatEvent.TargetId)
        {
            SelectedTargetId = null;
        }
        CombatEventReceived?.Invoke(combatEvent);
    }
}
