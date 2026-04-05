namespace LearnEnglish.Models;

public sealed class WordRow
{
    public long Id { get; init; }
    public string English { get; init; } = "";
    public string PartOfSpeech { get; init; } = "";
    public string Meaning1 { get; init; } = "";
    public string? Meaning2 { get; init; }
    public string SessionNames { get; init; } = "";
}

public sealed class SessionItem
{
    public long Id { get; init; }
    public string Name { get; init; } = "";
}

/// <summary>
/// Dòng tạm khi import Excel / nhập tay trước khi lưu DB.
/// </summary>
public sealed class PendingWord
{
    public string English { get; set; } = "";
    public string PartOfSpeech { get; set; } = "";
    public string Meaning1 { get; set; } = "";
    public string Meaning2 { get; set; } = "";
}
