using Microsoft.Data.Sqlite;

namespace Drako.Server.Persistence;

public sealed class AccountRepository
{
    private readonly Database _database;

    /// <summary>Cria o repositório associado ao banco informado.</summary>
    public AccountRepository(Database database)
    {
        _database = database;
    }

    /// <summary>Busca uma conta pelo nome, sem alterar seus dados.</summary>
    public AccountRecord? FindAccount(string name)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT id,name,password_salt,password_hash,password_iterations FROM accounts WHERE name=$name;";
        command.Parameters.AddWithValue("$name", name);
        using SqliteDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return new AccountRecord(
            reader.GetInt64(0),
            reader.GetString(1),
            (byte[])reader[2],
            (byte[])reader[3],
            reader.GetInt32(4));
    }

    /// <summary>Insere uma conta e retorna o identificador criado.</summary>
    public long CreateAccount(string name, byte[] salt, byte[] hash, int iterations)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO accounts(name,password_salt,password_hash,password_iterations,created_at) VALUES($name,$salt,$hash,$iterations,$created); SELECT last_insert_rowid();";
        command.Parameters.AddWithValue("$name", name);
        command.Parameters.AddWithValue("$salt", salt);
        command.Parameters.AddWithValue("$hash", hash);
        command.Parameters.AddWithValue("$iterations", iterations);
        command.Parameters.AddWithValue("$created", DateTimeOffset.UtcNow.ToString("O"));
        return (long)command.ExecuteScalar()!;
    }

    /// <summary>Carrega o personagem associado à conta, se existir.</summary>
    public CharacterRecord? LoadCharacter(long accountId)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT account_id,name,x,y,z,yaw FROM characters WHERE account_id=$id;";
        command.Parameters.AddWithValue("$id", accountId);
        CharacterRecord? character;
        using (SqliteDataReader reader = command.ExecuteReader())
        {
            if (!reader.Read()) return null;
            character = new CharacterRecord(reader.GetInt64(0), reader.GetString(1), (float)reader.GetDouble(2), (float)reader.GetDouble(3), (float)reader.GetDouble(4), (float)reader.GetDouble(5));
        }
        using var itemsCommand = connection.CreateCommand();
        itemsCommand.CommandText = "SELECT slot,item_id,quantity FROM character_items WHERE account_id=$id ORDER BY slot;";
        itemsCommand.Parameters.AddWithValue("$id", accountId);
        var items = Enumerable.Repeat<PersistedItemStack?>(null, 20).ToArray();
        using SqliteDataReader itemsReader = itemsCommand.ExecuteReader();
        bool hasItems = false;
        while (itemsReader.Read()) { hasItems = true; int slot = itemsReader.GetInt32(0); if (slot is >= 0 and < 20) items[slot] = new PersistedItemStack((ushort)itemsReader.GetInt32(1), (ushort)itemsReader.GetInt32(2)); }
        return hasItems ? character with { Items = items } : character;
    }

    /// <summary>Salva um personagem usando a mesma transação do salvamento em lote.</summary>
    public void SaveCharacter(CharacterRecord character)
    {
        SaveCharacters(new[] { character });
    }

    /// <summary>Salva personagens em uma única transação SQLite.</summary>
    public void SaveCharacters(IReadOnlyList<CharacterRecord> characters)
    {
        using var connection = _database.OpenConnection();
        using SqliteTransaction transaction = connection.BeginTransaction();
        foreach (CharacterRecord character in characters)
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "INSERT INTO characters(account_id,name,x,y,z,yaw,updated_at) VALUES($id,$name,$x,$y,$z,$yaw,$updated) ON CONFLICT(account_id) DO UPDATE SET name=$name,x=$x,y=$y,z=$z,yaw=$yaw,updated_at=$updated;";
            command.Parameters.AddWithValue("$id", character.AccountId);
            command.Parameters.AddWithValue("$name", character.Name);
            command.Parameters.AddWithValue("$x", character.X);
            command.Parameters.AddWithValue("$y", character.Y);
            command.Parameters.AddWithValue("$z", character.Z);
            command.Parameters.AddWithValue("$yaw", character.Yaw);
            command.Parameters.AddWithValue("$updated", DateTimeOffset.UtcNow.ToString("O"));
            command.ExecuteNonQuery();
            using var deleteItems = connection.CreateCommand();
            deleteItems.Transaction = transaction;
            deleteItems.CommandText = "DELETE FROM character_items WHERE account_id=$id;";
            deleteItems.Parameters.AddWithValue("$id", character.AccountId);
            deleteItems.ExecuteNonQuery();
            if (character.Items != null)
                for (int slot = 0; slot < character.Items.Count; slot++)
                    if (character.Items[slot] is PersistedItemStack item && item.Quantity > 0)
                    {
                        using var itemCommand = connection.CreateCommand();
                        itemCommand.Transaction = transaction;
                        itemCommand.CommandText = "INSERT INTO character_items(account_id,slot,item_id,quantity) VALUES($id,$slot,$item,$quantity);";
                        itemCommand.Parameters.AddWithValue("$id", character.AccountId); itemCommand.Parameters.AddWithValue("$slot", slot);
                        itemCommand.Parameters.AddWithValue("$item", item.ItemId); itemCommand.Parameters.AddWithValue("$quantity", item.Quantity);
                        itemCommand.ExecuteNonQuery();
                    }
        }

        transaction.Commit();
    }
}
