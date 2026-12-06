using Drako.Core.Math;

namespace Drako.Server.Game.Components;

/// <summary>Onde a entidade está no mundo e para onde está virada.</summary>
public struct Position
{
    public Vector3 Value;

    /// <summary>Rotação em torno do eixo Y, em radianos.</summary>
    public float Yaw;
}
