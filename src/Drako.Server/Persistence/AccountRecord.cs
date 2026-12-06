namespace Drako.Server.Persistence;

/// <summary>Armazena os dados persistidos de uma conta.</summary>
public sealed record AccountRecord(
    long Id,
    string Name,
    byte[] PasswordSalt,
    byte[] PasswordHash,
    int PasswordIterations);
