namespace Drako.Client.Network;

/// <summary>Parâmetros da simulação de condições ruins de rede no cliente.</summary>
public sealed record NetworkSimulationSettings(int PacketLossPercent, int MinLatencyMs, int MaxLatencyMs)
{
    public static readonly NetworkSimulationSettings None = new(0, 0, 0);

    public bool IsEnabled => PacketLossPercent > 0 || MinLatencyMs > 0 || MaxLatencyMs > 0;
}
