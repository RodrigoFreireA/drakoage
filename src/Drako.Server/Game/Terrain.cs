namespace Drako.Server.Game;

/// <summary>
/// Terreno como mapa de altura: uma grade de alturas a cada <see cref="CellSizeMeters"/> metros,
/// gerada proceduralmente a partir de uma semente. Entre os pontos da grade a altura é interpolada.
/// Guardar uma grade (em vez de calcular ruído a cada consulta) permite trocar depois por um mapa lido de arquivo.
/// </summary>
public sealed class Terrain
{
    public const float CellSizeMeters = 4f;

    private readonly float[,] _heights; // [índice X, índice Z]
    private readonly int _pointsPerSide;

    public Terrain(int seed, float sizeMeters, float maxHeightMeters)
    {
        SizeMeters = sizeMeters;
        _pointsPerSide = (int)(sizeMeters / CellSizeMeters) + 1;
        _heights = new float[_pointsPerSide, _pointsPerSide];

        for (int ix = 0; ix < _pointsPerSide; ix++)
        {
            for (int iz = 0; iz < _pointsPerSide; iz++)
            {
                float x = ix * CellSizeMeters;
                float z = iz * CellSizeMeters;
                _heights[ix, iz] = GenerateHeight(seed, x, z) * maxHeightMeters;
            }
        }
    }

    public float SizeMeters { get; }

    /// <summary>Altura do chão no ponto (x, z). Pontos fora do mapa usam a borda mais próxima.</summary>
    public float HeightAt(float x, float z)
    {
        float gridX = Math.Clamp(x / CellSizeMeters, 0f, _pointsPerSide - 1);
        float gridZ = Math.Clamp(z / CellSizeMeters, 0f, _pointsPerSide - 1);

        int x0 = Math.Min((int)gridX, _pointsPerSide - 2);
        int z0 = Math.Min((int)gridZ, _pointsPerSide - 2);
        float fractionX = gridX - x0;
        float fractionZ = gridZ - z0;

        // Interpolação bilinear entre os 4 pontos da grade ao redor.
        float heightTop = Lerp(_heights[x0, z0], _heights[x0 + 1, z0], fractionX);
        float heightBottom = Lerp(_heights[x0, z0 + 1], _heights[x0 + 1, z0 + 1], fractionX);
        return Lerp(heightTop, heightBottom, fractionZ);
    }

    /// <summary>Altura normalizada entre 0 e 1: soma de duas camadas de ruído (colinas grandes + detalhes).</summary>
    private static float GenerateHeight(int seed, float x, float z)
    {
        float hills = ValueNoise(seed, x / 200f, z / 200f);
        float details = ValueNoise(seed + 1, x / 50f, z / 50f);
        return hills * 0.8f + details * 0.2f;
    }

    /// <summary>Ruído de valor: números aleatórios fixos nos pontos inteiros, interpolados suavemente.</summary>
    private static float ValueNoise(int seed, float x, float z)
    {
        int x0 = (int)MathF.Floor(x);
        int z0 = (int)MathF.Floor(z);
        float fractionX = SmoothStep(x - x0);
        float fractionZ = SmoothStep(z - z0);

        float top = Lerp(RandomAt(seed, x0, z0), RandomAt(seed, x0 + 1, z0), fractionX);
        float bottom = Lerp(RandomAt(seed, x0, z0 + 1), RandomAt(seed, x0 + 1, z0 + 1), fractionX);
        return Lerp(top, bottom, fractionZ);
    }

    /// <summary>Número entre 0 e 1 sempre igual para a mesma semente e ponto (hash de inteiros).</summary>
    private static float RandomAt(int seed, int x, int z)
    {
        unchecked
        {
            uint hash = (uint)seed * 374761393u + (uint)x * 668265263u + (uint)z * 2246822519u;
            hash = (hash ^ (hash >> 13)) * 1274126177u;
            hash ^= hash >> 16;
            return (hash & 0xFFFFFF) / (float)0xFFFFFF;
        }
    }

    private static float SmoothStep(float t) => t * t * (3f - 2f * t);

    private static float Lerp(float a, float b, float t) => a + (b - a) * t;
}
