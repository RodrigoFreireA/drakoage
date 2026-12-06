using Drako.Core.Math;

namespace Drako.Server.Game.Components;

/// <summary>Marca a entidade como controlada por um jogador conectado e guarda o último input dele.</summary>
public struct Player
{
    /// <summary>Id da conexão de rede (LiteNetLib) dona desta entidade.</summary>
    public int PeerId;

    public string Name;

    /// <summary>Direção pedida pelo cliente, com comprimento no máximo 1.</summary>
    public Vector3 InputDirection;

    public float InputYaw;

    /// <summary>Maior número de sequência de input já aceito. Inputs com número menor ou igual são ignorados.</summary>
    public uint LastInputSequence;
}
