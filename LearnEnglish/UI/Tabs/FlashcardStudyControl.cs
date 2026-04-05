using LearnEnglish.Models;
using LearnEnglish.Services;

namespace LearnEnglish.UI.Tabs;

public sealed class FlashcardStudyControl : UserControl
{
    private readonly VocabularyService _svc;
    private readonly Random _rnd;
    private CheckedListBox _clbFlipSessions = null!;
    private RadioButton _rbEnFirst = null!;
    private RadioButton _rbViFirst = null!;
    private List<WordRow>? _flipWords;
    private int _flipIndex;
    private bool _flipShowSecondary;
    private Label _flipProgress = null!;
    private Label _flipPrimary = null!;
    private Label _flipPos = null!;
    private Label _flipSecondary = null!;
    private Button _flipToggle = null!;

    private bool EnglishFirst => _rbEnFirst.Checked;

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
        lay.RowStyles.Add(new RowStyle(SizeType.Absolute, 132f));
        lay.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        lay.RowStyles.Add(new RowStyle(SizeType.Absolute, 52f));

        var top = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true };
        top.Controls.Add(new Label { Text = "Phần:", AutoSize = true, Padding = new Padding(0, 8, 6, 0) });
        _clbFlipSessions = new CheckedListBox { Width = 360, Height = 80, CheckOnClick = true };
        top.Controls.Add(_clbFlipSessions);

        var modeBox = new GroupBox { Text = "Cách học", AutoSize = true, Padding = new Padding(10, 4, 10, 8), Margin = new Padding(12, 4, 0, 0) };
        var modeFlow = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false };
        _rbEnFirst = new RadioButton
        {
            Text = "Tiếng Anh trước — ẩn / hiện nghĩa tiếng Việt",
            AutoSize = true,
            Checked = true
        };
        _rbViFirst = new RadioButton
        {
            Text = "Nghĩa tiếng Việt trước — ẩn / hiện từ tiếng Anh",
            AutoSize = true
        };
        void OnModeChanged(object? s, EventArgs e)
        {
            _flipShowSecondary = false;
            FlipRender();
        }

        _rbEnFirst.CheckedChanged += OnModeChanged;
        _rbViFirst.CheckedChanged += OnModeChanged;
        modeFlow.Controls.Add(_rbEnFirst);
        modeFlow.Controls.Add(_rbViFirst);
        modeBox.Controls.Add(modeFlow);
        top.Controls.Add(modeBox);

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

        var cardLay = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1 };
        cardLay.RowStyles.Add(new RowStyle(SizeType.Absolute, 40f));
        cardLay.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        _flipProgress = new Label
        {
            Dock = DockStyle.Fill,
            AutoSize = false,
            TextAlign = ContentAlignment.TopRight,
            ForeColor = AppColors.Muted,
            Font = new Font(Font.FontFamily, 9f),
            Text = "",
            Padding = new Padding(8, 4, 8, 4),
            UseMnemonic = false
        };
        cardLay.Controls.Add(_flipProgress, 0, 0);

        var inner = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 4, ColumnCount = 1 };
        inner.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        inner.RowStyles.Add(new RowStyle(SizeType.Percent, 38f));
        inner.RowStyles.Add(new RowStyle(SizeType.Absolute, 34f));
        inner.RowStyles.Add(new RowStyle(SizeType.Percent, 62f));
        inner.RowStyles.Add(new RowStyle(SizeType.Absolute, 48f));
        _flipPrimary = new Label
        {
            Dock = DockStyle.Fill,
            AutoSize = false,
            Font = new Font(Font.FontFamily, 22f, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleCenter,
            Text = "—",
            UseMnemonic = false,
            Padding = new Padding(8, 10, 8, 8)
        };
        _flipPos = new Label
        {
            Dock = DockStyle.Fill,
            AutoSize = false,
            Font = new Font(Font.FontFamily, 11f, FontStyle.Italic),
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = AppColors.Muted,
            UseMnemonic = false,
            Padding = new Padding(4, 0, 4, 4)
        };
        _flipSecondary = new Label
        {
            Dock = DockStyle.Fill,
            AutoSize = false,
            Font = new Font(Font.FontFamily, 14f),
            TextAlign = ContentAlignment.TopCenter,
            ForeColor = AppColors.Primary,
            Text = "",
            UseMnemonic = false,
            Padding = new Padding(12, 4, 12, 8)
        };
        _flipToggle = new Button { Text = "Hiện nghĩa tiếng Việt", Dock = DockStyle.Fill, Margin = new Padding(0, 4, 0, 0) };
        UiHelpers.StylePrimaryButton(_flipToggle);
        _flipToggle.Click += (_, _) =>
        {
            _flipShowSecondary = !_flipShowSecondary;
            FlipRender();
        };
        inner.Controls.Add(_flipPrimary, 0, 0);
        inner.Controls.Add(_flipPos, 0, 1);
        inner.Controls.Add(_flipSecondary, 0, 2);
        inner.Controls.Add(_flipToggle, 0, 3);
        cardLay.Controls.Add(inner, 0, 1);
        card.Controls.Add(cardLay);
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

    private string GetFlipSessionsLabel()
    {
        var ids = SessionPicker.GetCheckedSessionIds(_clbFlipSessions, _svc);
        if (ids.Count == 0)
            return "Tất cả phần";

        var names = _svc.GetSessions().Where(s => ids.Contains(s.Id)).Select(s => s.Name).ToList();
        return names.Count == 0 ? "Tất cả phần" : string.Join(", ", names);
    }

    private void UpdateProgressLabel()
    {
        if (_flipWords is null || _flipWords.Count == 0)
        {
            _flipProgress.Text = "";
            return;
        }

        var part = GetFlipSessionsLabel();
        _flipProgress.Text = $"{_flipIndex + 1}/{_flipWords.Count} tổng số từ vựng ({part})";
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
        _flipShowSecondary = false;
        FlipRender();
    }

    private void FlipRender()
    {
        if (_flipWords is null || _flipWords.Count == 0)
        {
            _flipPrimary.Text = "—";
            _flipPos.Text = "";
            _flipSecondary.Text = "";
            _flipToggle.Text = EnglishFirst ? "Hiện nghĩa tiếng Việt" : "Hiện từ tiếng Anh";
            _flipProgress.Text = "";
            return;
        }

        var w = _flipWords[_flipIndex];
        var meaning = VocabularyService.DisplayMeaning(w);
        var pos = string.IsNullOrEmpty(w.PartOfSpeech) ? "" : $"({w.PartOfSpeech})";

        if (EnglishFirst)
        {
            _flipPrimary.Text = w.English;
            _flipPos.Text = pos;
            _flipSecondary.Text = _flipShowSecondary ? meaning : "";
            _flipToggle.Text = _flipShowSecondary ? "Ẩn nghĩa tiếng Việt" : "Hiện nghĩa tiếng Việt";
        }
        else
        {
            _flipPrimary.Text = meaning;
            _flipPos.Text = pos;
            _flipSecondary.Text = _flipShowSecondary ? w.English : "";
            _flipToggle.Text = _flipShowSecondary ? "Ẩn từ tiếng Anh" : "Hiện từ tiếng Anh";
        }

        UpdateProgressLabel();
    }

    private void FlipNav(int d)
    {
        if (_flipWords is null || _flipWords.Count == 0) return;
        _flipIndex = (_flipIndex + d + _flipWords.Count) % _flipWords.Count;
        _flipShowSecondary = false;
        FlipRender();
    }
}
