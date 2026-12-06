using Drako.Client.Network;

public sealed class NetworkConditionSimulatorTests
{
    [Fact]
    public void ReliablePacketsAreNeverLostAndKeepTheirOrder()
    {
        var simulator = new NetworkConditionSimulator(new NetworkSimulationSettings(100, 0, 100), new Random(17));
        simulator.Enqueue([1], reliable: true, 0);
        simulator.Enqueue([2], reliable: true, 0);

        List<byte[]> packets = simulator.TakeDuePackets(1);

        Assert.Equal(new byte[] { 1 }, packets[0]);
        Assert.Equal(new byte[] { 2 }, packets[1]);
    }

    [Fact]
    public void OneHundredPercentLossDropsUnreliablePackets()
    {
        var simulator = new NetworkConditionSimulator(new NetworkSimulationSettings(100, 0, 0), new Random(17));
        simulator.Enqueue([1], reliable: false, 0);

        Assert.Empty(simulator.TakeDuePackets(1));
    }

    [Fact]
    public void PacketsDoNotArriveBeforeMinimumLatency()
    {
        var simulator = new NetworkConditionSimulator(new NetworkSimulationSettings(0, 50, 100), new Random(17));
        simulator.Enqueue([1], reliable: false, 0);

        // Atraso sorteado entre 50 e 100 ms: nada antes de 50 ms, e com certeza tudo até 100 ms.
        Assert.Empty(simulator.TakeDuePackets(0.049));
        Assert.Single(simulator.TakeDuePackets(0.100));
    }

    [Fact]
    public void ZeroLossAndLatencyDeliversImmediately()
    {
        var simulator = new NetworkConditionSimulator(NetworkSimulationSettings.None, new Random(17));
        simulator.Enqueue([1], reliable: false, 2);

        Assert.Equal(new byte[] { 1 }, Assert.Single(simulator.TakeDuePackets(2)));
    }
}
