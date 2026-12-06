namespace Drako.Server.Game.Components;

/// <summary>
/// Marca a entidade como controlada por um jogador conectado e guarda os inputs dele.
/// O jogador guarda frames pendentes e crédito para recuperar atrasos sem superar a média de um passo por tick.
/// </summary>
public struct Player
{
    /// <summary>Quantos inputs podem esperar na fila. Mais que isso só aumentaria o atraso, então os mais velhos saem.</summary>
    public const int MaxQueuedInputs = 10;

    /// <summary>Limita a recuperação de atraso a cinco passos acumulados e impede velocidade média extra.</summary>
    public const int MaxInputCredit = 5;

    /// <summary>Id da conexão de rede (LiteNetLib) dona desta entidade.</summary>
    public int PeerId;

    public string Name;
    public long AccountId;

    /// <summary>
    /// Inputs recebidos e ainda não aplicados. Fila é um objeto: cópias deste struct compartilham a mesma fila.
    /// </summary>
    public Queue<QueuedInput> PendingInputs;

    /// <summary>Maior sequência já recebida. Inputs com número menor ou igual chegaram atrasados e são ignorados.</summary>
    public uint LastReceivedSequence;

    /// <summary>Maior sequência já aplicada na simulação. Vai no Snapshot para o cliente reconciliar.</summary>
    public uint LastProcessedSequence;

    /// <summary>Crédito fracionário em passos; cada passo aplicado consome uma unidade.</summary>
    public float InputCredit;
}
