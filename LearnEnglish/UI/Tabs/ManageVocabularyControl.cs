using LearnEnglish.Models;
using LearnEnglish.Services;

namespace LearnEnglish.UI.Tabs;

public sealed class ManageVocabularyControl : UserControl
{
    private readonly VocabularyService _svc;
    private DataGridView _dgvAll = null!;
    private DataGridView _dgvPending = null!;
    private readonly List<PendingWord> _pending = new();
    private CheckedListBox _clbManageSessions = null!;
    private TextBox _tbNewSession = null!;
    private TextBox _tbManualEnglish = null!;
    private ComboBox _cbManualPos = null!;
    private TextBox _tbManualM1 = null!;
    private TextBox _tbManualM2 = null!;
    private readonly ToolTip _toolTip = new() { ShowAlways = false };

    private static readonly string[] PartOfSpeechOptions =
    [
        "(n) danh từ",
        "(v) động từ",
        "(adj) tính từ",
        "(adv) trạng từ",
        "(prep) giới từ",
        "(conj) liên từ",
        "(pron) đại từ",
        "(det) hạn định từ",
        "(num) số từ",
        "(interj) thán từ",
        "(aux) trợ động từ",
        "(modal) động từ khuyết thiếu"
    ];

    public event EventHandler? DataChanged;

    public ManageVocabularyControl(VocabularyService vocabularyService)
    {
        _svc = vocabularyService;
        BackColor = AppColors.Bg;
        Padding = new Padding(12);
        DoubleBuffered = true;
        BuildUi();
    }

    public void OnDatabaseReset()
    {
        _pending.Clear();
        RefreshPendingGrid();
        RefreshManageGrid();
        SessionPicker.RefreshSessionList(_clbManageSessions, _svc);
    }

    public void RefreshGrids()
    {
        RefreshManageGrid();
        RefreshPendingGrid();
        SessionPicker.RefreshSessionList(_clbManageSessions, _svc);
    }

    private void RaiseDataChanged() => DataChanged?.Invoke(this, EventArgs.Empty);

    private IWin32Window? Owner => FindForm();

    private void BuildUi()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 58f));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 42f));
        Controls.Add(root);

        var left = new GroupBox { Text = "Từ đã lưu trong cơ sở dữ liệu", Dock = DockStyle.Fill, Padding = new Padding(10) };
        var leftLay = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1 };
        leftLay.RowStyles.Add(new RowStyle(SizeType.Absolute, 44f));
        leftLay.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        _dgvAll = UiHelpers.CreateWordGrid();
        leftLay.Controls.Add(UiHelpers.MakeButtonRow(new (string text, EventHandler click)[]
        {
            ("Làm mới danh sách", (_, _) => RefreshManageGrid()),
            ("Sửa từ đang chọn", (_, _) => EditSelectedWord()),
            ("Xóa từ đang chọn", (_, _) => DeleteSelectedWord())
        }), 0, 0);
        leftLay.Controls.Add(_dgvAll, 0, 1);
        left.Controls.Add(leftLay);
        root.Controls.Add(left, 0, 0);

        var rightTop = new GroupBox { Text = "Nạp từ mới (Excel / tay) — chọn phần (session) trước khi nạp", Dock = DockStyle.Fill, Padding = new Padding(10) };
        var gbShell = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1 };
        gbShell.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        gbShell.RowStyles.Add(new RowStyle(SizeType.Absolute, 52f));

        var scrollImport = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            TabStop = true,
            Padding = new Padding(0, 0, 0, 2)
        };

        const int importPendingGridHeight = 280;
        var importContentHeight = 44 + 112 + 44 + 40 + 156 + 44 + importPendingGridHeight;
        var rt = new TableLayoutPanel
        {
            ColumnCount = 1,
            RowCount = 7,
            Location = Point.Empty,
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            AutoSize = false,
            Height = importContentHeight,
            Width = 320
        };
        rt.RowStyles.Add(new RowStyle(SizeType.Absolute, 44f));
        rt.RowStyles.Add(new RowStyle(SizeType.Absolute, 112f));
        rt.RowStyles.Add(new RowStyle(SizeType.Absolute, 44f));
        rt.RowStyles.Add(new RowStyle(SizeType.Absolute, 40f));
        rt.RowStyles.Add(new RowStyle(SizeType.Absolute, 156f));
        rt.RowStyles.Add(new RowStyle(SizeType.Absolute, 44f));
        rt.RowStyles.Add(new RowStyle(SizeType.Absolute, importPendingGridHeight));

        var addSessionRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, Padding = new Padding(0, 2, 0, 4) };
        addSessionRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100f));
        addSessionRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        addSessionRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        addSessionRow.Controls.Add(new Label { Text = "Tên phần mới:", TextAlign = ContentAlignment.MiddleLeft, Dock = DockStyle.Fill }, 0, 0);
        _tbNewSession = new TextBox { Dock = DockStyle.Fill, Margin = new Padding(0, 4, 8, 0), PlaceholderText = "Ví dụ: Body Parts, Restaurant…" };
        addSessionRow.Controls.Add(_tbNewSession, 1, 0);
        var btnAddSess = new Button { Text = "Thêm phần", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 2, 0, 0) };
        UiHelpers.StylePrimaryButton(btnAddSess);
        btnAddSess.Click += (_, _) => AddNewSessionFromText();
        addSessionRow.Controls.Add(btnAddSess, 2, 0);
        rt.Controls.Add(addSessionRow, 0, 0);

        var sessBlock = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1, Padding = new Padding(0, 0, 0, 4) };
        sessBlock.RowStyles.Add(new RowStyle(SizeType.Absolute, 22f));
        sessBlock.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        sessBlock.Controls.Add(new Label { Text = "Các phần hiện có (tick để gán khi nạp từ):", Dock = DockStyle.Fill, TextAlign = ContentAlignment.BottomLeft }, 0, 0);
        _clbManageSessions = new CheckedListBox { Dock = DockStyle.Fill, CheckOnClick = true, IntegralHeight = false };
        sessBlock.Controls.Add(_clbManageSessions, 0, 1);
        rt.Controls.Add(sessBlock, 0, 1);

        var sessionOps = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, Padding = new Padding(0, 2, 0, 0) };
        var btnEditSess = new Button { Text = "Sửa tên phần", AutoSize = true };
        UiHelpers.StyleGhostButton(btnEditSess);
        btnEditSess.Click += (_, _) => EditSelectedManageSession();
        var btnDelSess = new Button { Text = "Xóa phần", AutoSize = true };
        UiHelpers.StyleGhostButton(btnDelSess);
        btnDelSess.Click += (_, _) => DeleteSelectedManageSession();
        sessionOps.Controls.Add(new Label { Text = "Phần đang chọn (click 1 dòng):", AutoSize = true, Padding = new Padding(0, 8, 8, 0) });
        sessionOps.Controls.Add(btnEditSess);
        sessionOps.Controls.Add(btnDelSess);
        rt.Controls.Add(sessionOps, 0, 2);

        var importRow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(0, 4, 0, 0) };
        var btnExcel = new Button { Text = "Import Excel…", AutoSize = true, UseVisualStyleBackColor = true };
        btnExcel.Click += (_, _) => ImportExcel();
        importRow.Controls.Add(btnExcel);
        rt.Controls.Add(importRow, 0, 3);

        var manual = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(0, 6, 0, 0) };
        manual.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 88f));
        manual.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        for (var i = 0; i < 4; i++)
            manual.RowStyles.Add(new RowStyle(SizeType.Absolute, 34f));
        _tbManualEnglish = new TextBox();
        _cbManualPos = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        _cbManualPos.Items.AddRange(PartOfSpeechOptions);
        _cbManualPos.SelectedIndex = 0;
        _tbManualM1 = new TextBox();
        _tbManualM2 = new TextBox { PlaceholderText = "Nếu không có nghĩa phụ thì bỏ trống" };
        _toolTip.SetToolTip(_tbManualM2, "Nếu không có nghĩa phụ thì bỏ trống.");
        void AddManualRow(int row, string label, Control c)
        {
            manual.Controls.Add(new Label { Text = label, TextAlign = ContentAlignment.MiddleLeft, Dock = DockStyle.Fill }, 0, row);
            c.Dock = DockStyle.Fill;
            c.Margin = new Padding(0, 2, 0, 2);
            manual.Controls.Add(c, 1, row);
        }
        AddManualRow(0, "Từ:", _tbManualEnglish);
        AddManualRow(1, "Loại:", _cbManualPos);
        AddManualRow(2, "Nghĩa 1:", _tbManualM1);
        AddManualRow(3, "Nghĩa 2:", _tbManualM2);
        rt.Controls.Add(manual, 0, 4);

        var pendBtn = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = true, Padding = new Padding(0, 4, 0, 0) };
        var btnAddPending = new Button { Text = "Thêm vào danh sách chờ", AutoSize = true };
        UiHelpers.StyleGhostButton(btnAddPending);
        btnAddPending.Click += (_, _) =>
        {
            var e = _tbManualEnglish.Text.Trim();
            if (string.IsNullOrEmpty(e))
            {
                MessageBox.Show("Nhập từ tiếng Anh.", "Thiếu dữ liệu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var pos = _cbManualPos.SelectedItem?.ToString() ?? "";
            _pending.Add(new PendingWord { English = e, PartOfSpeech = pos, Meaning1 = _tbManualM1.Text.Trim(), Meaning2 = _tbManualM2.Text.Trim() });
            _tbManualEnglish.Clear();
            _tbManualM1.Clear();
            _tbManualM2.Clear();
            if (_cbManualPos.Items.Count > 0)
                _cbManualPos.SelectedIndex = 0;
            RefreshPendingGrid();
        };
        var btnRemovePending = new Button { Text = "Xóa hàng đã chọn", AutoSize = true };
        UiHelpers.StyleGhostButton(btnRemovePending);
        btnRemovePending.Click += (_, _) => RemovePendingCheckedRows();
        var btnClearPending = new Button { Text = "Xóa danh sách chờ", AutoSize = true };
        UiHelpers.StyleGhostButton(btnClearPending);
        btnClearPending.Click += (_, _) =>
        {
            if (MessageBox.Show("Xóa toàn bộ dòng đang chờ?", "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                _pending.Clear();
                RefreshPendingGrid();
            }
        };
        pendBtn.Controls.Add(btnAddPending);
        pendBtn.Controls.Add(btnRemovePending);
        pendBtn.Controls.Add(btnClearPending);
        rt.Controls.Add(pendBtn, 0, 5);

        _dgvPending = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = false,
            AllowUserToAddRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            RowHeadersVisible = false,
            MinimumSize = new Size(100, importPendingGridHeight - 8),
            ScrollBars = ScrollBars.Vertical
        };
        UiHelpers.EnableDoubleBuffer(_dgvPending);
        _dgvPending.Columns.Add(new DataGridViewCheckBoxColumn { Name = "Chon", HeaderText = "Chọn", FillWeight = 18f, MinimumWidth = 52 });
        _dgvPending.Columns.Add("English", "Từ");
        _dgvPending.Columns.Add("PartOfSpeech", "Loại");
        _dgvPending.Columns.Add("Meaning1", "Nghĩa 1");
        _dgvPending.Columns.Add("Meaning2", "Nghĩa 2");
        foreach (DataGridViewColumn col in _dgvPending.Columns)
            col.ReadOnly = col.Name != "Chon";
        rt.Controls.Add(_dgvPending, 0, 6);

        var bottomCommit = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 8, 0, 0) };
        var btnCancel = new Button { Text = "Bỏ nạp (không lưu DB)", AutoSize = true };
        UiHelpers.StyleGhostButton(btnCancel);
        btnCancel.Click += (_, _) =>
        {
            if (_pending.Count == 0) return;
            if (MessageBox.Show("Hủy toàn bộ từ trong danh sách chờ? Không ghi vào CSDL.", "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                _pending.Clear();
                RefreshPendingGrid();
            }
        };
        var btnOk = new Button { Text = "Đồng ý nạp vào CSDL", AutoSize = true };
        UiHelpers.StylePrimaryButton(btnOk);
        btnOk.Click += (_, _) => CommitPending();
        bottomCommit.Controls.Add(btnCancel);
        bottomCommit.Controls.Add(btnOk);

        scrollImport.Controls.Add(rt);
        scrollImport.Resize += (_, _) =>
        {
            var w = scrollImport.ClientSize.Width;
            if (w > 0)
                rt.Width = w - 2;
        };

        gbShell.Controls.Add(scrollImport, 0, 0);
        gbShell.Controls.Add(bottomCommit, 0, 1);
        rightTop.Controls.Add(gbShell);
        root.Controls.Add(rightTop, 1, 0);

        var hint = new GroupBox { Text = "Định dạng Excel (sheet 1)", Dock = DockStyle.Fill, Padding = new Padding(10) };
        hint.Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            Text = "Dòng 1: tiêu đề (bỏ qua). Từ dòng 2:\nA = Từ tiếng Anh | B = Loại từ | C = Nghĩa tiếng Việt 1 | D = Nghĩa 2 (tuỳ chọn).\nSau import, kiểm tra bảng chờ bên phải rồi bấm «Đồng ý nạp» — chỉ lúc đó dữ liệu mới vào SQLite."
        });
        root.Controls.Add(hint, 0, 1);
        root.SetColumnSpan(hint, 2);
    }

    private void RefreshManageGrid()
    {
        _dgvAll.Rows.Clear();
        var list = _svc.GetAllWordsForGrid().ToList();
        foreach (var w in list)
        {
            var partLabel = string.IsNullOrWhiteSpace(w.SessionNames) ? "Chưa phân loại" : w.SessionNames;
            var i = _dgvAll.Rows.Add(w.English, w.PartOfSpeech, w.Meaning1, w.Meaning2 ?? "", partLabel);
            _dgvAll.Rows[i].Tag = w.Id;
        }

        SessionPicker.RefreshSessionList(_clbManageSessions, _svc);
    }

    private void RefreshPendingGrid()
    {
        _dgvPending.Rows.Clear();
        foreach (var p in _pending)
            _dgvPending.Rows.Add(false, p.English, p.PartOfSpeech, p.Meaning1, p.Meaning2);
    }

    private void AddNewSessionFromText()
    {
        var n = _tbNewSession.Text.Trim();
        if (string.IsNullOrEmpty(n)) return;
        _svc.EnsureSession(n);
        _tbNewSession.Clear();
        SessionPicker.RefreshSessionList(_clbManageSessions, _svc);
        RaiseDataChanged();
    }

    private string? GetSelectedManageSessionName()
    {
        if (_clbManageSessions.SelectedIndex < 0) return null;
        return _clbManageSessions.Items[_clbManageSessions.SelectedIndex]?.ToString();
    }

    private void EditSelectedManageSession()
    {
        var name = GetSelectedManageSessionName();
        if (string.IsNullOrEmpty(name))
        {
            MessageBox.Show("Click chọn một phần trong danh sách (một dòng).", "Chưa chọn", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var sess = _svc.GetSessions().FirstOrDefault(s => s.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (sess is null) return;

        var newName = UiHelpers.PromptRenameSession(Owner, sess.Name);
        if (string.IsNullOrWhiteSpace(newName)) return;

        try
        {
            _svc.RenameSession(sess.Id, newName);
            SessionPicker.RefreshSessionList(_clbManageSessions, _svc);
            RefreshManageGrid();
            RaiseDataChanged();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void DeleteSelectedManageSession()
    {
        var name = GetSelectedManageSessionName();
        if (string.IsNullOrEmpty(name))
        {
            MessageBox.Show("Click chọn một phần cần xóa.", "Chưa chọn", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var sess = _svc.GetSessions().FirstOrDefault(s => s.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (sess is null) return;

        var msg = $"Xóa phần «{name}»?\n\nCác từ thuộc phần này sẽ không bị xóa — chỉ gỡ khỏi phần. Từ không còn phần nào sẽ hiển thị «Chưa phân loại» trong danh sách từ đã lưu.";
        if (MessageBox.Show(msg, "Xác nhận xóa phần", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        try
        {
            _svc.DeleteSessionUnlinkWords(sess.Id);
            SessionPicker.RefreshSessionList(_clbManageSessions, _svc);
            RefreshManageGrid();
            RaiseDataChanged();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void RemovePendingCheckedRows()
    {
        var remove = new List<int>();
        for (var i = 0; i < _dgvPending.Rows.Count; i++)
        {
            if (_dgvPending.Rows[i].Cells["Chon"].Value is bool b && b)
                remove.Add(i);
        }

        if (remove.Count == 0)
        {
            MessageBox.Show("Tick cột «Chọn» ở các hàng cần xóa khỏi danh sách chờ.", "Chưa chọn hàng", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        remove.Sort();
        remove.Reverse();
        foreach (var idx in remove)
            _pending.RemoveAt(idx);
        RefreshPendingGrid();
    }

    private void ImportExcel()
    {
        using var ofd = new OpenFileDialog { Filter = "Excel|*.xlsx;*.xlsm", Title = "Chọn file Excel" };
        if (ofd.ShowDialog() != DialogResult.OK) return;
        try
        {
            var rows = ExcelImportService.ReadPendingWords(ofd.FileName);
            if (rows.Count == 0)
            {
                MessageBox.Show("Không đọc được dòng dữ liệu nào (bỏ qua dòng trống / thiếu từ).", "Import", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            _pending.AddRange(rows);
            RefreshPendingGrid();
            MessageBox.Show($"Đã thêm {rows.Count} dòng vào danh sách chờ. Hãy kiểm tra và tick phần (session), rồi bấm «Đồng ý nạp».", "Import", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Lỗi đọc Excel: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void CommitPending()
    {
        if (_pending.Count == 0)
        {
            MessageBox.Show("Danh sách chờ đang trống.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var ids = SessionPicker.GetCheckedSessionIds(_clbManageSessions, _svc);
        if (ids.Count == 0)
        {
            MessageBox.Show("Tick ít nhất một phần (session) để gán cho các từ.", "Thiếu session", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            _svc.InsertWordsWithSessions(_pending, ids);
            _pending.Clear();
            RefreshPendingGrid();
            RefreshManageGrid();
            SessionPicker.RefreshSessionList(_clbManageSessions, _svc);
            MessageBox.Show("Đã lưu vào cơ sở dữ liệu.", "Xong", MessageBoxButtons.OK, MessageBoxIcon.Information);
            RaiseDataChanged();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void EditSelectedWord()
    {
        if (_dgvAll.CurrentRow?.Tag is not long id) return;
        var w = _svc.GetAllWordsForGrid().FirstOrDefault(x => x.Id == id);
        if (w is null) return;

        using var f = new Form
        {
            Text = "Sửa từ",
            Width = 520,
            Height = 430,
            StartPosition = FormStartPosition.CenterParent,
            Font = Font,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false
        };

        var tbE = new TextBox { Text = w.English };
        var tbP = new TextBox { Text = w.PartOfSpeech };
        var tbM1 = new TextBox { Text = w.Meaning1 };
        var tbM2 = new TextBox { Text = w.Meaning2 ?? "" };
        var clb = new CheckedListBox { Height = 140, CheckOnClick = true, IntegralHeight = false };
        foreach (var s in _svc.GetSessions())
        {
            var on = w.SessionNames.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .Contains(s.Name, StringComparer.OrdinalIgnoreCase);
            clb.Items.Add(s.Name, on);
        }

        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(16, 16, 16, 8) };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 118));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        var row = 0;
        void AddRow(string label, Control c)
        {
            grid.Controls.Add(new Label { Text = label, Anchor = AnchorStyles.Right, AutoSize = true, Margin = new Padding(0, 6, 8, 0) }, 0, row);
            c.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
            grid.Controls.Add(c, 1, row);
            row++;
        }

        AddRow("Từ (Anh)", tbE);
        AddRow("Loại từ", tbP);
        AddRow("Nghĩa 1", tbM1);
        AddRow("Nghĩa 2", tbM2);
        grid.Controls.Add(new Label { Text = "Phần", Anchor = AnchorStyles.Right, AutoSize = true, Margin = new Padding(0, 6, 8, 0) }, 0, row);
        grid.Controls.Add(clb, 1, row);

        var btnRow = new FlowLayoutPanel { Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft, Height = 52, Padding = new Padding(12, 8, 12, 8) };
        var btnOk = new Button { Text = "Lưu", DialogResult = DialogResult.OK, AutoSize = true };
        var btnCancel = new Button { Text = "Hủy", DialogResult = DialogResult.Cancel, AutoSize = true };
        UiHelpers.StylePrimaryButton(btnOk);
        UiHelpers.StyleGhostButton(btnCancel);
        btnRow.Controls.Add(btnOk);
        btnRow.Controls.Add(btnCancel);

        f.Controls.Add(grid);
        f.Controls.Add(btnRow);
        f.AcceptButton = btnOk;
        f.CancelButton = btnCancel;

        if (f.ShowDialog(Owner) != DialogResult.OK) return;

        try
        {
            _svc.UpdateWord(id, tbE.Text, tbP.Text, tbM1.Text, tbM2.Text);
            var sessIds = new List<long>();
            var allS = _svc.GetSessions().ToDictionary(x => x.Name, x => x.Id, StringComparer.OrdinalIgnoreCase);
            foreach (var item in clb.CheckedItems)
            {
                var name = item?.ToString() ?? "";
                if (allS.TryGetValue(name, out var sid))
                    sessIds.Add(sid);
            }

            if (sessIds.Count == 0)
            {
                MessageBox.Show("Chọn ít nhất một phần (session).", "Thiếu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _svc.ReplaceWordSessions(id, sessIds);
            RefreshManageGrid();
            RaiseDataChanged();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void DeleteSelectedWord()
    {
        if (_dgvAll.CurrentRow?.Tag is not long id) return;
        if (MessageBox.Show("Xóa từ này khỏi CSDL?", "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        _svc.DeleteWord(id);
        RefreshManageGrid();
        RaiseDataChanged();
    }
}
