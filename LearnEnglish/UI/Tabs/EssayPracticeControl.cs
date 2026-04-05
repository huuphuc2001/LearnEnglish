using LearnEnglish.Models;
using LearnEnglish.Services;

namespace LearnEnglish.UI.Tabs;

public sealed class EssayPracticeControl : UserControl
{
    private readonly VocabularyService _svc;
    private readonly Random _rnd;
    private NumericUpDown _nudEssay = null!;
    private CheckedListBox _clbEssaySessions = null!;
    private Panel _essayWork = null!;
    private TableLayoutPanel _essayGrid = null!;
    private List<WordRow>? _essayWords;
    private int _essayPage;
    private readonly Dictionary<long, string> _essayUser = new();
    private readonly Dictionary<long, bool> _essayRevealed = new();
    private Panel _essayReviewPanel = null!;
    private Label _essayPageLabel = null!;
    private const int EssayPageSize = 5;

    public EssayPracticeControl(VocabularyService vocabularyService, Random random)
    {
        _svc = vocabularyService;
        _rnd = random;
        BackColor = AppColors.Bg;
        Padding = new Padding(12);
        DoubleBuffered = true;
        BuildUi();
    }

    public void RefreshSessions() => SessionPicker.RefreshSessionList(_clbEssaySessions, _svc);

    private void BuildUi()
    {
        var lay = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        lay.RowStyles.Add(new RowStyle(SizeType.Absolute, 120f));
        lay.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        lay.RowStyles.Add(new RowStyle(SizeType.Absolute, 52f));

        var setup = new GroupBox { Text = "Thiết lập", Dock = DockStyle.Fill, Padding = new Padding(10) };
        var f = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true };
        f.Controls.Add(new Label { Text = "Số «câu» (từ):", AutoSize = true, Padding = new Padding(0, 8, 6, 0) });
        _nudEssay = new NumericUpDown { Minimum = 1, Maximum = 500, Value = 25, Width = 70 };
        f.Controls.Add(_nudEssay);
        foreach (var preset in new[] { 25, 35, 50 })
        {
            var b = new Button { Text = preset.ToString() };
            UiHelpers.StyleGhostButton(b);
            b.AutoSize = false;
            b.Width = 48;
            var v = preset;
            b.Click += (_, _) => _nudEssay.Value = v;
            f.Controls.Add(b);
        }
        f.Controls.Add(new Label { Text = "Phần:", AutoSize = true, Padding = new Padding(16, 8, 6, 0) });
        _clbEssaySessions = new CheckedListBox { Width = 320, Height = 80, CheckOnClick = true };
        f.Controls.Add(_clbEssaySessions);
        var btn = new Button { Text = "Bắt đầu" };
        UiHelpers.StylePrimaryButton(btn);
        btn.Click += (_, _) => StartEssay();
        f.Controls.Add(btn);
        setup.Controls.Add(f);
        lay.Controls.Add(setup, 0, 0);

        _essayWork = new Panel { Dock = DockStyle.Fill, Visible = false };
        var wLay = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 4 };
        wLay.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));
        wLay.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        wLay.RowStyles.Add(new RowStyle(SizeType.Absolute, 44f));
        wLay.RowStyles.Add(new RowStyle(SizeType.Absolute, 44f));
        _essayPageLabel = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
        _essayGrid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, AutoScroll = true };
        var nav = new FlowLayoutPanel { Dock = DockStyle.Fill };
        var bPrev = new Button { Text = "← Trang trước" };
        UiHelpers.StyleGhostButton(bPrev);
        bPrev.Click += (_, _) => EssayPageDelta(-1);
        var bNext = new Button { Text = "Trang sau →" };
        UiHelpers.StyleGhostButton(bNext);
        bNext.Click += (_, _) => EssayPageDelta(1);
        var bCheck = new Button { Text = "Kiểm tra trang (hiện nghĩa đúng)" };
        UiHelpers.StylePrimaryButton(bCheck);
        bCheck.Click += (_, _) => EssayRevealPage();
        nav.Controls.Add(bPrev);
        nav.Controls.Add(bNext);
        nav.Controls.Add(bCheck);
        var bottom = new FlowLayoutPanel { Dock = DockStyle.Fill };
        var bFinal = new Button { Text = "Xem tổng kết" };
        UiHelpers.StylePrimaryButton(bFinal);
        bFinal.Click += (_, _) => EssayShowFinalReview();
        var bEnd = new Button { Text = "Kết thúc" };
        UiHelpers.StyleGhostButton(bEnd);
        bEnd.Click += (_, _) => EssayEnd();
        bottom.Controls.Add(bFinal);
        bottom.Controls.Add(bEnd);
        wLay.Controls.Add(_essayPageLabel, 0, 0);
        wLay.Controls.Add(_essayGrid, 0, 1);
        wLay.Controls.Add(nav, 0, 2);
        wLay.Controls.Add(bottom, 0, 3);
        _essayWork.Controls.Add(wLay);

        _essayReviewPanel = new Panel { Dock = DockStyle.Fill, Visible = false, BackColor = AppColors.Bg, AutoScroll = true };

        var host = new Panel { Dock = DockStyle.Fill };
        host.Controls.Add(_essayReviewPanel);
        host.Controls.Add(_essayWork);
        lay.Controls.Add(host, 0, 1);
        Controls.Add(lay);
        Enter += (_, _) => RefreshSessions();
    }

    private void StartEssay()
    {
        var ids = SessionPicker.GetCheckedSessionIds(_clbEssaySessions, _svc);
        var pool = _svc.GetWordsForQuiz(ids.Count == 0 ? null : ids);
        if (pool.Count == 0)
        {
            MessageBox.Show("Không có từ trong phạm vi đã chọn.", "Thiếu dữ liệu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var n = (int)_nudEssay.Value;
        n = Math.Min(n, pool.Count);
        _essayWords = pool.OrderBy(_ => _rnd.Next()).Take(n).ToList();
        _essayUser.Clear();
        _essayRevealed.Clear();
        _essayPage = 0;
        _essayReviewPanel.Visible = false;
        _essayWork.Visible = true;
        EssayBuildPageControls();
    }

    private void EssayBuildPageControls()
    {
        if (_essayWords is null) return;
        var totalPages = (int)Math.Ceiling(_essayWords.Count / (double)EssayPageSize);
        _essayPageLabel.Text = $"Trang {_essayPage + 1} / {totalPages} — {_essayWords.Count} từ";

        _essayGrid.Controls.Clear();
        _essayGrid.RowStyles.Clear();
        var start = _essayPage * EssayPageSize;
        var slice = _essayWords.Skip(start).Take(EssayPageSize).ToList();
        _essayGrid.RowCount = slice.Count;
        for (var i = 0; i < slice.Count; i++)
        {
            _essayGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var w = slice[i];
            var row = new TableLayoutPanel
            {
                ColumnCount = 3,
                Dock = DockStyle.Top,
                AutoSize = true,
                Padding = new Padding(0, 6, 0, 6)
            };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            var lbl = new Label { Text = $"{w.English}\n({w.PartOfSpeech})", AutoSize = true, MaximumSize = new Size(210, 0) };
            var tb = new TextBox { Dock = DockStyle.Fill, Name = "tb_" + w.Id, Tag = w.Id };
            if (_essayUser.TryGetValue(w.Id, out var prev))
                tb.Text = prev;
            tb.TextChanged += (_, _) => _essayUser[w.Id] = tb.Text;
            var ans = new Label { Name = "ans_" + w.Id, AutoSize = true, MaximumSize = new Size(420, 0), ForeColor = AppColors.Primary, Text = "" };
            if (_essayRevealed.GetValueOrDefault(w.Id))
                ans.Text = "→ " + VocabularyService.DisplayMeaning(w);
            row.Controls.Add(lbl, 0, 0);
            row.Controls.Add(tb, 1, 0);
            row.Controls.Add(ans, 2, 0);
            _essayGrid.Controls.Add(row, 0, i);
        }
    }

    private void EssayPageDelta(int d)
    {
        if (_essayWords is null) return;
        var total = (int)Math.Ceiling(_essayWords.Count / (double)EssayPageSize);
        _essayPage = Math.Clamp(_essayPage + d, 0, Math.Max(0, total - 1));
        EssayBuildPageControls();
    }

    private void EssayRevealPage()
    {
        if (_essayWords is null) return;
        var start = _essayPage * EssayPageSize;
        foreach (var w in _essayWords.Skip(start).Take(EssayPageSize))
        {
            _essayRevealed[w.Id] = true;
            foreach (Control c in _essayGrid.Controls)
            {
                if (c is TableLayoutPanel row)
                {
                    foreach (Control cc in row.Controls)
                    {
                        if (cc is Label l && l.Name == "ans_" + w.Id)
                            l.Text = "→ " + VocabularyService.DisplayMeaning(w);
                    }
                }
            }
        }
    }

    private void EssayShowFinalReview()
    {
        if (_essayWords is null) return;
        _essayReviewPanel.Controls.Clear();
        var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 52, Padding = new Padding(12, 8, 12, 8) };
        var bCloseReview = new Button { Text = "Kết thúc / đóng tổng kết", AutoSize = true };
        UiHelpers.StylePrimaryButton(bCloseReview);
        bCloseReview.Click += (_, _) => EssayEnd();
        top.Controls.Add(bCloseReview);
        var dgv = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BorderStyle = BorderStyle.None,
            BackgroundColor = Color.White
        };
        UiHelpers.EnableDoubleBuffer(dgv);
        dgv.Columns.Add("e", "Từ");
        dgv.Columns.Add("p", "Loại");
        dgv.Columns.Add("u", "Bạn gõ");
        dgv.Columns.Add("c", "Nghĩa trong hệ thống");
        foreach (var w in _essayWords)
            dgv.Rows.Add(w.English, w.PartOfSpeech, _essayUser.GetValueOrDefault(w.Id) ?? "", VocabularyService.DisplayMeaning(w));
        _essayReviewPanel.Controls.Add(top);
        _essayReviewPanel.Controls.Add(dgv);
        _essayReviewPanel.Visible = true;
        _essayWork.Visible = false;
    }

    private void EssayEnd()
    {
        _essayWords = null;
        _essayReviewPanel.Controls.Clear();
        _essayReviewPanel.Visible = false;
        _essayWork.Visible = false;
        _essayPageLabel.Text = "";
    }
}
