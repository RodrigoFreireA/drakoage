namespace Drako.Server.Persistence;

/// <summary>Representa o resultado de autenticar uma conta.</summary>
public sealed record LoginResult(
    bool Success,
    string Reason,
    long AccountId,
    string AccountName,
    CharacterRecord? Character);
