namespace Drako.Server.Persistence;

/// <summary>Entrega à thread de rede o resultado de um login processado.</summary>
public sealed record CompletedLogin(int PeerId, LoginResult Result);
