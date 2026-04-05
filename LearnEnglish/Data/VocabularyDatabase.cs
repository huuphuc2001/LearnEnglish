using Microsoft.Data.Sqlite;

namespace LearnEnglish.Data;

/// <summary>
/// SQLite nhúng. Mặc định dùng thư mục trên ổ C (hoặc thư mục cũ AppData nếu đã có DB).
/// Đường dẫn lưu trong %LocalAppData%\LearnEnglish\data_directory.txt
/// </summary>
public static class VocabularyDatabase
{
    private static readonly string LocalAppLearnEnglish = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "LearnEnglish");

    private static readonly string ConfigFilePath = Path.Combine(LocalAppLearnEnglish, "data_directory.txt");

    public const string PreferredDefaultDataDirectory = @"C:\LearnEnglish";

    private static bool _resolved;
    private static string _dataDirectory = "";

    /// <summary>Thư mục chứa file vocabulary.db (có thể đổi qua Cài đặt).</summary>
    public static string DataDirectory
    {
        get
        {
            EnsureDataDirectoryResolved();
            return _dataDirectory;
        }
    }

    public static string DatabaseFilePath => Path.Combine(DataDirectory, "vocabulary.db");

    public static string ConfigPathForDisplay => ConfigFilePath;

    /// <summary>Gọi sau khi đổi thư mục trong UI để lần đọc sau dùng giá trị mới.</summary>
    public static void ReloadDataDirectoryFromConfig()
    {
        _resolved = false;
        EnsureDataDirectoryResolved();
    }

    public static void SetDataDirectory(string directory)
    {
        directory = directory.Trim();
        if (string.IsNullOrEmpty(directory))
            throw new ArgumentException("Thư mục không được để trống.");

        Directory.CreateDirectory(directory);
        Directory.CreateDirectory(LocalAppLearnEnglish);
        File.WriteAllText(ConfigFilePath, directory);
        _dataDirectory = directory;
        _resolved = true;
    }

    private static void EnsureDataDirectoryResolved()
    {
        if (_resolved) return;
        _resolved = true;

        try
        {
            if (File.Exists(ConfigFilePath))
            {
                var t = File.ReadAllText(ConfigFilePath).Trim();
                if (!string.IsNullOrEmpty(t))
                {
                    _dataDirectory = t;
                    Directory.CreateDirectory(_dataDirectory);
                    return;
                }
            }
        }
        catch
        {
            // bỏ qua, chọn mặc định
        }

        // Chưa có cấu hình: ưu tiên DB cũ trong AppData
        var legacyDir = Path.Combine(LocalAppLearnEnglish);
        var legacyDb = Path.Combine(legacyDir, "vocabulary.db");
        if (File.Exists(legacyDb))
        {
            _dataDirectory = legacyDir;
            try
            {
                Directory.CreateDirectory(LocalAppLearnEnglish);
                File.WriteAllText(ConfigFilePath, _dataDirectory);
            }
            catch
            {
                // vẫn dùng legacy
            }

            return;
        }

        // Mặc định mới: C:\LearnEnglish
        try
        {
            Directory.CreateDirectory(PreferredDefaultDataDirectory);
            _dataDirectory = PreferredDefaultDataDirectory;
        }
        catch
        {
            _dataDirectory = Path.Combine(LocalAppLearnEnglish, "Data");
            Directory.CreateDirectory(_dataDirectory);
        }

        try
        {
            Directory.CreateDirectory(LocalAppLearnEnglish);
            File.WriteAllText(ConfigFilePath, _dataDirectory);
        }
        catch
        {
            // không ghi được config vẫn chạy với _dataDirectory đã chọn
        }
    }

    public static SqliteConnection OpenConnection()
    {
        EnsureDataDirectoryResolved();
        Directory.CreateDirectory(_dataDirectory);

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
