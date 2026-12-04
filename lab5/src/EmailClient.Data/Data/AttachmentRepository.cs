using EmailClient.Models;
using Microsoft.Data.Sqlite;

namespace EmailClient.Data;

public class AttachmentRepository : IRepository<Attachment>
{
    private readonly DatabaseContext _db;

    public AttachmentRepository(DatabaseContext db) => _db = db;

    public Attachment? GetById(int id)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM Attachments WHERE Id = $id";
        cmd.Parameters.AddWithValue("$id", id);
        using var r = cmd.ExecuteReader();
        return r.Read() ? Map(r) : null;
    }

    public IEnumerable<Attachment> GetAll()
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM Attachments ORDER BY Id";
        return ReadList(cmd);
    }

    public IEnumerable<Attachment> GetByMessage(int messageId)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM Attachments WHERE MessageId = $msg ORDER BY Id";
        cmd.Parameters.AddWithValue("$msg", messageId);
        return ReadList(cmd);
    }

    public int Add(Attachment a)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Attachments (MessageId, FileName, MimeType, Size, FilePath)
            VALUES ($msg, $name, $mime, $size, $path);
            SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$msg", a.MessageId);
        cmd.Parameters.AddWithValue("$name", a.FileName);
        cmd.Parameters.AddWithValue("$mime", a.MimeType);
        cmd.Parameters.AddWithValue("$size", a.Size);
        cmd.Parameters.AddWithValue("$path", a.FilePath);
        a.Id = Convert.ToInt32(cmd.ExecuteScalar());
        return a.Id;
    }

    public void Update(Attachment a)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            UPDATE Attachments SET FileName = $name, MimeType = $mime, Size = $size, FilePath = $path
            WHERE Id = $id
            """;
        cmd.Parameters.AddWithValue("$name", a.FileName);
        cmd.Parameters.AddWithValue("$mime", a.MimeType);
        cmd.Parameters.AddWithValue("$size", a.Size);
        cmd.Parameters.AddWithValue("$path", a.FilePath);
        cmd.Parameters.AddWithValue("$id", a.Id);
        cmd.ExecuteNonQuery();
    }

    public void Delete(int id)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM Attachments WHERE Id = $id";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    private static List<Attachment> ReadList(SqliteCommand cmd)
    {
        using var r = cmd.ExecuteReader();
        var list = new List<Attachment>();
        while (r.Read()) list.Add(Map(r));
        return list;
    }

    private static Attachment Map(SqliteDataReader r) => new()
    {
        Id = r.GetInt32(r.GetOrdinal("Id")),
        MessageId = r.GetInt32(r.GetOrdinal("MessageId")),
        FileName = r.GetString(r.GetOrdinal("FileName")),
        MimeType = r.GetString(r.GetOrdinal("MimeType")),
        Size = r.GetInt64(r.GetOrdinal("Size")),
        FilePath = r.GetString(r.GetOrdinal("FilePath"))
    };
}
