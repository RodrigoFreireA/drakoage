using Drako.Core.Math;

namespace Drako.Game;

/// <summary>
/// Contas de movimento do jogador. O servidor usa para decidir a posição real e o cliente usa,
/// com os mesmos números, para prever a própria posição sem esperar a resposta do servidor.
/// Se as duas contas forem diferentes, a predição erra e o jogador "pula" ao ser corrigido.
/// </summary>
public static class MovementRules
{
    /// <summary>
    /// Direção de andar a partir do que o cliente pediu: só X e Z contam (a altura vem do terreno),
    /// e comprimento maior que 1 é reduzido para 1, impedindo andar mais rápido que o permitido.
    /// </summary>
    public static Vector3 SanitizeDirection(float directionX, float directionZ)
    {
        var direction = new Vector3(directionX, 0f, directionZ);
        return direction.Length() > 1f ? direction.Normalized() : direction;
    }

    public static Vector3 VelocityFor(Vector3 direction) => VelocityFor(direction, WorldSettings.PlayerSpeedMetersPerSecond);

    public static Vector3 VelocityFor(Vector3 direction, float speedMetersPerSecond) => direction * speedMetersPerSecond;

    /// <summary>Aplica a velocidade por deltaSeconds, mantém dentro do mapa e cola no chão.</summary>
    public static Vector3 Move(Vector3 position, Vector3 velocity, float deltaSeconds, Terrain terrain)
    {
        Vector3 moved = position + velocity * deltaSeconds;
        float x = Math.Clamp(moved.X, 0f, terrain.SizeMeters);
        float z = Math.Clamp(moved.Z, 0f, terrain.SizeMeters);
        return new Vector3(x, terrain.HeightAt(x, z), z);
    }

    /// <summary>Terreno padrão do mundo. Servidor e cliente geram o mesmo, porque a semente é a mesma.</summary>
    public static Terrain CreateWorldTerrain()
    {
        return new Terrain(WorldSettings.TerrainSeed, WorldSettings.MapSizeMeters, WorldSettings.MaxTerrainHeightMeters);
    }
}
