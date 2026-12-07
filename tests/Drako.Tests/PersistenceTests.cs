using Drako.Server.Persistence;
using Microsoft.Data.Sqlite;

namespace Drako.Tests;

/// <summary>Verifica criação e validação dos hashes de senha.</summary>
public sealed class PasswordHasherTests
{
    [Fact]
    /// <summary>Confirma que a senha correta passa e cada hash recebe salt próprio.</summary>
    public void HashesVerifyOnlyTheOriginalPasswordAndUseDifferentSalts()
    {
        (byte[] salt, byte[] hash, int iterations) = PasswordHasher.Hash("senha-segura", 100);
        Assert.True(PasswordHasher.Verify("senha-segura", salt, hash, iterations));
        Assert.False(PasswordHasher.Verify("senha-errada", salt, hash, iterations));

        (byte[] otherSalt, byte[] otherHash, _) = PasswordHasher.Hash("senha-segura", 100);
        Assert.False(salt.SequenceEqual(otherSalt));
        Assert.False(hash.SequenceEqual(otherHash));
    }
}

/// <summary>Verifica cadastro automático e autenticação de contas.</summary>
public sealed class LoginServiceTests
{
    [Fact]
    /// <summary>Confirma que o login cria conta, carrega personagem e rejeita senha incorreta.</summary>
    public void LoginCreatesAndLoadsAccountAndRejectsWrongPassword()
    {
        using var database = new TemporaryDatabase();
        var service = new LoginService(new AccountRepository(database.Database), iterations: 100);

        LoginResult first = service.Login("ContaTeste", "senha-correta");
        Assert.True(first.Success);
        Assert.Equal("ContaTeste", first.AccountName);
        var character = new CharacterRecord(first.AccountId, first.AccountName, 1, 2, 3, 4);
        new AccountRepository(database.Database).SaveCharacter(character);

        LoginResult second = service.Login("contateste", "senha-correta");
        Assert.True(second.Success);
        Assert.Equal(first.AccountId, second.AccountId);
        Assert.Equal(character, second.Character);
        Assert.False(service.Login("ContaTeste", "senha-errada").Success);
        Assert.Equal("ContaTeste", second.AccountName);
    }

    [Fact]
    /// <summary>Confirma que o modo sem cadastro usa a mesma falha para conta e senha inválidas.</summary>
    public void MissingAccountWithoutAutoRegistrationUsesPasswordFailure()
    {
        using var database = new TemporaryDatabase();
        var enabled = new LoginService(new AccountRepository(database.Database), iterations: 100);
        enabled.Login("Existe", "senha");
        var disabled = new LoginService(new AccountRepository(database.Database), allowAutoRegister: false, iterations: 100);
        Assert.Equal(disabled.Login("NaoExiste", "senha").Reason, disabled.Login("Existe", "errada").Reason);
    }
}

/// <summary>Verifica a persistência dos dados de personagem.</summary>
public sealed class AccountRepositoryTests
{
    [Fact]
    /// <summary>Confirma que o salvamento atualiza a posição existente da conta.</summary>
    public void CharacterPositionIsPreservedAndSaveUpdatesExistingRow()
    {
        using var database = new TemporaryDatabase();
        var repository = new AccountRepository(database.Database);
        var login = new LoginService(repository, iterations: 100).Login("Jogador", "senha");
        repository.SaveCharacter(new CharacterRecord(login.AccountId, "Jogador", 1.25f, 2.5f, 3.75f, 0.8f));
        repository.SaveCharacter(new CharacterRecord(login.AccountId, "Jogador", 9.25f, 8.5f, 7.75f, 1.8f));

        Assert.Equal(new CharacterRecord(login.AccountId, "Jogador", 9.25f, 8.5f, 7.75f, 1.8f), repository.LoadCharacter(login.AccountId));
    }

    [Fact]
    public void CharacterItemsAreSavedAndLoaded()
    {
        using var database = new TemporaryDatabase();
        var repository = new AccountRepository(database.Database);
        var login = new LoginService(repository, iterations: 100).Login("Inventario", "senha");
        var items = new Drako.Server.Persistence.PersistedItemStack?[] { new(1, 12), null, new(3, 999) };
        repository.SaveCharacter(new CharacterRecord(login.AccountId, "Inventario", 1, 2, 3, 4, items));
        Assert.Equal(items[0], repository.LoadCharacter(login.AccountId)!.Items![0]);
        Assert.Equal(items[2], repository.LoadCharacter(login.AccountId)!.Items![2]);
    }
}

/// <summary>Verifica a execução ordenada dos pedidos de persistência.</summary>
public sealed class PersistenceWorkerTests
{
    [Fact]
    /// <summary>Confirma a conclusão do login e que Stop drena salvamentos pendentes.</summary>
    public async Task LoginCompletesAndStopDrainsQueuedSave()
    {
        using var database = new TemporaryDatabase(initialize: false);
        var worker = new PersistenceWorker(database.Path);
        try
        {
            await worker.Ready;
            worker.RequestLogin(7, "Worker", "senha");
            CompletedLogin completed = await WaitForLogin(worker);
            Assert.Equal(7, completed.PeerId);
            Assert.True(completed.Result.Success);

            var character = new CharacterRecord(completed.Result.AccountId, "Worker", 1, 2, 3, 4);
            worker.RequestSave(new[] { character });
            worker.Stop();
            Assert.Equal(character, new AccountRepository(database.Database).LoadCharacter(character.AccountId));
        }
        finally
        {
            worker.Stop();
        }
    }

    private static async Task<CompletedLogin> WaitForLogin(PersistenceWorker worker)
    {
        for (int attempt = 0; attempt < 500; attempt++)
        {
            if (worker.CompletedLogins.TryDequeue(out CompletedLogin? login))
            {
                return login;
            }

            await Task.Delay(10);
        }
        throw new TimeoutException("Login não terminou dentro do prazo.");
    }
}

internal sealed class TemporaryDatabase : IDisposable
{
    /// <summary>Cria um arquivo isolado para um teste de persistência.</summary>
    public TemporaryDatabase(bool initialize = true)
    {
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"drakoage-{Guid.NewGuid():N}.db");
        Database = new Database(Path);
        if (initialize)
        {
            Database.Initialize();
        }
    }

    public string Path { get; }
    public Database Database { get; }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        foreach (string suffix in new[] { "", "-wal", "-shm" })
        {
            string file = Path + suffix;
            if (File.Exists(file))
            {
                File.Delete(file);
            }
        }
    }
}
