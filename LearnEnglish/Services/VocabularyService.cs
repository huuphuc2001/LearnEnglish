using LearnEnglish.Data;
using LearnEnglish.Models;
using Microsoft.Data.Sqlite;

namespace LearnEnglish.Services;

public sealed class VocabularyService
{
    public IReadOnlyList<SessionItem> GetSessions()
    {
        using var conn = VocabularyDatabase.OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Name FROM Sessions ORDER BY Name COLLATE NOCASE;";
        var list = new List<SessionItem>();
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new SessionItem { Id = r.GetInt64(0), Name = r.GetString(1) });
        return list;
    }

    public long EnsureSession(string name)
    {
        name = name.Trim();
        if (string.IsNullOrEmpty(name))
            throw new ArgumentException("Tên phần (session) không được để trống.");

        using var conn = VocabularyDatabase.OpenConnection();
        using (var sel = conn.CreateCommand())
        {
            sel.CommandText = "SELECT Id FROM Sessions WHERE Name = $n COLLATE NOCASE LIMIT 1;";
            sel.Parameters.AddWithValue("$n", name);
            var existing = sel.ExecuteScalar();
            if (existing != null)
                return Convert.ToInt64(existing);
        }

        using (var ins = conn.CreateCommand())
        {
            ins.CommandText = "INSERT INTO Sessions (Name) VALUES ($n) RETURNING Id;";
            ins.Parameters.AddWithValue("$n", name);
            return Convert.ToInt64(ins.ExecuteScalar()!);
        }
    }

    public void RenameSession(long sessionId, string newName)
    {
        newName = newName.Trim();
        if (string.IsNullOrEmpty(newName))
            throw new ArgumentException("Tên phần không được để trống.");

        using var conn = VocabularyDatabase.OpenConnection();
        using (var dup = conn.CreateCommand())
        {
            dup.CommandText = "SELECT COUNT(*) FROM Sessions WHERE Name = $n COLLATE NOCASE AND Id != $id;";
            dup.Parameters.AddWithValue("$n", newName);
            dup.Parameters.AddWithValue("$id", sessionId);
            var n = Convert.ToInt64(dup.ExecuteScalar()!);
            if (n > 0)
                throw new InvalidOperationException("Đã có phần trùng tên.");
        }

        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "UPDATE Sessions SET Name = $n WHERE Id = $id;";
            cmd.Parameters.AddWithValue("$n", newName);
            cmd.Parameters.AddWithValue("$id", sessionId);
            cmd.ExecuteNonQuery();
        }
    }

    /// <summary>
    /// Xóa phần: gỡ liên kết từ–phần; từ vẫn giữ trong DB (hiển thị «Chưa phân loại» nếu không còn phần nào).
    /// </summary>
    public void DeleteSessionUnlinkWords(long sessionId)
    {
        using var conn = VocabularyDatabase.OpenConnection();
        using var tx = conn.BeginTransaction();
        using (var delLinks = conn.CreateCommand())
        {
            delLinks.Transaction = tx;
            delLinks.CommandText = "DELETE FROM WordSessions WHERE SessionId = $id;";
            delLinks.Parameters.AddWithValue("$id", sessionId);
            delLinks.ExecuteNonQuery();
        }

        using (var delS = conn.CreateCommand())
        {
            delS.Transaction = tx;
            delS.CommandText = "DELETE FROM Sessions WHERE Id = $id;";
            delS.Parameters.AddWithValue("$id", sessionId);
            delS.ExecuteNonQuery();
        }

        tx.Commit();
    }

    public IReadOnlyList<WordRow> GetAllWordsForGrid()
    {
        using var conn = VocabularyDatabase.OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT w.Id, w.English, w.PartOfSpeech, w.Meaning1, w.Meaning2,
                   IFNULL(GROUP_CONCAT(s.Name, ', '), '')
            FROM Words w
            LEFT JOIN WordSessions ws ON ws.WordId = w.Id
            LEFT JOIN Sessions s ON s.Id = ws.SessionId
            GROUP BY w.Id
            ORDER BY w.English COLLATE NOCASE;
            """;
        var list = new List<WordRow>();
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new WordRow
            {
                Id = r.GetInt64(0),
                English = r.GetString(1),
                PartOfSpeech = r.GetString(2),
                Meaning1 = r.GetString(3),
                Meaning2 = r.IsDBNull(4) ? null : r.GetString(4),
                SessionNames = r.GetString(5)
            });
        }

        return list;
    }

    public void UpdateWord(long wordId, string english, string pos, string m1, string? m2)
    {
        using var conn = VocabularyDatabase.OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            UPDATE Words SET English = $e, PartOfSpeech = $p, Meaning1 = $m1, Meaning2 = $m2
            WHERE Id = $id;
            """;
        cmd.Parameters.AddWithValue("$e", english.Trim());
        cmd.Parameters.AddWithValue("$p", pos.Trim());
        cmd.Parameters.AddWithValue("$m1", m1.Trim());
        cmd.Parameters.AddWithValue("$m2", string.IsNullOrWhiteSpace(m2) ? DBNull.Value : m2.Trim());
        cmd.Parameters.AddWithValue("$id", wordId);
        cmd.ExecuteNonQuery();
    }

    public void DeleteWord(long wordId)
    {
        using var conn = VocabularyDatabase.OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM Words WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", wordId);
        cmd.ExecuteNonQuery();
    }

    /// <summary>
    /// Gán lại session cho từ (xóa link cũ, thêm link mới).
    /// </summary>
    public void ReplaceWordSessions(long wordId, IEnumerable<long> sessionIds)
    {
        using var conn = VocabularyDatabase.OpenConnection();
        using var tx = conn.BeginTransaction();
        using (var del = conn.CreateCommand())
        {
            del.Transaction = tx;
            del.CommandText = "DELETE FROM WordSessions WHERE WordId = $id;";
            del.Parameters.AddWithValue("$id", wordId);
            del.ExecuteNonQuery();
        }

        foreach (var sid in sessionIds.Distinct())
        {
            using var ins = conn.CreateCommand();
            ins.Transaction = tx;
            ins.CommandText = "INSERT OR IGNORE INTO WordSessions (WordId, SessionId) VALUES ($w, $s);";
            ins.Parameters.AddWithValue("$w", wordId);
            ins.Parameters.AddWithValue("$s", sid);
            ins.ExecuteNonQuery();
        }

        tx.Commit();
    }

    public void InsertWordsWithSessions(IReadOnlyList<PendingWord> words, IReadOnlyList<long> sessionIds)
    {
        if (words.Count == 0) return;
        if (sessionIds.Count == 0)
            throw new InvalidOperationException("Chọn ít nhất một phần (session) trước khi nạp từ.");

        using var conn = VocabularyDatabase.OpenConnection();
        using var tx = conn.BeginTransaction();

        foreach (var w in words)
        {
            long wordId;
            using (var ins = conn.CreateCommand())
            {
                ins.Transaction = tx;
                ins.CommandText = """
                    INSERT INTO Words (English, PartOfSpeech, Meaning1, Meaning2)
                    VALUES ($e, $p, $m1, $m2)
                    RETURNING Id;
                    """;
                ins.Parameters.AddWithValue("$e", w.English.Trim());
                ins.Parameters.AddWithValue("$p", w.PartOfSpeech.Trim());
                ins.Parameters.AddWithValue("$m1", w.Meaning1.Trim());
                ins.Parameters.AddWithValue("$m2", string.IsNullOrWhiteSpace(w.Meaning2) ? DBNull.Value : w.Meaning2.Trim());
                wordId = Convert.ToInt64(ins.ExecuteScalar()!);
            }

            foreach (var sid in sessionIds)
            {
                using var link = conn.CreateCommand();
                link.Transaction = tx;
                link.CommandText = "INSERT INTO WordSessions (WordId, SessionId) VALUES ($w, $s);";
                link.Parameters.AddWithValue("$w", wordId);
                link.Parameters.AddWithValue("$s", sid);
                link.ExecuteNonQuery();
            }
        }

        tx.Commit();
    }

    public IReadOnlyList<WordRow> GetWordsForQuiz(IReadOnlyList<long>? sessionIdsOrNullForAll)
    {
        using var conn = VocabularyDatabase.OpenConnection();
        using var cmd = conn.CreateCommand();
        if (sessionIdsOrNullForAll is null || sessionIdsOrNullForAll.Count == 0)
        {
            cmd.CommandText = """
                SELECT DISTINCT w.Id, w.English, w.PartOfSpeech, w.Meaning1, w.Meaning2, ''
                FROM Words w;
                """;
        }
        else
        {
            var ids = string.Join(",", sessionIdsOrNullForAll);
            cmd.CommandText = $"""
                SELECT DISTINCT w.Id, w.English, w.PartOfSpeech, w.Meaning1, w.Meaning2, ''
                FROM Words w
                INNER JOIN WordSessions ws ON ws.WordId = w.Id
                WHERE ws.SessionId IN ({ids});
                """;
        }

        return ReadWordRows(cmd);
    }

    private static List<WordRow> ReadWordRows(SqliteCommand cmd)
    {
        var list = new List<WordRow>();
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new WordRow
            {
                Id = r.GetInt64(0),
                English = r.GetString(1),
                PartOfSpeech = r.GetString(2),
                Meaning1 = r.GetString(3),
                Meaning2 = r.IsDBNull(4) ? null : r.GetString(4),
                SessionNames = r.GetString(5)
            });
        }

        return list;
    }

    public static string DisplayMeaning(WordRow w)
    {
        if (string.IsNullOrWhiteSpace(w.Meaning2))
            return w.Meaning1;
        return $"{w.Meaning1} | {w.Meaning2}";
    }
}
