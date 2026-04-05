using LearnEnglish.Models;
using LearnEnglish.Services;

namespace LearnEnglish.UI.Tabs;

public sealed class MatchingGameControl : UserControl
{
    private readonly VocabularyService _svc;
    private readonly Random _rnd;
    private CheckedListBox _clbMatchSessions = null!;
    private NumericUpDown _nudPairs = null!;
    private FlowLayoutPanel _matchLeft = null!;
    private FlowLayoutPanel _matchRight = null!;
    private List<MatchTile>? _matchTiles;
    private MatchTile? _matchFirst;

    private sealed class MatchTile
    {
        public required long WordId { get; init; }
        public required bool IsEnglish { get; init; }
        public required string Text { get; init; }
        public required Button Button { get; init; }
    }

    public MatchingGameControl(VocabularyService vocabularyService, Random random)
    {
        _svc = vocabularyService;
        _rnd = random;
        BackColor = AppColors.Bg;
        Padding = new Padding(12);
        DoubleBuffered = true;
        BuildUi();
    }

    public void RefreshSessions() => SessionPicker.RefreshSessionList(_clbMatchSessions, _svc);

    private void BuildUi()
    {
        var lay = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3 };
        lay.RowStyles.Add(new RowStyle(SizeType.Absolute, 120f));
        lay.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        lay.RowStyles.Add(new RowStyle(SizeType.Absolute, 48f));

        var top = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true };
        top.Controls.Add(new Label
        {
            Text = "Chọn số cặp và phần (để trống phần = tất cả). Click từ Anh rồi click nghĩa để ghép.",
            AutoSize = true,
            MaximumSize = new Size(540, 0)
        });
        top.Controls.Add(new Label { Text = "Số cặp:", AutoSize = true, Padding = new Padding(12, 8, 6, 0) });
        _nudPairs = new NumericUpDown { Minimum = 2, Maximum = 50, Value = 5, Width = 56 };
        top.Controls.Add(_nudPairs);
        foreach (var preset in new[] { 5, 10, 15 })
        {
            var pv = preset;
            var pb = new Button { Text = preset.ToString() };
            UiHelpers.StyleGhostButton(pb);
            pb.AutoSize = false;
            pb.Width = 44;
            pb.Click += (_, _) => _nudPairs.Value = pv;
            top.Controls.Add(pb);
        }

        top.Controls.Add(new Label { Text = "Phần:", AutoSize = true, Padding = new Padding(12, 8, 6, 0) });
        _clbMatchSessions = new CheckedListBox { Width = 300, Height = 80, CheckOnClick = true };
        top.Controls.Add(_clbMatchSessions);
        var b = new Button { Text = "Vòng mới" };
        UiHelpers.StylePrimaryButton(b);
        b.Click += (_, _) => StartMatchRound();
        top.Controls.Add(b);
        lay.Controls.Add(top, 0, 0);

        _matchLeft = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(8), BackColor = Color.White };
        _matchRight = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(8), BackColor = Color.White };
        var split = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 2 };
        split.RowStyles.Add(new RowStyle(SizeType.Absolute, 28f));
        split.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        split.Controls.Add(new Label { Text = "Tiếng Anh", Dock = DockStyle.Fill, Font = new Font(Font, FontStyle.Bold) }, 0, 0);
        split.Controls.Add(new Label { Text = "Nghĩa (đã trộn)", Dock = DockStyle.Fill, Font = new Font(Font, FontStyle.Bold) }, 1, 0);
        split.Controls.Add(_matchLeft, 0, 1);
        split.Controls.Add(_matchRight, 1, 1);
        lay.Controls.Add(split, 0, 1);

        var bot = new Label { Dock = DockStyle.Fill, Text = "Gợi ý: đọc to từ khi ghép đúng để ghi nhớ sâu hơn.", ForeColor = AppColors.Muted };
        lay.Controls.Add(bot, 0, 2);
        Controls.Add(lay);
        Enter += (_, _) => RefreshSessions();
    }

    private void StartMatchRound()
    {
        var ids = SessionPicker.GetCheckedSessionIds(_clbMatchSessions, _svc);
        var pool = _svc.GetWordsForQuiz(ids.Count == 0 ? null : ids);
        var want = (int)_nudPairs.Value;
        if (pool.Count < 2)
        {
            MessageBox.Show("Cần ít nhất 2 từ trong phạm vi đã chọn.", "Thiếu dữ liệu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (want > pool.Count)
        {
            MessageBox.Show($"Trong phạm vi chỉ có {pool.Count} từ — giảm «Số cặp» xuống tối đa {pool.Count}.", "Thiếu từ", MessageBoxButtons.OK, MessageBoxIcon.Information);
            _nudPairs.Value = pool.Count;
            want = pool.Count;
        }

        var pick = pool.OrderBy(_ => _rnd.Next()).Take(want).ToList();
        _matchLeft.Controls.Clear();
        _matchRight.Controls.Clear();
        _matchTiles = new List<MatchTile>();
        _matchFirst = null;

        foreach (var w in pick.OrderBy(_ => _rnd.Next()))
        {
            var btn = new Button { Text = w.English, AutoSize = true, Padding = new Padding(14, 10, 14, 10), Margin = new Padding(6), Tag = w.Id };
            UiHelpers.StyleGhostButton(btn);
            btn.Click += MatchClick;
            _matchLeft.Controls.Add(btn);
            _matchTiles.Add(new MatchTile { WordId = w.Id, IsEnglish = true, Text = w.English, Button = btn });
        }

        foreach (var w in pick.OrderBy(_ => _rnd.Next()))
        {
            var text = VocabularyService.DisplayMeaning(w);
            var btn = new Button { Text = text, AutoSize = true, Padding = new Padding(14, 10, 14, 10), Margin = new Padding(6), Tag = w.Id };
            UiHelpers.StyleGhostButton(btn);
            btn.Click += MatchClick;
            _matchRight.Controls.Add(btn);
            _matchTiles.Add(new MatchTile { WordId = w.Id, IsEnglish = false, Text = text, Button = btn });
        }
    }

    private void MatchClick(object? sender, EventArgs e)
    {
        if (sender is not Button b || b.Tag is not long wid) return;
        var tile = _matchTiles?.FirstOrDefault(t => t.Button == b);
        if (tile is null || !tile.Button.Enabled) return;

        if (_matchFirst is null)
        {
            _matchFirst = tile;
            tile.Button.BackColor = Color.FromArgb(230, 240, 255);
            return;
        }

        if (_matchFirst.Button == tile.Button) return;

        var first = _matchFirst;
        _matchFirst = null;
        first.Button.BackColor = Color.White;

        var ok = first.WordId == wid && first.IsEnglish != tile.IsEnglish;
        if (ok)
        {
            first.Button.Enabled = false;
            tile.Button.Enabled = false;
            first.Button.BackColor = Color.FromArgb(220, 255, 230);
            tile.Button.BackColor = Color.FromArgb(220, 255, 230);
            if (_matchTiles != null && _matchTiles.All(t => !t.IsEnglish || !t.Button.Enabled))
                MessageBox.Show("Hoàn thành vòng! Bấm «Vòng mới» để luyện tiếp.", "Tuyệt", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        else
        {
            MessageBox.Show("Chưa khớp — thử cặp khác.", "Sai", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
