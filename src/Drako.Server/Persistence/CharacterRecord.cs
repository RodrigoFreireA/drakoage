namespace Drako.Server.Persistence;

/// <summary>Armazena a identidade e a posição persistida de um personagem.</summary>
public sealed record CharacterRecord(
    long AccountId,
    string Name,
    float X,
    float Y,
    float Z,
    float Yaw);
