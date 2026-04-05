namespace LearnEnglish.UI.Tabs;

public sealed class HelpGuideControl : UserControl
{
    private ComboBox _cbHelpTopic = null!;
    private RichTextBox _rtbHelp = null!;

    public HelpGuideControl()
    {
        BackColor = AppColors.Bg;
        Padding = new Padding(12);
        DoubleBuffered = true;
        var lay = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        lay.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 248f));
        lay.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

        var left = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(0, 4, 12, 0) };
        left.RowStyles.Add(new RowStyle(SizeType.Absolute, 26f));
        left.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));
        left.Controls.Add(new Label { Text = "Chọn mục hướng dẫn:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.BottomLeft }, 0, 0);
        _cbHelpTopic = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList,
            IntegralHeight = false
        };
        _cbHelpTopic.Items.AddRange(new object[]
        {
            "Tất cả hướng dẫn",
            "Quản lý từ vựng",
            "Kiểm tra trắc nghiệm",
            "Tự luận (gõ nghĩa)",
            "Học 1 — Thẻ (Quizlet)",
            "Học 2 — Ghép cặp nhanh",
            "Cài đặt & dữ liệu"
        });
        _cbHelpTopic.SelectedIndex = 0;
        _cbHelpTopic.SelectedIndexChanged += (_, _) => RefreshHelpContent();
        left.Controls.Add(_cbHelpTopic, 0, 1);

        _rtbHelp = new RichTextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 10f),
            DetectUrls = true,
            Padding = new Padding(12),
            TabStop = true
        };
        lay.Controls.Add(left, 0, 0);
        lay.Controls.Add(_rtbHelp, 1, 0);
        Controls.Add(lay);
        Enter += (_, _) => RefreshHelpContent();
        RefreshHelpContent();
    }

    private void RefreshHelpContent()
    {
        var sep = "\r\n\r\n────────────────────\r\n\r\n";
        var all = string.Join(sep, HelpTexts.AllSections);
        var text = _cbHelpTopic.SelectedIndex switch
        {
            0 => all,
            1 => HelpTexts.Manage,
            2 => HelpTexts.McQuiz,
            3 => HelpTexts.Essay,
            4 => HelpTexts.Flip,
            5 => HelpTexts.Match,
            6 => HelpTexts.Settings,
            _ => all
        };
        _rtbHelp.Text = text;
        _rtbHelp.Select(0, 0);
    }

    private static class HelpTexts
    {
        public static string Manage =>
            "QUẢN LÝ TỪ VỰNG\r\n\r\n" +
            "• Trái: danh sách từ đã lưu. Làm mới, Sửa (từ + phần), Xóa.\r\n" +
            "• Phải (có thể cuộn dọc): nạp từ mới.\r\n" +
            "  – Tên phần mới + Thêm phần: tạo chủ đề (Body Parts, Restaurant…).\r\n" +
            "  – Tick các phần để gán cho đợt nạp; click một dòng để Sửa tên / Xóa phần (xóa phần không xóa từ — từ sẽ «Chưa phân loại»).\r\n" +
            "  – Import Excel: sheet 1, dòng 1 tiêu đề; cột A từ, B loại, C nghĩa 1, D nghĩa 2. Dữ liệu vào danh sách chờ, chỉ khi bấm Đồng ý nạp mới vào CSDL.\r\n" +
            "  – Nhập tay: Từ, Loại (dropdown), Nghĩa 1/2 → Thêm vào danh sách chờ. Tick cột Chọn để Xóa hàng đã chọn.\r\n" +
            "• Đồng ý nạp: cần tick ít nhất một phần. Bỏ nạp: hủy danh sách chờ (không lưu DB).";

        public static string McQuiz =>
            "KIỂM TRA TRẮC NGHIỆM\r\n\r\n" +
            "• Chọn số câu (hoặc 25 / 35 / 50). Tick phần hoặc để trống = lấy từ mọi phần.\r\n" +
            "• Bắt đầu: mỗi câu có 1 từ và 4 nghĩa; chọn đáp án rồi dùng Câu trước / Câu sau.\r\n" +
            "• Nộp bài: xem điểm; Câu trước/sau + Xem lại để đọc chi tiết; Làm lại = cùng bộ câu; Kết thúc = thoát màn kiểm tra.";

        public static string Essay =>
            "TỰ LUẬN (GÕ NGHĨA)\r\n\r\n" +
            "• Chọn số từ và phần (hoặc tất cả). Mỗi trang 5 từ: gõ nghĩa tiếng Việt.\r\n" +
            "• Kiểm tra trang: hiện nghĩa trong hệ thống bên cạnh (không chấm đúng/sai).\r\n" +
            "• Trang trước/sau, Xem tổng kết (bảng so sánh), Kết thúc / đóng tổng kết.";

        public static string Flip =>
            "HỌC 1 — THẺ (QUIZLET)\r\n\r\n" +
            "• Chọn phần hoặc để trống = tất cả. Bắt đầu / trộn lại.\r\n" +
            "• Xem từ + loại; bấm Hiện/Ẩn nghĩa tiếng Việt. Trước / Sau để chuyển thẻ.";

        public static string Match =>
            "HỌC 2 — GHÉP CẶP NHANH\r\n\r\n" +
            "• Cần ít nhất 5 từ trong phạm vi. Vòng mới: 5 cặp ngẫu nhiên.\r\n" +
            "• Bấm một nút tiếng Anh, rồi bấm nghĩa tương ứng. Đúng thì cặp khóa lại (xanh).";

        public static string Settings =>
            "CÀI ĐẶT & DỮ LIỆU\r\n\r\n" +
            "• Đường dẫn file SQLite (không cần cài MySQL). Gỡ app thường không xóa file trong AppData.\r\n" +
            "• Reset database: xóa hết từ và phần — có hộp thoại xác nhận.";

        public static string[] AllSections => [Manage, McQuiz, Essay, Flip, Match, Settings];
    }
}
