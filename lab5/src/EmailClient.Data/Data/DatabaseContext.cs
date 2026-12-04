using Microsoft.Data.Sqlite;

namespace EmailClient.Data;

/// <summary>Відповідає за підключення до SQLite та створення структури БД.</summary>
public class DatabaseContext
{
    private readonly string _connectionString;

    public DatabaseContext(string dbPath)
    {
        _connectionString = new SqliteConnectionStringBuilder { DataSource = dbPath }.ToString();
    }

    public SqliteConnection CreateConnection()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        using var pragma = connection.CreateCommand();
        pragma.CommandText = "PRAGMA foreign_keys = ON;";
        pragma.ExecuteNonQuery();
        return connection;
    }

    public void EnsureCreated()
    {
        using var connection = CreateConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS Accounts (
                Id               INTEGER PRIMARY KEY AUTOINCREMENT,
                Email            TEXT    NOT NULL UNIQUE,
                DisplayName      TEXT    NOT NULL,
                Password         TEXT    NOT NULL,
                IncomingProtocol INTEGER NOT NULL,
                IncomingServer   TEXT    NOT NULL,
                IncomingPort     INTEGER NOT NULL,
                SmtpServer       TEXT    NOT NULL,
                SmtpPort         INTEGER NOT NULL,
                UseSsl           INTEGER NOT NULL DEFAULT 1
            );

            CREATE TABLE IF NOT EXISTS Folders (
                Id        INTEGER PRIMARY KEY AUTOINCREMENT,
                AccountId INTEGER NOT NULL REFERENCES Accounts(Id) ON DELETE CASCADE,
                Name      TEXT    NOT NULL,
                Type      INTEGER NOT NULL
            );

            CREATE TABLE IF NOT EXISTS Messages (
                Id         INTEGER PRIMARY KEY AUTOINCREMENT,
                FolderId   INTEGER NOT NULL REFERENCES Folders(Id) ON DELETE CASCADE,
                FromAddr   TEXT    NOT NULL,
                ToAddr     TEXT    NOT NULL,
                Cc         TEXT,
                Subject    TEXT,
                Body       TEXT,
                Date       TEXT    NOT NULL,
                IsRead     INTEGER NOT NULL DEFAULT 0,
                IsDraft    INTEGER NOT NULL DEFAULT 0,
                Importance INTEGER NOT NULL DEFAULT 1,
                Category   TEXT
            );

            CREATE TABLE IF NOT EXISTS Attachments (
                Id        INTEGER PRIMARY KEY AUTOINCREMENT,
                MessageId INTEGER NOT NULL REFERENCES Messages(Id) ON DELETE CASCADE,
                FileName  TEXT    NOT NULL,
                MimeType  TEXT    NOT NULL,
                Size      INTEGER NOT NULL,
                FilePath  TEXT    NOT NULL
            );

            CREATE TABLE IF NOT EXISTS Contacts (
                Id        INTEGER PRIMARY KEY AUTOINCREMENT,
                AccountId INTEGER NOT NULL REFERENCES Accounts(Id) ON DELETE CASCADE,
                Name      TEXT    NOT NULL,
                Email     TEXT    NOT NULL
            );
            """;
        cmd.ExecuteNonQuery();
    }
}
