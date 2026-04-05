using LearnEnglish.Models;
using LearnEnglish.Services;

namespace LearnEnglish.UI.Tabs;

public sealed class FlashcardStudyControl : UserControl
{
    private readonly VocabularyService _svc;
    private readonly Random _rnd;
    private CheckedListBox _clbFlipSessions = null!;
    private List<WordRow>? _flipWords;
    private int _flipIndex;
    private bool _flipShowMeaning;
    private Label _flipEng = null!;
    private Label _flipPos = null!;
    private Label _flipMean = null!;
    private Button _flipToggle = null!;

    public FlashcardStudyControl(VocabularyService vocabularyService, Random random)
    {
        _svc = vocabularyService;
        _rnd = random;
        BackColor = AppColors.Bg;
        Padding = new Padding(12);
        DoubleBuffered = true;
        BuildUi();
    }

    public void RefreshSessions() => SessionPicker.RefreshSessionList(_clbFlipSessions, _svc);

    private void BuildUi()
    {
        var lay = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3 };
        lay.RowStyles.Add(new RowStyle(SizeType.Absolute, 100f));
        lay.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        lay.RowStyles.Add(new RowStyle(SizeType.Absolute, 52f));

        var top = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true };
        top.Controls.Add(new Label { Text = "Phần:", AutoSize = true, Padding = new Padding(0, 8, 6, 0) });
        _clbFlipSessions = new CheckedListBox { Width = 360, Height = 80, CheckOnClick = true };
        top.Controls.Add(_clbFlipSessions);
        var b = new Button { Text = "Bắt đầu / trộn lại" };
        UiHelpers.StylePrimaryButton(b);
        b.Click += (_, _) => StartFlip();
        top.Controls.Add(b);
        lay.Controls.Add(top, 0, 0);

        var card = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            Padding = new Padding(24),
            Margin = new Padding(0, 12, 0, 12)
        };
        card.Paint += UiHelpers.CardPaint;
        var inner = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 4 };
        _flipEng = new Label { Dock = DockStyle.Fill, Font = new Font(Font.FontFamily, 22f, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter, Text = "—" };
        _flipPos = new Label { Dock = DockStyle.Fill, Font = new Font(Font.FontFamily, 11f, FontStyle.Italic), TextAlign = ContentAlignment.MiddleCenter, ForeColor = AppColors.Muted };
        _flipMean = new Label { Dock = DockStyle.Fill, Font = new Font(Font.FontFamily, 14f), TextAlign = ContentAlignment.MiddleCenter, ForeColor = AppColors.Primary, Text = "" };
        _flipToggle = new Button { Text = "Hiện nghĩa tiếng Việt", Dock = DockStyle.Top, Height = 40 };
        UiHelpers.StylePrimaryButton(_flipToggle);
        _flipToggle.Click += (_, _) =>
        {
            _flipShowMeaning = !_flipShowMeaning;
            _flipMean.Text = _flipShowMeaning && _flipWords is { Count: > 0 } ? VocabularyService.DisplayMeaning(_flipWords[_flipIndex]) : "";
            _flipToggle.Text = _flipShowMeaning ? "Ẩn nghĩa" : "Hiện nghĩa tiếng Việt";
        };
        inner.Controls.Add(_flipEng, 0, 0);
        inner.Controls.Add(_flipPos, 0, 1);
        inner.Controls.Add(_flipMean, 0, 2);
        inner.Controls.Add(_flipToggle, 0, 3);
        card.Controls.Add(inner);
        lay.Controls.Add(card, 0, 1);

        var nav = new FlowLayoutPanel { Dock = DockStyle.Fill };
        var b1 = new Button { Text = "← Trước" };
        UiHelpers.StyleGhostButton(b1);
        b1.Click += (_, _) => FlipNav(-1);
        var b2 = new Button { Text = "Sau →" };
        UiHelpers.StyleGhostButton(b2);
        b2.Click += (_, _) => FlipNav(1);
        nav.Controls.Add(b1);
        nav.Controls.Add(b2);
        lay.Controls.Add(nav, 0, 2);
        Controls.Add(lay);
        Enter += (_, _) => RefreshSessions();
    }

    private void StartFlip()
    {
        var ids = SessionPicker.GetCheckedSessionIds(_clbFlipSessions, _svc);
        var pool = _svc.GetWordsForQuiz(ids.Count == 0 ? null : ids);
        if (pool.Count == 0)
        {
            MessageBox.Show("Chưa có từ.", "Thiếu dữ liệu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        _flipWords = pool.OrderBy(_ => _rnd.Next()).ToList();
        _flipIndex = 0;
        _flipShowMeaning = false;
        FlipRender();
    }

    private void FlipRender()
    {
        if (_flipWords is null || _flipWords.Count == 0) return;
        var w = _flipWords[_flipIndex];
        _flipEng.Text = w.English;
        _flipPos.Text = string.IsNullOrEmpty(w.PartOfSpeech) ? "" : $"({w.PartOfSpeech})";
        _flipMean.Text = _flipShowMeaning ? VocabularyService.DisplayMeaning(w) : "";
        _flipToggle.Text = _flipShowMeaning ? "Ẩn nghĩa" : "Hiện nghĩa tiếng Việt";
    }

    private void FlipNav(int d)
    {
        if (_flipWords is null || _flipWords.Count == 0) return;
        _flipIndex = (_flipIndex + d + _flipWords.Count) % _flipWords.Count;
        _flipShowMeaning = false;
        FlipRender();
    }
}
