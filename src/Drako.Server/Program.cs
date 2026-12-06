using System.Diagnostics;
using Drako.Core.Time;
using Drako.Protocol;
using Drako.Server.Game;
using Drako.Server.Network;

// Ponto de entrada do servidor. Uso: Drako.Server [porta]
Console.OutputEncoding = System.Text.Encoding.UTF8; // acentos corretos também quando a saída vai para arquivo
int port = args.Length > 0 ? int.Parse(args[0]) : ProtocolInfo.DefaultPort;

GameSimulation simulation = GameSimulation.CreateDefault();
var server = new GameServer(simulation);
server.Start(port);
Console.WriteLine($"Servidor drakoage ouvindo UDP {port}. Ctrl+C para parar.");

bool running = true;
Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true; // deixa o laço terminar normalmente
    running = false;
};

var tickLoop = new FixedTickLoop();
float tickSeconds = (float)tickLoop.TickSeconds;
var clock = Stopwatch.StartNew();
double lastTime = clock.Elapsed.TotalSeconds;

while (running)
{
    server.PollNetwork();

    double now = clock.Elapsed.TotalSeconds;
    tickLoop.Advance(now - lastTime, tick =>
    {
        simulation.Tick(tickSeconds);
        server.SendSnapshots();
        if (tick % (FixedTickLoop.DefaultTicksPerSecond * 10) == 0)
        {
            Console.WriteLine($"[jogo] tick {simulation.CurrentTick}, jogadores: {server.PlayerCount}");
        }
    });
    lastTime = now;

    Thread.Sleep(1); // evita usar 100% de CPU; o tick continua preciso graças ao acumulador
}

server.Stop();
Console.WriteLine("Servidor parado.");
