namespace Drako.Server.Game;

/// <summary>
/// Índice de um chunk (quadrado de 32x32 m) no plano XZ.
/// Chunks são usados para decidir o que cada jogador recebe (área de interesse).
/// </summary>
public readonly record struct ChunkCoord(int X, int Z)
{
    public static ChunkCoord FromPosition(float x, float z)
    {
        int chunkX = (int)MathF.Floor(x / WorldSettings.ChunkSizeMeters);
        int chunkZ = (int)MathF.Floor(z / WorldSettings.ChunkSizeMeters);
        return new ChunkCoord(chunkX, chunkZ);
    }

    /// <summary>true se o outro chunk está no bloco 3x3 centrado neste (inclui ele mesmo).</summary>
    public bool IsNeighborOf(ChunkCoord other)
    {
        return Math.Abs(X - other.X) <= 1 && Math.Abs(Z - other.Z) <= 1;
    }
}
