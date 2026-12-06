using Drako.Core.Math;
using Drako.Game;

namespace Drako.Client.Prediction;

/// <summary>
/// Predição do próprio jogador: aplica cada input na hora, com as mesmas regras do servidor
/// (<see cref="MovementRules"/>), para o movimento não esperar a ida e volta pela rede.
/// Quando chega um snapshot, volta para a posição do servidor e reaplica os inputs que ele ainda não processou
/// (reconciliação). Se as contas baterem, a correção é invisível.
/// </summary>
public sealed class LocalPlayerPredictor
{
    /// <summary>Limite de inputs sem confirmação guardados (3 s a 20 Hz). Evita crescer sem fim se o servidor sumir.</summary>
    private const int MaxPendingInputs = 60;

    private readonly Terrain _terrain;
    private readonly float _tickSeconds;
    private readonly List<PredictedInput> _pendingInputs = new();

    public LocalPlayerPredictor(Terrain terrain, float tickSeconds)
    {
        _terrain = terrain;
        _tickSeconds = tickSeconds;
    }

    /// <summary>false até o primeiro snapshot com a nossa entidade: antes disso não sabemos onde estamos.</summary>
    public bool HasPosition { get; private set; }

    public Vector3 Position { get; private set; }

    public int PendingInputCount => _pendingInputs.Count;

    /// <summary>Aplica exatamente um passo para o input deste tick, como o servidor. direction já deve estar sanitizada.</summary>
    public void ApplyLocalInput(uint sequence, Vector3 direction)
    {
        if (!HasPosition)
        {
            return;
        }
        Position = MovementRules.Move(Position, MovementRules.VelocityFor(direction), _tickSeconds, _terrain);
        _pendingInputs.Add(new PredictedInput(sequence, direction, Position));
        if (_pendingInputs.Count > MaxPendingInputs)
        {
            _pendingInputs.RemoveAt(0);
        }
    }

    /// <summary>
    /// Corrige a predição com a posição autoritativa. Retorna o erro da predição em metros:
    /// distância entre onde achávamos que estaríamos após o input confirmado e onde o servidor diz que estamos.
    /// </summary>
    public float Reconcile(Vector3 serverPosition, uint lastProcessedSequence)
    {
        float errorMeters = 0f;
        foreach (PredictedInput input in _pendingInputs)
        {
            if (input.Sequence == lastProcessedSequence)
            {
                errorMeters = (input.PositionAfter - serverPosition).Length();
            }
        }

        // Inputs já processados pelo servidor não servem mais.
        _pendingInputs.RemoveAll(input => input.Sequence <= lastProcessedSequence);

        // Recomeça da verdade do servidor e reaplica o que ele ainda não viu.
        Position = serverPosition;
        HasPosition = true;
        for (int i = 0; i < _pendingInputs.Count; i++)
        {
            PredictedInput input = _pendingInputs[i];
            Position = MovementRules.Move(Position, MovementRules.VelocityFor(input.Direction), _tickSeconds, _terrain);
            _pendingInputs[i] = input with { PositionAfter = Position };
        }
        return errorMeters;
    }
}
