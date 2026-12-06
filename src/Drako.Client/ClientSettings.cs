using Drako.Protocol;

namespace Drako.Client;

/// <summary>Constantes do cliente de teste.</summary>
public static class ClientSettings
{
    public const string ServerHost = "localhost";
    public const int ServerPort = ProtocolInfo.DefaultPort;

    public const int WindowSizePixels = 800;

    /// <summary>Zoom da visão de cima: 4 pixels por metro mostram 200 x 200 m.</summary>
    public const float PixelsPerMeter = 4f;

    /// <summary>Mesmo valor do servidor; usado só para desenhar a grade de chunks.</summary>
    public const float ChunkSizeMeters = 32f;
}
