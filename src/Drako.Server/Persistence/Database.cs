using Microsoft.Data.Sqlite;

namespace Drako.Server.Persistence;

/// <summary>Configura o banco SQLite usado pela persistência do servidor.</summary>
public sealed class Database
{
    private readonly string _connectionString;
    /// <summary>Cria a conexão para o arquivo SQLite informado.</summary>
    public Database(string path)
    {
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = path
        }.ToString();
    }

    /// <summary>Cria as tabelas necessárias e ativa o modo WAL.</summary>
    public void Initialize()
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA journal_mode=WAL;";
        command.ExecuteNonQuery();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS accounts (id INTEGER PRIMARY KEY, name TEXT UNIQUE COLLATE NOCASE NOT NULL, password_salt BLOB NOT NULL, password_hash BLOB NOT NULL, password_iterations INTEGER NOT NULL, created_at TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS characters (account_id INTEGER PRIMARY KEY REFERENCES accounts(id), name TEXT NOT NULL, x REAL NOT NULL, y REAL NOT NULL, z REAL NOT NULL, yaw REAL NOT NULL, updated_at TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS character_items (account_id INTEGER NOT NULL REFERENCES accounts(id), slot INTEGER NOT NULL, item_id INTEGER NOT NULL, quantity INTEGER NOT NULL, PRIMARY KEY(account_id, slot));
            """;
        command.ExecuteNonQuery();
    }

    internal SqliteConnection OpenConnection()
    {
        SqliteConnection connection = new(_connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA foreign_keys=ON;";
        command.ExecuteNonQuery();
        return connection;
    }
}
