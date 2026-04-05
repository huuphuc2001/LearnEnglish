using LearnEnglish.Models;
using LearnEnglish.Services;

namespace LearnEnglish.UI.Tabs;

public sealed class MultipleChoiceQuizControl : UserControl
{
    private readonly VocabularyService _svc;
    private readonly Random _rnd;
    private NumericUpDown _nudMc = null!;
    private CheckedListBox _clbMcSessions = null!;
    private Panel _mcWork = null!;
    private Label _mcQ = null!;
    private readonly List<RadioButton> _mcRadios = new();
    private Label _mcProgress = null!;
    private int _mcIndex;
    private List<McQuestion>? _mcQuestions;
    private int[]? _mcAnswers;
    private List<McQuestion>? _mcLastSnapshot;
    private Panel _mcResult = null!;
    private Label _mcScore = null!;
    private TextBox _mcDetail = null!;
    private bool _mcReviewVisible;
    private List<string>? _mcResultLines;
    private int _mcReviewIdx;

    private sealed class McQuestion
    {
        public required WordRow Word { get; init; }
        public required string[] Options { get; init; }
        public required int CorrectIndex { get; init; }
    }

    public MultipleChoiceQuizControl(VocabularyService vocabularyService, Random random)
    {
        _svc = vocabularyService;
        _rnd = random;
        BackColor = AppColors.Bg;
        Padding = new Padding(12);
        DoubleBuffered = true;
        BuildUi();
    }

    public void RefreshSessions() => SessionPicker.RefreshSessionList(_clbMcSessions, _svc);

    private void BuildUi()
    {
        var lay = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        lay.RowStyles.Add(new RowStyle(SizeType.Absolute, 120f));
        lay.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        lay.RowStyles.Add(new RowStyle(SizeType.Absolute, 0f));

        var setup = new GroupBox { Text = "Thiết lập", Dock = DockStyle.Fill, Padding = new Padding(10) };
        var f = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = true };
        f.Controls.Add(new Label { Text = "Số câu:", AutoSize = true, Padding = new Padding(0, 8, 6, 0) });
        _nudMc = new NumericUpDown { Minimum = 1, Maximum = 500, Value = 25, Width = 70 };
        f.Controls.Add(_nudMc);
        foreach (var preset in new[] { 25, 35, 50 })
        {
            var b = new Button { Text = preset.ToString() };
            UiHelpers.StyleGhostButton(b);
            b.AutoSize = false;
            b.Width = 48;
            var v = preset;
            b.Click += (_, _) => _nudMc.Value = v;
            f.Controls.Add(b);
        }
        f.Controls.Add(new Label { Text = "Phần (để trống = tất cả):", AutoSize = true, Padding = new Padding(16, 8, 6, 0) });
        _clbMcSessions = new CheckedListBox { Width = 320, Height = 80, CheckOnClick = true };
        f.Controls.Add(_clbMcSessions);
        var btnStart = new Button { Text = "Bắt đầu làm bài", AutoSize = true };
        UiHelpers.StylePrimaryButton(btnStart);
        btnStart.Click += (_, _) => StartMcQuiz();
        f.Controls.Add(btnStart);
        setup.Controls.Add(f);
        lay.Controls.Add(setup, 0, 0);

        _mcWork = new Panel { Dock = DockStyle.Fill, BackColor = AppColors.Bg, Visible = false };
        var wLay = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 5, ColumnCount = 1 };
        wLay.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));
        wLay.RowStyles.Add(new RowStyle(SizeType.Absolute, 120f));
        wLay.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        wLay.RowStyles.Add(new RowStyle(SizeType.Absolute, 44f));
        wLay.RowStyles.Add(new RowStyle(SizeType.Absolute, 0f));
        _mcProgress = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
        _mcQ = new Label { Dock = DockStyle.Fill, Font = new Font(Font.FontFamily, 12f, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft };
        var optPanel = new Panel { Dock = DockStyle.Fill };
        var optFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true };
        for (var i = 0; i < 4; i++)
        {
            var rb = new RadioButton { AutoSize = true, Margin = new Padding(6), Tag = i };
            rb.CheckedChanged += McRadioChanged;
            _mcRadios.Add(rb);
            optFlow.Controls.Add(rb);
        }
        optPanel.Controls.Add(optFlow);
        var nav = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
        var bPrev = new Button { Text = "← Câu trước" };
        UiHelpers.StyleGhostButton(bPrev);
        bPrev.Click += (_, _) => McNav(-1);
        var bNext = new Button { Text = "Câu sau →" };
        UiHelpers.StyleGhostButton(bNext);
        bNext.Click += (_, _) => McNav(1);
        var bSubmit = new Button { Text = "Nộp bài" };
        UiHelpers.StylePrimaryButton(bSubmit);
        bSubmit.Click += (_, _) => McSubmit();
        nav.Controls.Add(bPrev);
        nav.Controls.Add(bNext);
        nav.Controls.Add(bSubmit);
        wLay.Controls.Add(_mcProgress, 0, 0);
        wLay.Controls.Add(_mcQ, 0, 1);
        wLay.Controls.Add(optPanel, 0, 2);
        wLay.Controls.Add(nav, 0, 3);
        _mcWork.Controls.Add(wLay);

        _mcResult = new Panel { Dock = DockStyle.Fill, Visible = false, BackColor = AppColors.Bg };
        var rLay = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4 };
        rLay.RowStyles.Add(new RowStyle(SizeType.Absolute, 48f));
        rLay.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        rLay.RowStyles.Add(new RowStyle(SizeType.Absolute, 44f));
        _mcScore = new Label { Dock = DockStyle.Fill, Font = new Font(Font.FontFamily, 13f, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft };
        _mcDetail = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Visible = false, BackColor = Color.White, HideSelection = false };
        var rBtn = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = true };
        var bMcPrevQ = new Button { Text = "← Câu trước" };
        UiHelpers.StyleGhostButton(bMcPrevQ);
        bMcPrevQ.Click += (_, _) => McReviewNavigate(-1);
        var bMcNextQ = new Button { Text = "Câu sau →" };
        UiHelpers.StyleGhostButton(bMcNextQ);
        bMcNextQ.Click += (_, _) => McReviewNavigate(1);
        var bRev = new Button { Text = "Xem lại" };
        UiHelpers.StyleGhostButton(bRev);
        bRev.Click += (_, _) =>
        {
            _mcReviewVisible = !_mcReviewVisible;
            _mcDetail.Visible = _mcReviewVisible;
            bRev.Text = _mcReviewVisible ? "Ẩn xem lại" : "Xem lại";
            if (_mcReviewVisible)
                McHighlightReviewLine();
        };
        var bRedo = new Button { Text = "Làm lại (cùng bài)" };
        UiHelpers.StylePrimaryButton(bRedo);
        bRedo.Click += (_, _) => McRedoSame();
        var bEnd = new Button { Text = "Kết thúc" };
        UiHelpers.StyleGhostButton(bEnd);
        bEnd.Click += (_, _) => McEnd();
        rBtn.Controls.Add(bMcPrevQ);
        rBtn.Controls.Add(bMcNextQ);
        rBtn.Controls.Add(bRev);
        rBtn.Controls.Add(bRedo);
        rBtn.Controls.Add(bEnd);
        rLay.Controls.Add(_mcScore, 0, 0);
        rLay.Controls.Add(_mcDetail, 0, 1);
        rLay.Controls.Add(rBtn, 0, 2);
        _mcResult.Controls.Add(rLay);

        var host = new Panel { Dock = DockStyle.Fill };
        host.Controls.Add(_mcResult);
        host.Controls.Add(_mcWork);
        lay.Controls.Add(host, 0, 1);
        Controls.Add(lay);
        Enter += (_, _) => RefreshSessions();
    }

    private void StartMcQuiz()
    {
        var ids = SessionPicker.GetCheckedSessionIds(_clbMcSessions, _svc);
        var pool = _svc.GetWordsForQuiz(ids.Count == 0 ? null : ids);
        if (pool.Count < 2)
        {
            MessageBox.Show("Cần ít nhất 2 từ trong phạm vi đã chọn để tạo đáp án nhiễu.", "Thiếu dữ liệu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var n = (int)_nudMc.Value;
        n = Math.Min(n, pool.Count);
        var snapshot = BuildMcQuestions(pool.ToList(), n, _rnd);
        _mcQuestions = snapshot;
        _mcLastSnapshot = snapshot.Select(q => new McQuestion
        {
            Word = q.Word,
            Options = (string[])q.Options.Clone(),
            CorrectIndex = q.CorrectIndex
        }).ToList();
        _mcAnswers = Enumerable.Repeat(-1, snapshot.Count).ToArray();
        _mcIndex = 0;
        _mcReviewVisible = false;
        _mcDetail.Visible = false;
        _mcResult.Visible = false;
        _mcWork.Visible = true;
        McRenderQuestion();
    }

    private List<McQuestion> BuildMcQuestions(List<WordRow> pool, int count, Random rnd)
    {
        var words = pool.OrderBy(_ => rnd.Next()).Take(count).ToList();
        var allMeanings = pool.Select(VocabularyService.DisplayMeaning).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToList();
        var list = new List<McQuestion>();
        foreach (var w in words)
        {
            var correct = VocabularyService.DisplayMeaning(w);
            var wrongPool = pool.Where(x => x.Id != w.Id).Select(VocabularyService.DisplayMeaning).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToList();
            wrongPool = wrongPool.OrderBy(_ => rnd.Next()).ToList();
            var wrongs = new List<string>();
            foreach (var x in wrongPool)
            {
                if (x == correct) continue;
                wrongs.Add(x);
                if (wrongs.Count >= 3) break;
            }

            while (wrongs.Count < 3 && allMeanings.Count > 0)
            {
                var pick = allMeanings[rnd.Next(allMeanings.Count)];
                if (pick != correct && !wrongs.Contains(pick))
                    wrongs.Add(pick);
                if (wrongs.Count >= 20) break;
            }

            while (wrongs.Count < 3)
                wrongs.Add("(không có đủ nghĩa nhiễu)");

            var opts = wrongs.Take(3).Append(correct).OrderBy(_ => rnd.Next()).ToArray();
            var ci = Array.IndexOf(opts, correct);
            list.Add(new McQuestion { Word = w, Options = opts, CorrectIndex = ci });
        }

        return list;
    }

    private void McRenderQuestion()
    {
        if (_mcQuestions is null || _mcAnswers is null) return;
        var q = _mcQuestions[_mcIndex];
        _mcProgress.Text = $"Câu {_mcIndex + 1} / {_mcQuestions.Count}";
        _mcQ.Text = $"{q.Word.English}  —  [{q.Word.PartOfSpeech}]";
        for (var i = 0; i < 4; i++)
        {
            var rb = _mcRadios[i];
            rb.Text = $"{(char)('A' + i)}. {q.Options[i]}";
            rb.Tag = i;
            rb.CheckedChanged -= McRadioChanged;
            rb.Checked = _mcAnswers[_mcIndex] == i;
            rb.CheckedChanged += McRadioChanged;
        }
    }

    private void McRadioChanged(object? sender, EventArgs e)
    {
        if (_mcAnswers is null || _mcQuestions is null) return;
        if (sender is not RadioButton rb || !rb.Checked) return;
        if (rb.Tag is int idx)
            _mcAnswers[_mcIndex] = idx;
    }

    private void McNav(int delta)
    {
        if (_mcQuestions is null) return;
        _mcIndex = Math.Clamp(_mcIndex + delta, 0, _mcQuestions.Count - 1);
        McRenderQuestion();
    }

    private void McSubmit()
    {
        if (_mcQuestions is null || _mcAnswers is null) return;
        var correct = 0;
        var lines = new List<string>();
        for (var i = 0; i < _mcQuestions.Count; i++)
        {
            var q = _mcQuestions[i];
            var ua = _mcAnswers[i];
            var ok = ua == q.CorrectIndex;
            if (ok) correct++;
            lines.Add(ok ? $"✓ Câu {i + 1}: ĐÚNG — {q.Word.English}" : $"✗ Câu {i + 1}: SAI — {q.Word.English} | Bạn chọn: {(ua < 0 ? "(chưa chọn)" : q.Options[ua])} | Đúng: {q.Options[q.CorrectIndex]}");
        }

        _mcResultLines = lines;
        _mcReviewIdx = 0;
        _mcScore.Text = $"Kết quả: {correct} / {_mcQuestions.Count} câu đúng.";
        _mcDetail.Text = string.Join(Environment.NewLine, lines);
        _mcWork.Visible = false;
        _mcResult.Visible = true;
        _mcReviewVisible = false;
        _mcDetail.Visible = false;
    }

    private void McReviewNavigate(int delta)
    {
        if (_mcResultLines is null || _mcResultLines.Count == 0) return;
        _mcReviewIdx = Math.Clamp(_mcReviewIdx + delta, 0, _mcResultLines.Count - 1);
        McHighlightReviewLine();
    }

    private void McHighlightReviewLine()
    {
        if (_mcResultLines is null || _mcResultLines.Count == 0) return;
        if (!_mcDetail.Visible)
        {
            _mcDetail.Visible = true;
            _mcReviewVisible = true;
        }

        _mcDetail.Focus();
        var line = Math.Clamp(_mcReviewIdx, 0, _mcDetail.Lines.Length - 1);
        var start = _mcDetail.GetFirstCharIndexFromLine(line);
        if (start < 0) return;
        var len = _mcDetail.Lines[line].Length;
        _mcDetail.Select(start, len);
        _mcDetail.ScrollToCaret();
    }

    private void McRedoSame()
    {
        if (_mcLastSnapshot is null || _mcLastSnapshot.Count == 0) return;
        _mcQuestions = _mcLastSnapshot.Select(q => new McQuestion
        {
            Word = q.Word,
            Options = (string[])q.Options.Clone(),
            CorrectIndex = q.CorrectIndex
        }).ToList();
        _mcAnswers = Enumerable.Repeat(-1, _mcQuestions.Count).ToArray();
        _mcIndex = 0;
        _mcResult.Visible = false;
        _mcWork.Visible = true;
        McRenderQuestion();
    }

    private void McEnd()
    {
        _mcWork.Visible = false;
        _mcResult.Visible = false;
        _mcQuestions = null;
        _mcAnswers = null;
        _mcResultLines = null;
        _mcReviewIdx = 0;
    }
}
