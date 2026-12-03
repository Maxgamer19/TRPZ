using EmailClient.Models;
using Microsoft.Data.Sqlite;

namespace EmailClient.Data;

public class FolderRepository : IRepository<Folder>
{
    private readonly DatabaseContext _db;

    public FolderRepository(DatabaseContext db) => _db = db;

    public Folder? GetById(int id)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM Folders WHERE Id = $id";
        cmd.Parameters.AddWithValue("$id", id);
        using var r = cmd.ExecuteReader();
        return r.Read() ? Map(r) : null;
    }

    public IEnumerable<Folder> GetAll()
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM Folders ORDER BY Id";
        return ReadList(cmd);
    }

    public IEnumerable<Folder> GetByAccount(int accountId)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM Folders WHERE AccountId = $acc ORDER BY Id";
        cmd.Parameters.AddWithValue("$acc", accountId);
        return ReadList(cmd);
    }

    public Folder? GetByType(int accountId, FolderType type)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM Folders WHERE AccountId = $acc AND Type = $type LIMIT 1";
        cmd.Parameters.AddWithValue("$acc", accountId);
        cmd.Parameters.AddWithValue("$type", (int)type);
        using var r = cmd.ExecuteReader();
        return r.Read() ? Map(r) : null;
    }

    /// <summary>Створює стандартний набір папок для нового облікового запису.</summary>
    public void CreateDefaultFolders(int accountId)
    {
        Add(new Folder { AccountId = accountId, Name = "Вхідні", Type = FolderType.Inbox });
        Add(new Folder { AccountId = accountId, Name = "Надіслані", Type = FolderType.Sent });
        Add(new Folder { AccountId = accountId, Name = "Чернетки", Type = FolderType.Drafts });
        Add(new Folder { AccountId = accountId, Name = "Спам", Type = FolderType.Spam });
        Add(new Folder { AccountId = accountId, Name = "Кошик", Type = FolderType.Trash });
    }

    public int Add(Folder f)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Folders (AccountId, Name, Type) VALUES ($acc, $name, $type);
            SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$acc", f.AccountId);
        cmd.Parameters.AddWithValue("$name", f.Name);
        cmd.Parameters.AddWithValue("$type", (int)f.Type);
        f.Id = Convert.ToInt32(cmd.ExecuteScalar());
        return f.Id;
    }

    public void Update(Folder f)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE Folders SET Name = $name, Type = $type WHERE Id = $id";
        cmd.Parameters.AddWithValue("$name", f.Name);
        cmd.Parameters.AddWithValue("$type", (int)f.Type);
        cmd.Parameters.AddWithValue("$id", f.Id);
        cmd.ExecuteNonQuery();
    }

    public void Delete(int id)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM Folders WHERE Id = $id";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    private static List<Folder> ReadList(SqliteCommand cmd)
    {
        using var r = cmd.ExecuteReader();
        var list = new List<Folder>();
        while (r.Read()) list.Add(Map(r));
        return list;
    }

    private static Folder Map(SqliteDataReader r) => new()
    {
        Id = r.GetInt32(r.GetOrdinal("Id")),
        AccountId = r.GetInt32(r.GetOrdinal("AccountId")),
        Name = r.GetString(r.GetOrdinal("Name")),
        Type = (FolderType)r.GetInt32(r.GetOrdinal("Type"))
    };
}
