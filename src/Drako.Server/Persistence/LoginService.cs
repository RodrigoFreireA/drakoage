namespace Drako.Server.Persistence;

/// <summary>Localiza, registra e autentica contas de jogador.</summary>
public sealed class LoginService
{
    private readonly AccountRepository _accounts;
    private readonly bool _allowAutoRegister;
    private readonly int _iterations;

    /// <summary>Configura o repositório e o custo do hash de senha.</summary>
    public LoginService(
        AccountRepository accounts,
        bool allowAutoRegister = true,
        int iterations = PasswordHasher.DefaultIterations)
    {
        _accounts = accounts;
        _allowAutoRegister = allowAutoRegister;
        _iterations = iterations;
    }

    /// <summary>Autentica a conta ou cria uma conta quando o modo permite.</summary>
    public LoginResult Login(string name, string password)
    {
        AccountRecord? account = _accounts.FindAccount(name);
        if (account == null)
        {
            if (!_allowAutoRegister)
            {
                return Failed();
            }

            // O cadastro automático existe apenas para facilitar o desenvolvimento.
            (byte[] salt, byte[] hash, int iterations) = PasswordHasher.Hash(password, _iterations);
            long id = _accounts.CreateAccount(name, salt, hash, iterations);
            return new LoginResult(
                Success: true,
                Reason: string.Empty,
                AccountId: id,
                AccountName: name,
                Character: null);
        }

        if (!PasswordHasher.Verify(password, account.PasswordSalt, account.PasswordHash, account.PasswordIterations))
        {
            return Failed();
        }

        return new LoginResult(
            Success: true,
            Reason: string.Empty,
            AccountId: account.Id,
            AccountName: account.Name,
            Character: _accounts.LoadCharacter(account.Id));
    }

    private static LoginResult Failed()
    {
        return new LoginResult(
            Success: false,
            Reason: "Conta ou senha inválida",
            AccountId: 0,
            AccountName: string.Empty,
            Character: null);
    }
}
