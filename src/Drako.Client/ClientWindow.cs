using System.Diagnostics;
using Drako.Client.Network;
using Drako.Core.Time;
using Drako.Protocol.Messages;
using Raylib_cs;

namespace Drako.Client;

/// <summary>
/// Janela Raylib com visão de cima (plano XZ). Câmera centrada no próprio jogador.
/// Sem arte: grade de chunks, círculos para entidades (verde = você, vermelho = outros).
/// </summary>
public static class ClientWindow
{
    /// <summary>
    /// screenshotAfterSeconds: se informado, salva um print e fecha (uso em testes).
    /// screenshotFile deve ser só o nome do arquivo: o Raylib sempre salva na pasta atual.
    /// </summary>
    public static void Run(double? screenshotAfterSeconds, string screenshotFile)
    {
        var client = new GameClient("jogador");
        client.Connect(ClientSettings.ServerHost, ClientSettings.ServerPort);

        Raylib.InitWindow(ClientSettings.WindowSizePixels, ClientSettings.WindowSizePixels, "drakoage - cliente de teste");
        Raylib.SetTargetFPS(60);

        var tickLoop = new FixedTickLoop();
        var clock = Stopwatch.StartNew();
        double lastTime = 0;
        float yaw = 0f;

        while (!Raylib.WindowShouldClose())
        {
            client.PollNetwork();

            // Input é lido a cada frame, mas enviado no ritmo do servidor (20 Hz).
            (float directionX, float directionZ) = ReadWasd();
            if (directionX != 0f || directionZ != 0f)
            {
                yaw = MathF.Atan2(directionX, directionZ);
            }
            double now = clock.Elapsed.TotalSeconds;
            tickLoop.Advance(now - lastTime, _ => client.SendInput(directionX, directionZ, yaw));
            lastTime = now;

            Raylib.BeginDrawing();
            Draw(client);
            Raylib.EndDrawing();

            if (screenshotAfterSeconds != null && now >= screenshotAfterSeconds.Value)
            {
                Raylib.TakeScreenshot(screenshotFile);
                break;
            }
        }

        Raylib.CloseWindow();
        client.Disconnect();
    }

    /// <summary>W = cima (-Z), S = baixo (+Z), A = esquerda (-X), D = direita (+X). Diagonal normalizada.</summary>
    private static (float X, float Z) ReadWasd()
    {
        float x = 0f;
        float z = 0f;
        if (Raylib.IsKeyDown(KeyboardKey.W)) z -= 1f;
        if (Raylib.IsKeyDown(KeyboardKey.S)) z += 1f;
        if (Raylib.IsKeyDown(KeyboardKey.A)) x -= 1f;
        if (Raylib.IsKeyDown(KeyboardKey.D)) x += 1f;

        float length = MathF.Sqrt(x * x + z * z);
        return length > 0f ? (x / length, z / length) : (0f, 0f);
    }

    private static void Draw(GameClient client)
    {
        Raylib.ClearBackground(new Color(30, 34, 40, 255));

        EntityState? me = client.FindMyState();
        if (me == null || client.LatestSnapshot == null)
        {
            Raylib.DrawText("Conectando em " + ClientSettings.ServerHost + ":" + ClientSettings.ServerPort + "...", 20, 20, 20, Color.LightGray);
            return;
        }

        float cameraX = me.Value.X;
        float cameraZ = me.Value.Z;
        DrawChunkGrid(cameraX, cameraZ);

        foreach (EntityState entity in client.LatestSnapshot.Entities)
        {
            bool isMe = entity.EntityId == client.MyEntityId;
            (int screenX, int screenY) = WorldToScreen(entity.X, entity.Z, cameraX, cameraZ);
            Raylib.DrawCircle(screenX, screenY, isMe ? 8f : 7f, isMe ? Color.Green : Color.Red);

            // Pequena linha mostrando para onde a entidade está virada.
            int lookX = screenX + (int)(MathF.Sin(entity.Yaw) * 14f);
            int lookY = screenY + (int)(MathF.Cos(entity.Yaw) * 14f);
            Raylib.DrawLine(screenX, screenY, lookX, lookY, Color.White);
        }

        string info = $"tick {client.LatestSnapshot.Tick} | entidade {client.MyEntityId} | " +
                      $"pos ({me.Value.X:F1}, {me.Value.Y:F1}, {me.Value.Z:F1}) | visíveis {client.LatestSnapshot.Entities.Count}";
        Raylib.DrawText(info, 10, 10, 18, Color.RayWhite);
        Raylib.DrawText("WASD para andar", 10, ClientSettings.WindowSizePixels - 28, 18, Color.Gray);
    }

    private static void DrawChunkGrid(float cameraX, float cameraZ)
    {
        float halfViewMeters = ClientSettings.WindowSizePixels / 2f / ClientSettings.PixelsPerMeter;
        float chunk = ClientSettings.ChunkSizeMeters;
        var gridColor = new Color(60, 66, 76, 255);

        float firstX = MathF.Floor((cameraX - halfViewMeters) / chunk) * chunk;
        for (float x = firstX; x <= cameraX + halfViewMeters; x += chunk)
        {
            (int screenX, _) = WorldToScreen(x, cameraZ, cameraX, cameraZ);
            Raylib.DrawLine(screenX, 0, screenX, ClientSettings.WindowSizePixels, gridColor);
        }

        float firstZ = MathF.Floor((cameraZ - halfViewMeters) / chunk) * chunk;
        for (float z = firstZ; z <= cameraZ + halfViewMeters; z += chunk)
        {
            (_, int screenY) = WorldToScreen(cameraX, z, cameraX, cameraZ);
            Raylib.DrawLine(0, screenY, ClientSettings.WindowSizePixels, screenY, gridColor);
        }
    }

    /// <summary>Converte metros do mundo (X, Z) em pixels da janela, com a câmera no centro.</summary>
    private static (int X, int Y) WorldToScreen(float worldX, float worldZ, float cameraX, float cameraZ)
    {
        float half = ClientSettings.WindowSizePixels / 2f;
        int screenX = (int)(half + (worldX - cameraX) * ClientSettings.PixelsPerMeter);
        int screenY = (int)(half + (worldZ - cameraZ) * ClientSettings.PixelsPerMeter);
        return (screenX, screenY);
    }
}
