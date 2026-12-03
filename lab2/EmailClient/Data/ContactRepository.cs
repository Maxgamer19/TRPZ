using EmailClient.Models;
using Microsoft.Data.Sqlite;

namespace EmailClient.Data;

public class ContactRepository : IRepository<Contact>
{
    private readonly DatabaseContext _db;

    public ContactRepository(DatabaseContext db) => _db = db;

    public Contact? GetById(int id)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM Contacts WHERE Id = $id";
        cmd.Parameters.AddWithValue("$id", id);
        using var r = cmd.ExecuteReader();
        return r.Read() ? Map(r) : null;
    }

    public IEnumerable<Contact> GetAll()
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM Contacts ORDER BY Name";
        return ReadList(cmd);
    }

    public IEnumerable<Contact> GetByAccount(int accountId)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM Contacts WHERE AccountId = $acc ORDER BY Name";
        cmd.Parameters.AddWithValue("$acc", accountId);
        return ReadList(cmd);
    }

    public int Add(Contact c)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Contacts (AccountId, Name, Email) VALUES ($acc, $name, $email);
            SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$acc", c.AccountId);
        cmd.Parameters.AddWithValue("$name", c.Name);
        cmd.Parameters.AddWithValue("$email", c.Email);
        c.Id = Convert.ToInt32(cmd.ExecuteScalar());
        return c.Id;
    }

    public void Update(Contact c)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE Contacts SET Name = $name, Email = $email WHERE Id = $id";
        cmd.Parameters.AddWithValue("$name", c.Name);
        cmd.Parameters.AddWithValue("$email", c.Email);
        cmd.Parameters.AddWithValue("$id", c.Id);
        cmd.ExecuteNonQuery();
    }

    public void Delete(int id)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM Contacts WHERE Id = $id";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    private static List<Contact> ReadList(SqliteCommand cmd)
    {
        using var r = cmd.ExecuteReader();
        var list = new List<Contact>();
        while (r.Read()) list.Add(Map(r));
        return list;
    }

    private static Contact Map(SqliteDataReader r) => new()
    {
        Id = r.GetInt32(r.GetOrdinal("Id")),
        AccountId = r.GetInt32(r.GetOrdinal("AccountId")),
        Name = r.GetString(r.GetOrdinal("Name")),
        Email = r.GetString(r.GetOrdinal("Email"))
    };
}
