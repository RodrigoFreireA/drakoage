using Drako.Protocol.Messages;

namespace Drako.Client.Prediction;

/// <summary>
/// Desenha os outros jogadores um pouco no passado (<see cref="InterpolationDelaySeconds"/>),
/// interpolando entre dois snapshots. Assim eles andam suavemente mesmo recebendo posições só a 20 Hz
/// e mesmo se um pacote se perder.
/// </summary>
public sealed class SnapshotInterpolator
{
    /// <summary>Atraso de exibição: 2 ticks. Dá margem para ter sempre um snapshot "depois" do instante desenhado.</summary>
    public const double InterpolationDelaySeconds = 0.1;

    private const int MaxBufferedSnapshots = 20;

    private readonly double _tickSeconds;
    private readonly List<SnapshotMessage> _snapshots = new(); // ordenados por tick
    private double _serverTimeOffsetSeconds;
    private bool _hasOffset;

    public SnapshotInterpolator(double tickSeconds)
    {
        _tickSeconds = tickSeconds;
    }

    /// <summary>Guarda um snapshot recebido. localTimeSeconds = relógio local no momento do recebimento.</summary>
    public void Add(SnapshotMessage snapshot, double localTimeSeconds)
    {
        int insertAt = _snapshots.FindIndex(existing => existing.Tick >= snapshot.Tick);
        if (insertAt >= 0 && _snapshots[insertAt].Tick == snapshot.Tick)
        {
            return; // repetido
        }
        _snapshots.Insert(insertAt >= 0 ? insertAt : _snapshots.Count, snapshot);
        if (_snapshots.Count > MaxBufferedSnapshots)
        {
            _snapshots.RemoveAt(0);
        }

        // Diferença entre o relógio do servidor (tick * duração) e o nosso. Suavizada para o jitter da rede não tremer a imagem.
        double offset = snapshot.Tick * _tickSeconds - localTimeSeconds;
        _serverTimeOffsetSeconds = _hasOffset ? _serverTimeOffsetSeconds + (offset - _serverTimeOffsetSeconds) * 0.1 : offset;
        _hasOffset = true;
    }

    /// <summary>Estado interpolado de todas as entidades para o instante local informado.</summary>
    public List<EntityState> StatesAt(double localTimeSeconds)
    {
        var result = new List<EntityState>();
        if (_snapshots.Count == 0)
        {
            return result;
        }

        double renderTick = (localTimeSeconds + _serverTimeOffsetSeconds - InterpolationDelaySeconds) / _tickSeconds;

        // Acha o par de snapshots em volta do instante desenhado.
        SnapshotMessage older = _snapshots[0];
        SnapshotMessage? newer = null;
        foreach (SnapshotMessage snapshot in _snapshots)
        {
            if (snapshot.Tick <= renderTick)
            {
                older = snapshot;
            }
            else
            {
                newer = snapshot;
                break;
            }
        }

        if (newer == null || renderTick < older.Tick)
        {
            result.AddRange(older.Entities); // sem par: mostra o mais próximo, sem inventar posição
            return result;
        }

        float t = (float)((renderTick - older.Tick) / (newer.Tick - older.Tick));
        foreach (EntityState from in older.Entities)
        {
            EntityState? to = FindEntity(newer, from.EntityId);
            result.Add(to == null ? from : Lerp(from, to.Value, t));
        }
        return result;
    }

    private static EntityState? FindEntity(SnapshotMessage snapshot, int entityId)
    {
        foreach (EntityState state in snapshot.Entities)
        {
            if (state.EntityId == entityId)
            {
                return state;
            }
        }
        return null;
    }

    private static EntityState Lerp(EntityState from, EntityState to, float t)
    {
        return new EntityState(
            from.EntityId,
            from.X + (to.X - from.X) * t,
            from.Y + (to.Y - from.Y) * t,
            from.Z + (to.Z - from.Z) * t,
            LerpAngle(from.Yaw, to.Yaw, t), to.Kind, to.Health, to.MaxHealth);
    }

    /// <summary>Interpola ângulos pelo caminho mais curto (de 350° para 10° passa por 0°, não por 180°).</summary>
    private static float LerpAngle(float from, float to, float t)
    {
        float difference = MathF.IEEERemainder(to - from, MathF.Tau);
        return from + difference * t;
    }
}
