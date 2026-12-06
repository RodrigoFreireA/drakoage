using System.Security.Cryptography;

namespace Drako.Server.Persistence;

/// <summary>Gera e confere hashes de senha com PBKDF2.</summary>
public static class PasswordHasher
{
    public const int DefaultIterations = 600_000;
    public const int SaltLength = 16;
    public const int HashLength = 32;

    /// <summary>Gera salt e hash; o custo alto reduz tentativas rápidas de adivinhar senhas.</summary>
    public static (byte[] Salt, byte[] Hash, int Iterations) Hash(string password, int iterations = DefaultIterations)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(SaltLength);
        // PBKDF2 é lento de propósito para encarecer ataques de força bruta.
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, HashLength);
        return (salt, hash, iterations);
    }

    /// <summary>Compara a senha com o hash salvo em tempo constante.</summary>
    public static bool Verify(string password, byte[] salt, byte[] expectedHash, int iterations)
    {
        byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expectedHash.Length);
        return CryptographicOperations.FixedTimeEquals(actual, expectedHash);
    }
}
