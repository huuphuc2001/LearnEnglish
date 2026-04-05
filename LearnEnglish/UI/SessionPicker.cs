using LearnEnglish.Services;

namespace LearnEnglish.UI;

public static class SessionPicker
{
    public static void RefreshSessionList(CheckedListBox clb, VocabularyService svc)
    {
        var sel = clb.CheckedItems.Cast<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);
        clb.Items.Clear();
        foreach (var s in svc.GetSessions())
            clb.Items.Add(s.Name, sel.Contains(s.Name));
    }

    public static List<long> GetCheckedSessionIds(CheckedListBox clb, VocabularyService svc)
    {
        var sessions = svc.GetSessions().ToDictionary(x => x.Name, x => x.Id, StringComparer.OrdinalIgnoreCase);
        var ids = new List<long>();
        foreach (var item in clb.CheckedItems)
        {
            var name = item?.ToString() ?? "";
            if (sessions.TryGetValue(name, out var id))
                ids.Add(id);
        }

        return ids;
    }
}
