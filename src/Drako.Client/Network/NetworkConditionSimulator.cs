namespace Drako.Client.Network;

/// <summary>
/// Simula condições ruins no cliente porque a LiteNetLib NuGet Release não inclui
/// a simulação de perda e latência, disponível apenas em builds DEBUG/SIMULATE_NETWORK.
/// </summary>
public sealed class NetworkConditionSimulator
{
    private sealed record ScheduledPacket(byte[] Bytes, double DueSeconds, long Order);

    private readonly NetworkSimulationSettings _settings;
    private readonly Random _random;
    private readonly List<ScheduledPacket> _packets = new();
    private long _nextOrder;
    private double _lastReliableDueSeconds;

    public NetworkConditionSimulator(NetworkSimulationSettings settings, Random random)
    {
        _settings = settings;
        _random = random;
    }

    public void Enqueue(byte[] packet, bool reliable, double nowSeconds)
    {
        if (!reliable && _settings.PacketLossPercent > 0 && _random.Next(100) < _settings.PacketLossPercent)
        {
            return;
        }

        int latencyMs = _settings.MinLatencyMs == _settings.MaxLatencyMs
            ? _settings.MinLatencyMs
            : (int)_random.NextInt64(_settings.MinLatencyMs, (long)_settings.MaxLatencyMs + 1);
        double dueSeconds = nowSeconds + latencyMs / 1000d;
        if (reliable)
        {
            dueSeconds = System.Math.Max(dueSeconds, _lastReliableDueSeconds);
            _lastReliableDueSeconds = dueSeconds;
        }
        _packets.Add(new ScheduledPacket(packet, dueSeconds, _nextOrder++));
    }

    public List<byte[]> TakeDuePackets(double nowSeconds)
    {
        List<ScheduledPacket> due = _packets
            .Where(packet => packet.DueSeconds <= nowSeconds)
            .OrderBy(packet => packet.DueSeconds)
            .ThenBy(packet => packet.Order)
            .ToList();
        foreach (ScheduledPacket packet in due)
        {
            _packets.Remove(packet);
        }
        return due.Select(packet => packet.Bytes).ToList();
    }
}
