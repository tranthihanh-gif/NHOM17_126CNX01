using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace HaeginBookstore.UI;

public static class Theme
{
    // ===== BẢNG MÀU CHÍNH THỨC HAEGIN BOOKSTORE =====
    public static readonly Color BrandPrimary = ColorTranslator.FromHtml("#FFCCFF");   // Màu chủ đạo Pastel Orchid
    public static readonly Color PageBg = ColorTranslator.FromHtml("#F8F7FB");         // Màu nền Lavender sáng
    public static readonly Color CardBg = ColorTranslator.FromHtml("#FFFFFF");         // Màu trắng tinh khiết
    public static readonly Color Accent = ColorTranslator.FromHtml("#8B5CF6");         // Màu tím nhấn
    public static readonly Color AccentDark = ColorTranslator.FromHtml("#6D28D9");     // Màu tím đậm
    public static readonly Color Success = ColorTranslator.FromHtml("#22C55E");        // Màu xanh thành công
    public static readonly Color Danger = ColorTranslator.FromHtml("#EF4444");         // Màu đỏ cảnh báo

    // ===== MÀU BỔ TRỢ HÀI HÒA (TỐI GIẢN, THANH LỊCH) =====
    public static readonly Color Primary = Accent;
    public static readonly Color PrimaryDark = AccentDark;
    public static readonly Color PrimarySoft = ColorTranslator.FromHtml("#F5F0FF");    // Tím rất nhạt cho active/selection
    public static readonly Color BrandSoft = ColorTranslator.FromHtml("#FFF0FF");      // Hồng tím siêu nhẹ
    public static readonly Color Warning = ColorTranslator.FromHtml("#F59E0B");        // Hổ phách nhẹ cho cảnh báo tồn thấp
    public static readonly Color Info = Accent;
    public static readonly Color Secondary = ColorTranslator.FromHtml("#64748B");

    public static readonly Color SidebarBg = CardBg;
    public static readonly Color SidebarHover = ColorTranslator.FromHtml("#F7F3FF");
    public static readonly Color SidebarActiveBg = ColorTranslator.FromHtml("#F3EAFF");
    public static readonly Color SidebarBorder = ColorTranslator.FromHtml("#ECE7F6");
    public static readonly Color SidebarText = ColorTranslator.FromHtml("#475569");
    public static readonly Color SidebarMuted = ColorTranslator.FromHtml("#94A3B8");

    public static readonly Color CardBorder = ColorTranslator.FromHtml("#EAE4F5");
    public static readonly Color InputBorder = ColorTranslator.FromHtml("#DCD5EB");
    public static readonly Color GridHeaderBg = ColorTranslator.FromHtml("#F5F1FC");
    public static readonly Color GridAltRow = ColorTranslator.FromHtml("#FCFBFE");
    public static readonly Color GridSelectBg = ColorTranslator.FromHtml("#EFE7FF");

    public static readonly Color TextPrimary = ColorTranslator.FromHtml("#1E1B2E");
    public static readonly Color TextSecondary = ColorTranslator.FromHtml("#5B5470");
    public static readonly Color TextMuted = ColorTranslator.FromHtml("#8B84A0");

    // ===== FONT CHỮ (ƯU TIÊN INTER -> SEGOE UI) =====
    public static readonly string FontFamilyName = ResolvePreferredFont();
    public static readonly string IconFontName = ResolveIconFont();

    public static readonly Font FontBase = new(FontFamilyName, 9.5f, FontStyle.Regular);
    public static readonly Font FontBold = new(FontFamilyName, 9.5f, FontStyle.Bold);
    public static readonly Font FontSmall = new(FontFamilyName, 8.5f, FontStyle.Regular);
    public static readonly Font FontSmallBold = new(FontFamilyName, 8.5f, FontStyle.Bold);
    public static readonly Font FontSection = new(FontFamilyName, 11.2f, FontStyle.Bold);
    public static readonly Font FontTitle = new(FontFamilyName, 15f, FontStyle.Bold);
    public static readonly Font FontKpi = new(FontFamilyName, 16.5f, FontStyle.Bold);

    private static string ResolvePreferredFont()
    {
        using var fonts = new InstalledFontCollection();
        if (fonts.Families.Any(f => string.Equals(f.Name, "Inter", StringComparison.OrdinalIgnoreCase)))
            return "Inter";
        return "Segoe UI";
    }

    private static string ResolveIconFont()
    {
        using var fonts = new InstalledFontCollection();
        if (fonts.Families.Any(f => string.Equals(f.Name, "Segoe Fluent Icons", StringComparison.OrdinalIgnoreCase)))
            return "Segoe Fluent Icons";
        if (fonts.Families.Any(f => string.Equals(f.Name, "Segoe MDL2 Assets", StringComparison.OrdinalIgnoreCase)))
            return "Segoe MDL2 Assets";
        return "Segoe UI Symbol";
    }

    // Icon glyph chuẩn Segoe MDL2 / Fluent Icons (monochrome, sắc nét trên mọi Windows 10/11)
    public static class Icons
    {
        public const string Dashboard = "\uE80F";  // Home
        public const string Sales = "\uE7BF";      // ShoppingCart
        public const string Books = "\uE736";      // Library / Books
        public const string Catalog = "\uE8EC";    // Tag / Categories
        public const string Import = "\uE7B8";     // Package / Import
        public const string Customers = "\uE716";  // People
        public const string Invoices = "\uE8A5";   // Document
        public const string Reports = "\uE9D9";    // BarChart
        public const string AdminXml = "\uE943";   // Code / Settings
        public const string Add = "\uE710";        // Plus
        public const string Edit = "\uE70F";       // Edit
        public const string Delete = "\uE74D";     // Trash
        public const string Search = "\uE721";     // Search
        public const string Refresh = "\uE72C";    // Refresh
        public const string Print = "\uE749";      // Print
        public const string Export = "\uEDE1";     // Export / Download
        public const string Backup = "\uE74E";     // Save
        public const string Restore = "\uE81C";    // History / Restore
        public const string Check = "\uE73E";      // Checkmark
        public const string Lock = "\uE72E";       // Key / Lock
        public const string Logout = "\uF3B1";     // SignOut
        public const string Calendar = "\uE787";   // Calendar
    }

    public static Panel CreateCardPanel(Padding? padding = null)
        => new RoundedCardPanel { Padding = padding ?? new Padding(16) };

    public static Button CreateButton(string text, Color backColor, int width = 120, int height = 36, string? iconGlyph = null)
        => new RoundedButton
        {
            Text = text,
            BackColor = backColor,
            ForeColor = Color.White,
            Size = new Size(width, height),
            IconGlyph = iconGlyph ?? InferIconGlyph(text),
            IsOutline = false
        };

    public static Button CreateOutlineButton(string text, int width = 110, int height = 36, string? iconGlyph = null)
        => new RoundedButton
        {
            Text = text,
            BackColor = CardBg,
            ForeColor = TextPrimary,
            Size = new Size(width, height),
            IconGlyph = iconGlyph ?? InferIconGlyph(text),
            IsOutline = true
        };

    private static string InferIconGlyph(string text)
    {
        string t = text.ToLowerInvariant();
        if (t.Contains("thêm") || t.Contains("bán hàng") || t.Contains("nhập kho") || t.StartsWith("+")) return Icons.Add;
        if (t.Contains("cập nhật") || t.Contains("sửa")) return Icons.Edit;
        if (t.Contains("xóa") || t.Contains("hủy")) return Icons.Delete;
        if (t.Contains("tìm") || t.Contains("lọc") || t.Contains("thống kê")) return Icons.Search;
        if (t.Contains("làm mới") || t.Contains("tải lại")) return Icons.Refresh;
        if (t.Contains("in")) return Icons.Print;
        if (t.Contains("xuất") || t.Contains("lưu phiếu")) return Icons.Export;
        if (t.Contains("sao lưu")) return Icons.Backup;
        if (t.Contains("khôi phục")) return Icons.Restore;
        if (t.Contains("kiểm tra")) return Icons.Check;
        if (t.Contains("đặt lại") || t.Contains("mật khẩu")) return Icons.Lock;
        if (t.Contains("thanh toán") || t.Contains("lưu")) return Icons.Check;
        return string.Empty;
    }

    public static Label CreateFieldLabel(string text) => new()
    {
        Text = text,
        Font = FontSmallBold,
        ForeColor = TextSecondary,
        AutoSize = true,
        Margin = new Padding(0, 5, 0, 3)
    };

    public static Label CreateSectionHeader(string text) => new()
    {
        Text = text,
        Font = FontSection,
        ForeColor = AccentDark,
        AutoSize = true
    };

    public static TextBox CreateTextBox(string placeholder = "", int width = 200) => new()
    {
        Font = FontBase,
        Width = width,
        BackColor = Color.White,
        ForeColor = TextPrimary,
        BorderStyle = BorderStyle.FixedSingle,
        PlaceholderText = placeholder
    };

    public static ComboBox CreateComboBox(int width = 180) => new()
    {
        Font = FontBase,
        Width = width,
        BackColor = Color.White,
        ForeColor = TextPrimary,
        DropDownStyle = ComboBoxStyle.DropDownList,
        FlatStyle = FlatStyle.Flat
    };

    public static void StyleDataGridView(DataGridView dgv)
    {
        dgv.BackgroundColor = CardBg;
        dgv.BorderStyle = BorderStyle.None;
        dgv.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        dgv.GridColor = ColorTranslator.FromHtml("#EFEAF8");
        dgv.EnableHeadersVisualStyles = false;
        dgv.RowHeadersVisible = false;
        dgv.AllowUserToAddRows = false;
        dgv.AllowUserToDeleteRows = false;
        dgv.AllowUserToResizeRows = false;
        dgv.ReadOnly = true;
        dgv.MultiSelect = false;
        dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

        dgv.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        dgv.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        dgv.ColumnHeadersHeight = 40;
        dgv.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = GridHeaderBg,
            ForeColor = AccentDark,
            Font = FontSmallBold,
            Alignment = DataGridViewContentAlignment.MiddleLeft,
            Padding = new Padding(10, 0, 10, 0),
            SelectionBackColor = GridHeaderBg,
            SelectionForeColor = AccentDark
        };

        dgv.RowTemplate.Height = 36;
        dgv.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = CardBg,
            ForeColor = TextPrimary,
            Font = FontBase,
            SelectionBackColor = GridSelectBg,
            SelectionForeColor = AccentDark,
            Padding = new Padding(10, 0, 10, 0)
        };

        dgv.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = GridAltRow,
            ForeColor = TextPrimary,
            SelectionBackColor = GridSelectBg,
            SelectionForeColor = AccentDark
        };

        typeof(DataGridView)
            .GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            ?.SetValue(dgv, true);
    }

    public static void ShowInfo(string message, string title = "Thông báo - HAEGIN")
        => MessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Information);

    public static void ShowWarning(string message, string title = "Cảnh báo - HAEGIN")
        => MessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Warning);

    public static void ShowError(string message, string title = "Lỗi - HAEGIN")
        => MessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Error);

    public static bool Confirm(string message, string title = "Xác nhận - HAEGIN")
        => MessageBox.Show(message, title, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

    public static GraphicsPath CreateRoundedPath(RectangleF rect, float radius)
    {
        var path = new GraphicsPath();
        float d = Math.Min(radius * 2f, Math.Min(rect.Width, rect.Height));
        if (d <= 0.5f)
        {
            path.AddRectangle(rect);
            return path;
        }
        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static Color Blend(Color baseColor, Color blendWith, double amount)
    {
        int r = (int)Math.Round(baseColor.R + (blendWith.R - baseColor.R) * amount);
        int g = (int)Math.Round(baseColor.G + (blendWith.G - baseColor.G) * amount);
        int b = (int)Math.Round(baseColor.B + (blendWith.B - baseColor.B) * amount);
        return Color.FromArgb(Math.Clamp(r, 0, 255), Math.Clamp(g, 0, 255), Math.Clamp(b, 0, 255));
    }
}
