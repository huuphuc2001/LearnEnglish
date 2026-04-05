using System.Drawing.Drawing2D;

namespace LearnEnglish.UI;

public static class UiHelpers
{
    public static void StylePrimaryButton(Button b)
    {
        b.FlatStyle = FlatStyle.Flat;
        b.BackColor = AppColors.Primary;
        b.ForeColor = Color.White;
        b.FlatAppearance.BorderSize = 0;
        b.Cursor = Cursors.Hand;
        b.Height = 34;
        b.Padding = new Padding(12, 0, 12, 0);
    }

    public static void StyleGhostButton(Button b)
    {
        b.FlatStyle = FlatStyle.Flat;
        b.BackColor = Color.White;
        b.ForeColor = AppColors.Primary;
        b.FlatAppearance.BorderColor = AppColors.Primary;
        b.Cursor = Cursors.Hand;
        b.Height = 34;
    }

    public static void EnableDoubleBuffer(DataGridView dgv)
    {
        typeof(DataGridView).InvokeMember("DoubleBuffered",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.SetProperty,
            null, dgv, new object[] { true });
    }

    public static DataGridView CreateWordGrid()
    {
        var dgv = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            RowHeadersVisible = false
        };
        EnableDoubleBuffer(dgv);
        dgv.Columns.Add("English", "Từ");
        dgv.Columns.Add("PartOfSpeech", "Loại");
        dgv.Columns.Add("Meaning1", "Nghĩa 1");
        dgv.Columns.Add("Meaning2", "Nghĩa 2");
        dgv.Columns.Add("SessionNames", "Phần");
        return dgv;
    }

    public static FlowLayoutPanel MakeButtonRow(IEnumerable<(string text, EventHandler click)> items)
    {
        var f = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false };
        foreach (var (text, click) in items)
        {
            var b = new Button { Text = text, AutoSize = true };
            StyleGhostButton(b);
            b.Click += click;
            f.Controls.Add(b);
        }

        return f;
    }

    public static void CardPaint(object? sender, PaintEventArgs e)
    {
        if (sender is not Panel p) return;
        using var pen = new Pen(AppColors.Border, 1);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var r = new Rectangle(0, 0, p.Width - 1, p.Height - 1);
        using var path = RoundedRect(r, 12);
        e.Graphics.DrawPath(pen, path);
    }

    public static GraphicsPath RoundedRect(Rectangle b, int r)
    {
        var d = r * 2;
        var path = new GraphicsPath();
        path.AddArc(b.Left, b.Top, d, d, 180, 90);
        path.AddArc(b.Right - d, b.Top, d, d, 270, 90);
        path.AddArc(b.Right - d, b.Bottom - d, d, d, 0, 90);
        path.AddArc(b.Left, b.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static string? PromptRenameSession(IWin32Window? owner, string current)
    {
        using var f = new Form
        {
            Text = "Đổi tên phần",
            ClientSize = new Size(416, 132),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            MaximizeBox = false,
            MinimizeBox = false,
            ShowInTaskbar = false
        };
        var l = new Label { Text = "Tên phần mới:", Location = new Point(12, 12), AutoSize = true };
        var tb = new TextBox { Location = new Point(12, 34), Width = 380, Text = current };
        var ok = new Button { Text = "Lưu", Location = new Point(216, 72), DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Hủy", Location = new Point(308, 72), DialogResult = DialogResult.Cancel };
        f.Controls.Add(l);
        f.Controls.Add(tb);
        f.Controls.Add(ok);
        f.Controls.Add(cancel);
        f.AcceptButton = ok;
        f.CancelButton = cancel;
        return f.ShowDialog(owner) == DialogResult.OK ? tb.Text.Trim() : null;
    }
}
