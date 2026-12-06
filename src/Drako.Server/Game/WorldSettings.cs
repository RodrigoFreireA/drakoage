namespace Drako.Server.Game;

/// <summary>Números fixos do mundo. Todas as distâncias em metros, tempos em segundos.</summary>
public static class WorldSettings
{
    /// <summary>Lado do mapa quadrado. Posições válidas vão de 0 até este valor em X e em Z.</summary>
    public const float MapSizeMeters = 1024f;

    /// <summary>Lado de um chunk. O mapa tem 1024 / 32 = 32 chunks por lado.</summary>
    public const float ChunkSizeMeters = 32f;

    public const float PlayerSpeedMetersPerSecond = 5f;

    /// <summary>Altura máxima do terreno gerado.</summary>
    public const float MaxTerrainHeightMeters = 40f;

    public const int TerrainSeed = 1234;

    public const int MaxPlayerNameLength = 24;
}
