using Drako.Protocol.Messages;

namespace Drako.Client;

/// <summary>
/// Cliente sem janela, para testes automáticos: conecta, anda em círculo e registra o que recebe.
/// Retorna 0 se recebeu Welcome, snapshots e viu a própria posição mudar; senão 1.
/// Também mede o erro da predição (deve ficar perto de zero numa rede local).
/// </summary>
public static class BotRunner
{
    public static int Run(double durationSeconds)
    {
        var session = new ClientSession("bot");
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
        Console.WriteLine($"[bot] resumo: welcome={receivedWelcome}, snapshots={session.Network.SnapshotsReceived}, " +
                          $"posição mudou={moved}, maior erro de predição={session.MaxPredictionErrorMeters:F3} m");
        return receivedWelcome && session.Network.SnapshotsReceived > 0 && moved ? 0 : 1;
    }
}
