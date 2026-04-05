using Microsoft.Data.Sqlite;

namespace LearnEnglish.Data;

/// <summary>
/// SQLite nhúng — không cần cài MySQL/SQL Server. File DB nằm trong LocalApplicationData.
/// </summary>
public static class VocabularyDatabase
{
    public static string DatabaseFilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "LearnEnglish",
        "vocabulary.db");

    public static SqliteConnection OpenConnection()
    {
        var dir = Path.GetDirectoryName(DatabaseFilePath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        var conn = new SqliteConnection($"Data Source={DatabaseFilePath};Cache=Shared");
        conn.Open();
        using (var pragma = conn.CreateCommand())
        {
            pragma.CommandText = "PRAGMA foreign_keys = ON; PRAGMA journal_mode = WAL; PRAGMA synchronous = NORMAL;";
            pragma.ExecuteNonQuery();
        }

        return conn;
    }

    public static void EnsureCreated()
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS Sessions (
              Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
              Name TEXT NOT NULL COLLATE NOCASE UNIQUE
            );

            CREATE TABLE IF NOT EXISTS Words (
              Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
              English TEXT NOT NULL,
              PartOfSpeech TEXT NOT NULL DEFAULT '',
              Meaning1 TEXT NOT NULL DEFAULT '',
              Meaning2 TEXT NULL
            );

            CREATE TABLE IF NOT EXISTS WordSessions (
              WordId INTEGER NOT NULL,
              SessionId INTEGER NOT NULL,
              PRIMARY KEY (WordId, SessionId),
              FOREIGN KEY (WordId) REFERENCES Words(Id) ON DELETE CASCADE,
              FOREIGN KEY (SessionId) REFERENCES Sessions(Id) ON DELETE CASCADE
            );

            CREATE INDEX IF NOT EXISTS IX_Words_English ON Words(English);
            CREATE INDEX IF NOT EXISTS IX_WordSessions_SessionId ON WordSessions(SessionId);
            """;
        cmd.ExecuteNonQuery();
    }

    public static void ResetAllData()
    {
        using var conn = OpenConnection();
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "DELETE FROM WordSessions;";
            cmd.ExecuteNonQuery();
        }

        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "DELETE FROM Words;";
            cmd.ExecuteNonQuery();
        }

        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "DELETE FROM Sessions;";
            cmd.ExecuteNonQuery();
        }

        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "VACUUM;";
            cmd.ExecuteNonQuery();
        }
    }
}
