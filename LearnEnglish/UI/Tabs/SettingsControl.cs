using LearnEnglish.Data;

namespace LearnEnglish.UI.Tabs;

public sealed class SettingsControl : UserControl
{
    public event EventHandler? DatabaseReset;
    public event EventHandler? DataDirectoryChanged;

    private TextBox _pathLbl = null!;

    public SettingsControl()
    {
        BackColor = AppColors.Bg;
        Padding = new Padding(16);
        DoubleBuffered = true;
        var t = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1 };
        t.Controls.Add(new Label
        {
            Text = "Thư mục lưu cơ sở dữ liệu (SQLite):",
            AutoSize = true,
            Font = new Font(Font, FontStyle.Bold),
            Padding = new Padding(0, 0, 0, 8)
        }, 0, 0);

        _pathLbl = new TextBox
        {
            ReadOnly = true,
            Dock = DockStyle.Top,
            Height = 52,
            Multiline = true,
            BackColor = Color.White,
            Text = BuildPathDisplay()
        };
        t.Controls.Add(_pathLbl, 0, 1);

        var browseRow = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, AutoSize = true, Padding = new Padding(0, 8, 0, 0), WrapContents = false };
        var btnBrowse = new Button { Text = "Chọn thư mục…" };
        UiHelpers.StyleGhostButton(btnBrowse);
        btnBrowse.Click += (_, _) => BrowseDataDirectory();
        browseRow.Controls.Add(btnBrowse);
        browseRow.Controls.Add(new Label
        {
            Text = "Mặc định lần đầu: C:\\LearnEnglish (nếu không ghi được ổ C thì dùng thư mục trong AppData).",
            AutoSize = true,
            MaximumSize = new Size(520, 0),
            Padding = new Padding(12, 8, 0, 0),
            ForeColor = AppColors.Muted
        });
        t.Controls.Add(browseRow, 0, 2);

        t.Controls.Add(new Label
        {
            AutoSize = true,
            Padding = new Padding(0, 12, 0, 8),
            Text = $"File cấu hình đường dẫn (luôn nằm AppData): {VocabularyDatabase.ConfigPathForDisplay}"
        }, 0, 3);

        t.Controls.Add(new Label
        {
            AutoSize = true,
            Padding = new Padding(0, 0, 0, 8),
            Text = "Gỡ cài đặt app: file DB nằm ở thư mục bạn chọn ở trên. Reset bên dưới xóa toàn bộ từ trong DB hiện tại."
        }, 0, 4);

        var btn = new Button { Text = "Reset database (xóa mọi từ & phần)", AutoSize = true };
        UiHelpers.StyleGhostButton(btn);
        btn.ForeColor = Color.DarkRed;
        btn.FlatAppearance.BorderColor = Color.DarkRed;
        btn.Click += (_, _) =>
        {
            if (MessageBox.Show("Bạn chắc chắn muốn XÓA HẾT từ vựng và phần trong database? Thao tác không hoàn tác.", "Xác nhận reset", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;
            VocabularyDatabase.ResetAllData();
            DatabaseReset?.Invoke(this, EventArgs.Empty);
            MessageBox.Show("Đã reset database.", "Xong", MessageBoxButtons.OK, MessageBoxIcon.Information);
        };
        t.Controls.Add(btn, 0, 5);
        Controls.Add(t);
    }

    public void RefreshPathDisplay()
    {
        VocabularyDatabase.ReloadDataDirectoryFromConfig();
        _pathLbl.Text = BuildPathDisplay();
    }

    private static string BuildPathDisplay()
    {
        var dir = VocabularyDatabase.DataDirectory;
        var db = VocabularyDatabase.DatabaseFilePath;
        return $"Thư mục dữ liệu:\r\n{dir}\r\n\r\nFile DB:\r\n{db}";
    }

    private void BrowseDataDirectory()
    {
        using var dlg = new FolderBrowserDialog
        {
            Description = "Chọn thư mục để lưu vocabulary.db",
            UseDescriptionForTitle = true,
            InitialDirectory = Directory.Exists(VocabularyDatabase.DataDirectory) ? VocabularyDatabase.DataDirectory : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
        };
        if (dlg.ShowDialog(FindForm()) != DialogResult.OK) return;

        try
        {
            VocabularyDatabase.SetDataDirectory(dlg.SelectedPath);
            _pathLbl.Text = BuildPathDisplay();
            VocabularyDatabase.EnsureCreated();
            DataDirectoryChanged?.Invoke(this, EventArgs.Empty);
            MessageBox.Show(FindForm(), "Đã đổi nơi lưu dữ liệu. Các tab đã được làm mới theo DB tại thư mục mới.", "Xong", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(FindForm(), ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
