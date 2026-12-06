using System.Diagnostics;
using Drako.Client.Network;
using Drako.Core.Time;
using Drako.Protocol.Messages;

namespace Drako.Client;

/// <summary>
/// Cliente sem janela, para testes automáticos: conecta, anda em círculo e registra o que recebe.
/// Retorna 0 se recebeu Welcome, snapshots e viu a própria posição mudar; senão 1.
/// </summary>
public static class BotRunner
{
    public static int Run(double durationSeconds)
    {
        var client = new GameClient("bot");
        client.Connect(ClientSettings.ServerHost, ClientSettings.ServerPort);

        var tickLoop = new FixedTickLoop();
        var clock = Stopwatch.StartNew();
        double lastTime = 0;
        EntityState? firstState = null;
        EntityState? lastState = null;

        while (clock.Elapsed.TotalSeconds < durationSeconds)
        {
            client.PollNetwork();

            double now = clock.Elapsed.TotalSeconds;
            tickLoop.Advance(now - lastTime, tick =>
            {
                // Direção gira devagar: o bot anda em círculo.
                float angle = (float)now * 0.5f;
                client.SendInput(MathF.Sin(angle), MathF.Cos(angle), angle);

                EntityState? mine = client.FindMyState();
                if (mine != null)
                {
                    firstState ??= mine;
                    lastState = mine;
                }
                if (tick % 10 == 0 && mine is EntityState state)
                {
                    Console.WriteLine($"[bot] tick {client.LatestSnapshot!.Tick}: pos=({state.X:F2}, {state.Y:F2}, {state.Z:F2}) entidades visíveis={client.LatestSnapshot.Entities.Count}");
                }
            });
            lastTime = now;
            Thread.Sleep(1);
        }

        bool receivedWelcome = client.MyEntityId != null;
        client.Disconnect();

        bool moved = firstState != null && lastState != null &&
                     (firstState.Value.X != lastState.Value.X || firstState.Value.Z != lastState.Value.Z);
        Console.WriteLine($"[bot] resumo: welcome={receivedWelcome}, snapshots={client.SnapshotsReceived}, posição mudou={moved}");
        return receivedWelcome && client.SnapshotsReceived > 0 && moved ? 0 : 1;
    }
}
