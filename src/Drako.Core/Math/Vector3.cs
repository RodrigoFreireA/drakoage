namespace Drako.Core.Math;

/// <summary>
/// Vetor 3D próprio da engine (metros). Eixo Y é a altura; X e Z formam o plano do chão.
/// Temos nosso próprio tipo para não depender de System.Numerics nem do Raylib no servidor.
/// </summary>
public readonly record struct Vector3(float X, float Y, float Z)
{
    public static readonly Vector3 Zero = new(0f, 0f, 0f);

    public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
    public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
    public static Vector3 operator *(Vector3 v, float scale) => new(v.X * scale, v.Y * scale, v.Z * scale);

    public float Length() => MathF.Sqrt(X * X + Y * Y + Z * Z);

    /// <summary>Retorna o vetor com comprimento 1, ou Zero se ele for (quase) nulo.</summary>
    public Vector3 Normalized()
    {
        float length = Length();
        if (length < 0.0001f)
        {
            return Zero;
        }
        return new Vector3(X / length, Y / length, Z / length);
    }
}
