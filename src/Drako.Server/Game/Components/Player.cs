using Drako.Core.Math;

namespace Drako.Server.Game.Components;

/// <summary>
/// Marca a entidade como controlada por um jogador conectado e guarda os inputs dele.
/// O cliente manda um input por tick; o servidor aplica exatamente um por tick, na ordem,
/// para que a predição do cliente (que também anda um input por tick) bata com o servidor.
/// </summary>
public struct Player
{
    /// <summary>Quantos inputs podem esperar na fila. Mais que isso só aumentaria o atraso, então os mais velhos saem.</summary>
    public const int MaxQueuedInputs = 6;

    /// <summary>Id da conexão de rede (LiteNetLib) dona desta entidade.</summary>
    public int PeerId;

    public string Name;

    /// <summary>
    /// Inputs recebidos e ainda não aplicados. Fila é um objeto: cópias deste struct compartilham a mesma fila.
    /// </summary>
    public Queue<QueuedInput> PendingInputs;

    /// <summary>Maior sequência já recebida. Inputs com número menor ou igual chegaram atrasados e são ignorados.</summary>
    public uint LastReceivedSequence;

    /// <summary>Maior sequência já aplicada na simulação. Vai no Snapshot para o cliente reconciliar.</summary>
    public uint LastProcessedSequence;

    /// <summary>Direção em uso (comprimento até 1). Se faltar input num tick, a última direção continua valendo.</summary>
    public Vector3 CurrentDirection;

    public float CurrentYaw;
}
