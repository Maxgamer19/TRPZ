using EmailClient.Models;
using Microsoft.Data.Sqlite;

namespace EmailClient.Data;

public class AccountRepository : IRepository<Account>
{
    private readonly DatabaseContext _db;

    public AccountRepository(DatabaseContext db) => _db = db;

    public Account? GetById(int id)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM Accounts WHERE Id = $id";
        cmd.Parameters.AddWithValue("$id", id);
        using var r = cmd.ExecuteReader();
        return r.Read() ? Map(r) : null;
    }

    public Account? GetByEmail(string email)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM Accounts WHERE Email = $email";
        cmd.Parameters.AddWithValue("$email", email);
        using var r = cmd.ExecuteReader();
        return r.Read() ? Map(r) : null;
    }

    public IEnumerable<Account> GetAll()
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM Accounts ORDER BY Id";
        using var r = cmd.ExecuteReader();
        var list = new List<Account>();
        while (r.Read()) list.Add(Map(r));
        return list;
    }

    public int Add(Account a)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Accounts (Email, DisplayName, Password, IncomingProtocol, IncomingServer,
                                  IncomingPort, SmtpServer, SmtpPort, UseSsl)
            VALUES ($email, $name, $pass, $proto, $in, $inPort, $smtp, $smtpPort, $ssl);
            SELECT last_insert_rowid();
            """;
        Fill(cmd, a);
        a.Id = Convert.ToInt32(cmd.ExecuteScalar());
        return a.Id;
    }

    public void Update(Account a)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            UPDATE Accounts SET Email = $email, DisplayName = $name, Password = $pass,
                IncomingProtocol = $proto, IncomingServer = $in, IncomingPort = $inPort,
                SmtpServer = $smtp, SmtpPort = $smtpPort, UseSsl = $ssl
            WHERE Id = $id
            """;
        Fill(cmd, a);
        cmd.Parameters.AddWithValue("$id", a.Id);
        cmd.ExecuteNonQuery();
    }

    public void Delete(int id)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM Accounts WHERE Id = $id";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    private static void Fill(SqliteCommand cmd, Account a)
    {
        cmd.Parameters.AddWithValue("$email", a.Email);
        cmd.Parameters.AddWithValue("$name", a.DisplayName);
        cmd.Parameters.AddWithValue("$pass", a.Password);
        cmd.Parameters.AddWithValue("$proto", (int)a.IncomingProtocol);
        cmd.Parameters.AddWithValue("$in", a.IncomingServer);
        cmd.Parameters.AddWithValue("$inPort", a.IncomingPort);
        cmd.Parameters.AddWithValue("$smtp", a.SmtpServer);
        cmd.Parameters.AddWithValue("$smtpPort", a.SmtpPort);
        cmd.Parameters.AddWithValue("$ssl", a.UseSsl ? 1 : 0);
    }

    private static Account Map(SqliteDataReader r) => new()
    {
        Id = r.GetInt32(r.GetOrdinal("Id")),
        Email = r.GetString(r.GetOrdinal("Email")),
        DisplayName = r.GetString(r.GetOrdinal("DisplayName")),
        Password = r.GetString(r.GetOrdinal("Password")),
        IncomingProtocol = (IncomingProtocol)r.GetInt32(r.GetOrdinal("IncomingProtocol")),
        IncomingServer = r.GetString(r.GetOrdinal("IncomingServer")),
        IncomingPort = r.GetInt32(r.GetOrdinal("IncomingPort")),
        SmtpServer = r.GetString(r.GetOrdinal("SmtpServer")),
        SmtpPort = r.GetInt32(r.GetOrdinal("SmtpPort")),
        UseSsl = r.GetInt32(r.GetOrdinal("UseSsl")) == 1
    };
}
