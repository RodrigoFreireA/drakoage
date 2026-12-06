using System.Collections.Concurrent;
using System.Threading.Channels;

namespace Drako.Server.Persistence;

/// <summary>Executa operações SQLite e hashes fora da thread do jogo.</summary>
public sealed class PersistenceWorker
{
    // A fila é ilimitada; limite seu crescimento antes de expor o servidor ao público.
    private readonly Channel<WorkItem> _queue = Channel.CreateUnbounded<WorkItem>();
    private readonly ConcurrentQueue<CompletedLogin> _completed = new();
    private readonly Thread _thread;
    private readonly Database _database;
    private readonly bool _allowAutoRegister;
    private readonly TaskCompletionSource _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Inicia a thread única que serializa o acesso ao banco e ao PBKDF2.</summary>
    public PersistenceWorker(string databasePath, bool allowAutoRegister = true)
    {
        _database = new Database(databasePath);
        _allowAutoRegister = allowAutoRegister;
        _thread = new Thread(Work)
        {
            IsBackground = true,
            Name = "PersistenceWorker"
        };
        _thread.Start();
    }

    /// <summary>Expõe os logins concluídos para consumo pela thread de rede.</summary>
    public ConcurrentQueue<CompletedLogin> CompletedLogins => _completed;

    /// <summary>Conclui quando o banco estiver inicializado.</summary>
    public Task Ready => _ready.Task;

    /// <summary>Agenda um login; PBKDF2 de 600 mil iterações custa cerca de 0,3 s de CPU.</summary>
    public void RequestLogin(int peerId, string name, string password)
    {
        _queue.Writer.TryWrite(new LoginWork(peerId, name, password));
    }

    /// <summary>Agenda o salvamento de uma cópia da lista de personagens.</summary>
    public void RequestSave(IReadOnlyList<CharacterRecord> characters)
    {
        _queue.Writer.TryWrite(new SaveWork(characters.ToArray()));
    }

    /// <summary>Fecha a fila e aguarda o worker concluir os pedidos pendentes.</summary>
    public void Stop()
    {
        _queue.Writer.TryComplete();
        _thread.Join();
    }

    private void Work()
    {
        try
        {
            _database.Initialize();
            _ready.SetResult();
        }
        catch (Exception exception)
        {
            _ready.SetException(exception);
            return;
        }

        AccountRepository accounts = new(_database);
        LoginService loginService = new(accounts, _allowAutoRegister);
        while (_queue.Reader.WaitToReadAsync().AsTask().GetAwaiter().GetResult())
        {
            while (_queue.Reader.TryRead(out WorkItem? item))
            {
                try
                {
                    if (item is LoginWork login)
                    {
                        LoginResult result = loginService.Login(login.Name, login.Password);
                        _completed.Enqueue(new CompletedLogin(login.PeerId, result));
                    }
                    else if (item is SaveWork save)
                    {
                        accounts.SaveCharacters(save.Characters);
                    }
                }
                catch (Exception exception)
                {
                    Console.Error.WriteLine($"[persistência] erro: {exception.Message}");
                    if (item is LoginWork login)
                    {
                        LoginResult result = new LoginResult(
                            Success: false,
                            Reason: "Falha ao processar login",
                            AccountId: 0,
                            AccountName: string.Empty,
                            Character: null);
                        _completed.Enqueue(new CompletedLogin(login.PeerId, result));
                    }
                }
            }
        }
    }

    // Um item representa uma operação da fila processada na ordem de chegada.
    private abstract record WorkItem;

    // Um pedido de login contém os dados necessários para validar uma conta.
    private sealed record LoginWork(int PeerId, string Name, string Password) : WorkItem;

    // Um pedido de salvamento mantém a cópia estável dos personagens agendados.
    private sealed record SaveWork(IReadOnlyList<CharacterRecord> Characters) : WorkItem;
}
