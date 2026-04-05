using LearnEnglish.Data;

namespace LearnEnglish.UI.Tabs;

public sealed class SettingsControl : UserControl
{
    public event EventHandler? DatabaseReset;

    public SettingsControl()
    {
        BackColor = AppColors.Bg;
        Padding = new Padding(16);
        DoubleBuffered = true;
        var t = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1 };
        t.Controls.Add(new Label { Text = "Cơ sở dữ liệu SQLite (không cần cài MySQL):", AutoSize = true, Font = new Font(Font, FontStyle.Bold), Padding = new Padding(0, 0, 0, 8) }, 0, 0);
        var pathLbl = new TextBox { ReadOnly = true, Dock = DockStyle.Top, Height = 60, Multiline = true, BackColor = Color.White, Text = VocabularyDatabase.DatabaseFilePath };
        t.Controls.Add(pathLbl, 0, 1);
        t.Controls.Add(new Label
        {
            AutoSize = true,
            Padding = new Padding(0, 12, 0, 8),
            Text = "Gỡ cài đặt app: file DB thường vẫn nằm trong thư mục AppData của Windows (Local) trừ khi bạn xóa tay. Reset bên dưới xóa toàn bộ từ trong DB."
        }, 0, 2);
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
        t.Controls.Add(btn, 0, 3);
        Controls.Add(t);
    }
}
