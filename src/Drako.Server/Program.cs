using System.Diagnostics;
using Drako.Core.Time;
using Drako.Protocol;
using Drako.Server;
using Drako.Server.Game;
using Drako.Server.Network;
using Drako.Server.Persistence;

// Ponto de entrada do servidor. Uso: Drako.Server [porta] [arquivoBanco]
Console.OutputEncoding = System.Text.Encoding.UTF8; // acentos corretos também quando a saída vai para arquivo
int port = args.Length > 0 ? int.Parse(args[0]) : ProtocolInfo.DefaultPort;
string databasePath = args.Length > 1 ? args[1] : ServerSettings.DefaultDatabasePath;

GameSimulation simulation = GameSimulation.CreateDefault();
var persistence = new PersistenceWorker(databasePath, ServerSettings.AllowAutoRegister);
await persistence.Ready;
var server = new GameServer(simulation, persistence);
server.Start(port);
Console.WriteLine($"Servidor drakoage ouvindo UDP {port}. Ctrl+C para parar.");
Console.WriteLine($"Banco SQLite: {Path.GetFullPath(databasePath)}");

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
    server.ProcessCompletedLogins();

    double now = clock.Elapsed.TotalSeconds;
    tickLoop.Advance(now - lastTime, tick =>
    {
        simulation.Tick(tickSeconds);
        server.SendSnapshots();
        if (tick % (FixedTickLoop.DefaultTicksPerSecond * ServerSettings.AutoSaveIntervalSeconds) == 0)
        {
            server.SaveAllPlayers();
        }
        if (tick % (FixedTickLoop.DefaultTicksPerSecond * 10) == 0)
        {
            Console.WriteLine($"[jogo] tick {simulation.CurrentTick}, jogadores: {server.PlayerCount}");
        }
    });
    lastTime = now;

    Thread.Sleep(1); // evita usar 100% de CPU; o tick continua preciso graças ao acumulador
}

server.SaveAllPlayers();
persistence.Stop();
server.Stop();
Console.WriteLine("Servidor parado.");
