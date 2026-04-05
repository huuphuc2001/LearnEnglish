using LearnEnglish.Services;
using LearnEnglish.UI;
using LearnEnglish.UI.Tabs;

namespace LearnEnglish;

public sealed class MainForm : Form
{
    private readonly VocabularyService _svc = new();
    private readonly Random _rnd = new();

    public MainForm()
    {
        Text = "Học từ vựng tiếng Anh";
        Width = 1120;
        Height = 760;
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(960, 640);
        Font = new Font("Segoe UI", 10f);
        BackColor = AppColors.Bg;
        DoubleBuffered = true;

        var manage = new ManageVocabularyControl(_svc) { Dock = DockStyle.Fill };
        var mc = new MultipleChoiceQuizControl(_svc, _rnd) { Dock = DockStyle.Fill };
        var essay = new EssayPracticeControl(_svc, _rnd) { Dock = DockStyle.Fill };
        var flip = new FlashcardStudyControl(_svc, _rnd) { Dock = DockStyle.Fill };
        var match = new MatchingGameControl(_svc, _rnd) { Dock = DockStyle.Fill };
        var settings = new SettingsControl { Dock = DockStyle.Fill };
        var help = new HelpGuideControl { Dock = DockStyle.Fill };

        void RefreshOtherSessionLists()
        {
            mc.RefreshSessions();
            essay.RefreshSessions();
            flip.RefreshSessions();
            match.RefreshSessions();
        }

        manage.DataChanged += (_, _) => RefreshOtherSessionLists();
        settings.DatabaseReset += (_, _) =>
        {
            manage.OnDatabaseReset();
            RefreshOtherSessionLists();
        };
        settings.DataDirectoryChanged += (_, _) =>
        {
            manage.RefreshGrids();
            RefreshOtherSessionLists();
        };

        var tabs = new TabControl
        {
            Dock = DockStyle.Fill,
            Padding = new Point(12, 4),
            ItemSize = new Size(140, 28),
            SizeMode = TabSizeMode.Fixed
        };

        tabs.TabPages.Add(WrapTab("Quản lý từ vựng", manage));
        tabs.TabPages.Add(WrapTab("Kiểm tra trắc nghiệm", mc));
        tabs.TabPages.Add(WrapTab("Tự luận (gõ nghĩa)", essay));
        tabs.TabPages.Add(WrapTab("Học 1 — Thẻ (Quizlet)", flip));
        tabs.TabPages.Add(WrapTab("Học 2 — Ghép cặp nhanh", match));
        tabs.TabPages.Add(WrapTab("Cài đặt & dữ liệu", settings));
        tabs.TabPages.Add(WrapTab("Hướng dẫn", help));

        Controls.Add(tabs);
        Shown += (_, _) => manage.RefreshGrids();
    }

    private static TabPage WrapTab(string title, Control content)
    {
        var page = new TabPage(title) { BackColor = AppColors.Bg, Padding = new Padding(0) };
        page.Controls.Add(content);
        return page;
    }
}
