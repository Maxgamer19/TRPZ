using System.Globalization;
using EmailClient.Models;
using Microsoft.Data.Sqlite;

namespace EmailClient.Data;

public class MessageRepository : IRepository<MailMessage>
{
    private readonly DatabaseContext _db;
    private readonly AttachmentRepository _attachments;

    public MessageRepository(DatabaseContext db, AttachmentRepository attachments)
    {
        _db = db;
        _attachments = attachments;
    }

    public MailMessage? GetById(int id)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM Messages WHERE Id = $id";
        cmd.Parameters.AddWithValue("$id", id);
        return ReadList(cmd).FirstOrDefault();
    }

    public IEnumerable<MailMessage> GetAll()
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM Messages ORDER BY Date DESC";
        return ReadList(cmd);
    }

    public IEnumerable<MailMessage> GetByFolder(int folderId)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM Messages WHERE FolderId = $folder ORDER BY Date DESC";
        cmd.Parameters.AddWithValue("$folder", folderId);
        return ReadList(cmd);
    }

    /// <summary>Пошук листів за темою, відправником або текстом.</summary>
    public IEnumerable<MailMessage> Search(string text)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT * FROM Messages
            WHERE Subject LIKE $q OR FromAddr LIKE $q OR Body LIKE $q
            ORDER BY Date DESC
            """;
        cmd.Parameters.AddWithValue("$q", $"%{text}%");
        return ReadList(cmd);
    }

    public int CountUnread(int folderId)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM Messages WHERE FolderId = $folder AND IsRead = 0";
        cmd.Parameters.AddWithValue("$folder", folderId);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public void MarkAsRead(int id, bool isRead = true)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE Messages SET IsRead = $read WHERE Id = $id";
        cmd.Parameters.AddWithValue("$read", isRead ? 1 : 0);
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public void MoveToFolder(int id, int folderId)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE Messages SET FolderId = $folder WHERE Id = $id";
        cmd.Parameters.AddWithValue("$folder", folderId);
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public int Add(MailMessage m)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Messages (FolderId, FromAddr, ToAddr, Cc, Subject, Body, Date,
                                  IsRead, IsDraft, Importance, Category)
            VALUES ($folder, $from, $to, $cc, $subject, $body, $date, $read, $draft, $imp, $cat);
            SELECT last_insert_rowid();
            """;
        Fill(cmd, m);
        m.Id = Convert.ToInt32(cmd.ExecuteScalar());

        foreach (var a in m.Attachments)
        {
            a.MessageId = m.Id;
            _attachments.Add(a);
        }
        return m.Id;
    }

    public void Update(MailMessage m)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            UPDATE Messages SET FolderId = $folder, FromAddr = $from, ToAddr = $to, Cc = $cc,
                Subject = $subject, Body = $body, Date = $date, IsRead = $read,
                IsDraft = $draft, Importance = $imp, Category = $cat
            WHERE Id = $id
            """;
        Fill(cmd, m);
        cmd.Parameters.AddWithValue("$id", m.Id);
        cmd.ExecuteNonQuery();
    }

    public void Delete(int id)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM Messages WHERE Id = $id";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    private static void Fill(SqliteCommand cmd, MailMessage m)
    {
        cmd.Parameters.AddWithValue("$folder", m.FolderId);
        cmd.Parameters.AddWithValue("$from", m.From);
        cmd.Parameters.AddWithValue("$to", m.To);
        cmd.Parameters.AddWithValue("$cc", m.Cc);
        cmd.Parameters.AddWithValue("$subject", m.Subject);
        cmd.Parameters.AddWithValue("$body", m.Body);
        cmd.Parameters.AddWithValue("$date", m.Date.ToString("o", CultureInfo.InvariantCulture));
        cmd.Parameters.AddWithValue("$read", m.IsRead ? 1 : 0);
        cmd.Parameters.AddWithValue("$draft", m.IsDraft ? 1 : 0);
        cmd.Parameters.AddWithValue("$imp", (int)m.Importance);
        cmd.Parameters.AddWithValue("$cat", m.Category);
    }

    private List<MailMessage> ReadList(SqliteCommand cmd)
    {
        var list = new List<MailMessage>();
        using (var r = cmd.ExecuteReader())
        {
            while (r.Read()) list.Add(Map(r));
        }
        foreach (var m in list)
            m.Attachments = _attachments.GetByMessage(m.Id).ToList();
        return list;
    }

    private static MailMessage Map(SqliteDataReader r) => new()
    {
        Id = r.GetInt32(r.GetOrdinal("Id")),
        FolderId = r.GetInt32(r.GetOrdinal("FolderId")),
        From = r.GetString(r.GetOrdinal("FromAddr")),
        To = r.GetString(r.GetOrdinal("ToAddr")),
        Cc = r.IsDBNull(r.GetOrdinal("Cc")) ? "" : r.GetString(r.GetOrdinal("Cc")),
        Subject = r.IsDBNull(r.GetOrdinal("Subject")) ? "" : r.GetString(r.GetOrdinal("Subject")),
        Body = r.IsDBNull(r.GetOrdinal("Body")) ? "" : r.GetString(r.GetOrdinal("Body")),
        Date = DateTime.Parse(r.GetString(r.GetOrdinal("Date")), CultureInfo.InvariantCulture,
                              DateTimeStyles.RoundtripKind),
        IsRead = r.GetInt32(r.GetOrdinal("IsRead")) == 1,
        IsDraft = r.GetInt32(r.GetOrdinal("IsDraft")) == 1,
        Importance = (Importance)r.GetInt32(r.GetOrdinal("Importance")),
        Category = r.IsDBNull(r.GetOrdinal("Category")) ? "" : r.GetString(r.GetOrdinal("Category"))
    };
}
