using Drako.Core.Math;
using Drako.Game;
using Drako.Protocol.Messages;
using Raylib_cs;

namespace Drako.Client;

/// <summary>
/// Janela Raylib com visão de cima (plano XZ). Câmera centrada no próprio jogador.
/// Sem arte: grade de chunks, círculos para entidades (verde = você, vermelho = outros).
/// Você aparece na posição prevista (responde na hora); os outros aparecem interpolados.
/// </summary>
public static class ClientWindow
{
    /// <summary>
    /// screenshotAfterSeconds: se informado, salva um print e fecha (uso em testes).
    /// screenshotFile deve ser só o nome do arquivo: o Raylib sempre salva na pasta atual.
    /// </summary>
    public static void Run(double? screenshotAfterSeconds, string screenshotFile, string accountName = "jogador", string password = "jogador123")
    {
        var session = new ClientSession(accountName, password);
        session.Connect(ClientSettings.ServerHost, ClientSettings.ServerPort);

        Raylib.InitWindow(ClientSettings.WindowSizePixels, ClientSettings.WindowSizePixels, "drakoage - cliente de teste");
        Raylib.SetTargetFPS(60);

        while (!Raylib.WindowShouldClose())
        {
            (float directionX, float directionZ) = ReadWasd();
            session.Update(directionX, directionZ);

            Raylib.BeginDrawing();
            Draw(session);
            Raylib.EndDrawing();

            if (screenshotAfterSeconds != null && session.NowSeconds >= screenshotAfterSeconds.Value)
            {
                Raylib.TakeScreenshot(screenshotFile);
                break;
            }
        }

        Raylib.CloseWindow();
        session.Disconnect();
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

    private static void Draw(ClientSession session)
    {
        Raylib.ClearBackground(new Color(30, 34, 40, 255));

        if (session.PredictedSelfPosition is not Vector3 me)
        {
            if (session.Network.LoginRejectionReason is string reason)
            {
                Raylib.DrawText("Login rejeitado: " + reason, 20, 20, 20, Color.Red);
                return;
            }
            Raylib.DrawText("Conectando em " + ClientSettings.ServerHost + ":" + ClientSettings.ServerPort + "...", 20, 20, 20, Color.LightGray);
            return;
        }

        DrawChunkGrid(me.X, me.Z);

        List<EntityState> others = session.OtherEntities();
        foreach (EntityState other in others)
        {
            DrawEntity(other.X, other.Z, other.Yaw, me, isSelf: false);
        }
        DrawEntity(me.X, me.Z, session.CurrentYaw, me, isSelf: true);

        string info = $"tick {session.Network.LatestSnapshot?.Tick} | entidade {session.Network.MyEntityId} | " +
                      $"pos ({me.X:F1}, {me.Y:F1}, {me.Z:F1}) | outros {others.Count} | erro predição {session.LastPredictionErrorMeters:F2} m";
        Raylib.DrawText(info, 10, 10, 18, Color.RayWhite);
        Raylib.DrawText("WASD para andar", 10, ClientSettings.WindowSizePixels - 28, 18, Color.Gray);
    }

    private static void DrawEntity(float worldX, float worldZ, float yaw, Vector3 camera, bool isSelf)
    {
        (int screenX, int screenY) = WorldToScreen(worldX, worldZ, camera.X, camera.Z);
        Raylib.DrawCircle(screenX, screenY, isSelf ? 8f : 7f, isSelf ? Color.Green : Color.Red);

        // Pequena linha mostrando para onde a entidade está virada.
        int lookX = screenX + (int)(MathF.Sin(yaw) * 14f);
        int lookY = screenY + (int)(MathF.Cos(yaw) * 14f);
        Raylib.DrawLine(screenX, screenY, lookX, lookY, Color.White);
    }

    private static void DrawChunkGrid(float cameraX, float cameraZ)
    {
        float halfViewMeters = ClientSettings.WindowSizePixels / 2f / ClientSettings.PixelsPerMeter;
        float chunk = WorldSettings.ChunkSizeMeters;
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
