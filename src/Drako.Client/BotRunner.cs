using Drako.Protocol.Messages;
using Drako.Client.Network;

namespace Drako.Client;

/// <summary>
/// Cliente sem janela, para testes automáticos: conecta, anda em círculo e registra o que recebe.
/// Retorna 0 se recebeu Welcome, snapshots e viu a própria posição mudar; senão 1.
/// Também mede o erro da predição (deve ficar perto de zero numa rede local).
/// </summary>
public static class BotRunner
{
    public static int Run(double durationSeconds, int packetLossPercent = 0, int latencyMs = 0, string accountName = "bot", string password = "bot12345")
    {
        if (packetLossPercent is < 0 or > 100 || latencyMs < 0 || latencyMs > int.MaxValue - 20)
        {
            Console.Error.WriteLine("Uso: bot [segundos] [perdaPercentual: 0-100] [latenciaMs: >= 0]");
            return 1;
        }

        NetworkSimulationSettings requestedSettings = new(packetLossPercent, latencyMs, latencyMs + 20);
        NetworkSimulationSettings simulationSettings = requestedSettings.IsEnabled
            ? requestedSettings
            : NetworkSimulationSettings.None;
        var session = new ClientSession(accountName, password, simulationSettings);
        session.Connect(ClientSettings.ServerHost, ClientSettings.ServerPort);

        EntityState? firstServerState = null;
        EntityState? lastServerState = null;
        double nextLogSeconds = 0.5;

        while (session.NowSeconds < durationSeconds)
        {
            // Direção gira devagar: o bot anda em círculo.
            float angle = (float)session.NowSeconds * 0.5f;
            session.Update(MathF.Sin(angle), MathF.Cos(angle));

            EntityState? mine = session.Network.FindMyState();
            if (mine != null)
            {
                firstServerState ??= mine;
                lastServerState = mine;
            }
            if (session.NowSeconds >= nextLogSeconds && mine is EntityState state && session.PredictedSelfPosition is { } predicted)
            {
                nextLogSeconds += 0.5;
                Console.WriteLine($"[bot] tick {session.Network.LatestSnapshot!.Tick}: servidor=({state.X:F2}, {state.Z:F2}) " +
                                  $"previsto=({predicted.X:F2}, {predicted.Z:F2}) erro={session.LastPredictionErrorMeters:F3} m");
            }
            Thread.Sleep(1);
        }

        bool receivedWelcome = session.Network.MyEntityId != null;
        session.Disconnect();

        bool moved = firstServerState != null && lastServerState != null &&
                     (firstServerState.Value.X != lastServerState.Value.X || firstServerState.Value.Z != lastServerState.Value.Z);
        Prediction.PredictionStats stats = session.PredictionStats;
        string loginStatus = session.Network.LoginRejectionReason == null ? "ok" : $"rejeitado ({session.Network.LoginRejectionReason})";
        Console.WriteLine($"[bot] resumo: login={loginStatus}, welcome={receivedWelcome}, snapshots={session.Network.SnapshotsReceived}, " +
                          $"posição mudou={moved}, reconciliações={stats.ReconciliationCount}, " +
                          $"erros > 0,01 m={stats.ErrorsAboveThresholdCount}, erro médio={stats.AverageErrorMeters:F3} m, " +
                          $"maior erro={stats.MaxErrorMeters:F3} m, inputs sem confirmação={session.PendingInputCount}");
        if (session.Network.LoginRejectionReason != null)
        {
            return 1;
        }
        return receivedWelcome && session.Network.SnapshotsReceived > 0 && moved ? 0 : 1;
    }

}
