using System.Drawing.Drawing2D;
using HaeginBookstore.Models;
using HaeginBookstore.Services;

namespace HaeginBookstore.UI.Forms;

public class LoginForm : Form
{
    private readonly ServiceContainer _services;
    private readonly TextBox _txtUsername;
    private readonly TextBox _txtPassword;
    private readonly CheckBox _chkShowPass;

    public User? AuthenticatedUser { get; private set; }

    public LoginForm(ServiceContainer services)
    {
        _services = services;

        Text = "Đăng nhập - HAEGIN BOOKSTORE";
        Size = new Size(800, 490);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.CardBg;
        Font = Theme.FontBase;

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));

        // Cột trái: Nền gradient tím đậm -> tím nhấn kết hợp ánh sáng pastel #FFCCFF
        var brandPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(32) };
        brandPanel.Paint += (s, e) =>
        {
            if (s is not Panel p) return;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using var grad = new LinearGradientBrush(p.ClientRectangle, Theme.AccentDark, Theme.Accent, 135f);
            g.FillRectangle(grad, p.ClientRectangle);

            // Vòng tròn trang trí pastel #FFCCFF mềm mại, tối giản
            using var glow1 = new SolidBrush(Color.FromArgb(45, Theme.BrandPrimary));
            using var glow2 = new SolidBrush(Color.FromArgb(28, Theme.BrandPrimary));
            g.FillEllipse(glow1, -55, -45, 220, 220);
            g.FillEllipse(glow2, p.Width - 150, p.Height - 160, 240, 240);

            // Biểu tượng sách mở thanh lịch
            var iconBox = new RectangleF(32, 54, 52, 52);
            using (var iconPath = Theme.CreateRoundedPath(iconBox, 14))
            using (var iconBg = new SolidBrush(Color.FromArgb(55, Theme.BrandPrimary)))
            {
                g.FillPath(iconBg, iconPath);
            }
            using (var pen = new Pen(Color.White, 2.3f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                float cx = iconBox.X + iconBox.Width / 2f;
                float topY = iconBox.Y + 16;
                float botY = iconBox.Y + 36;
                g.DrawBezier(pen, cx, topY + 2, cx - 6, topY - 1, cx - 11, topY, cx - 14, topY + 2);
                g.DrawLine(pen, cx - 14, topY + 2, cx - 14, botY - 1);
                g.DrawBezier(pen, cx - 14, botY - 1, cx - 9, botY - 3, cx - 4, botY - 2, cx, botY + 1);
                g.DrawBezier(pen, cx, topY + 2, cx + 6, topY - 1, cx + 11, topY, cx + 14, topY + 2);
                g.DrawLine(pen, cx + 14, topY + 2, cx + 14, botY - 1);
                g.DrawBezier(pen, cx + 14, botY - 1, cx + 9, botY - 3, cx + 4, botY - 2, cx, botY + 1);
                g.DrawLine(pen, cx, topY + 2, cx, botY + 1);
            }
        };

        var lblBrand = new Label
        {
            Text = "HAEGIN",
            Font = new Font(Theme.FontFamilyName, 26f, FontStyle.Bold),
            ForeColor = Color.White,
            BackColor = Color.Transparent,
            Location = new Point(30, 122),
            AutoSize = true
        };

        var lblSub = new Label
        {
            Text = "BOOKSTORE MANAGEMENT",
            Font = new Font(Theme.FontFamilyName, 9.5f, FontStyle.Bold),
            ForeColor = Theme.BrandPrimary,
            BackColor = Color.Transparent,
            Location = new Point(32, 172),
            AutoSize = true
        };

        var lblDesc = new Label
        {
            Text = "Không gian quản lý nhà sách tinh tế & hiện đại.\n\n• Lưu trữ bền vững hoàn toàn bằng XML\n• Truy vấn thông minh với LINQ to XML\n• Quản lý kho sách, bán hàng, nhập kho\n• Thống kê doanh thu & sao lưu tự động",
            Font = Theme.FontBase,
            ForeColor = Color.FromArgb(245, 240, 255),
            BackColor = Color.Transparent,
            Location = new Point(32, 214),
            Size = new Size(288, 175)
        };

        var lblFooter = new Label
        {
            Text = "Đồ án Công nghệ XML  •  C# Windows Forms",
            Font = Theme.FontSmall,
            ForeColor = Theme.BrandPrimary,
            BackColor = Color.Transparent,
            Dock = DockStyle.Bottom,
            Height = 24
        };

        brandPanel.Controls.AddRange(new Control[] { lblBrand, lblSub, lblDesc, lblFooter });

        // Cột phải: Form đăng nhập nền trắng thanh lịch
        var formPanel = new Panel { Dock = DockStyle.Fill, BackColor = Theme.CardBg, Padding = new Padding(44, 42, 44, 24) };

        var lblWelcome = new Label
        {
            Text = "Chào mừng trở lại",
            Font = new Font(Theme.FontFamilyName, 18f, FontStyle.Bold),
            ForeColor = Theme.AccentDark,
            Location = new Point(44, 44),
            AutoSize = true
        };

        var lblHint = new Label
        {
            Text = "Đăng nhập để truy cập hệ thống quản lý HAEGIN Bookstore",
            Font = Theme.FontSmall,
            ForeColor = Theme.TextMuted,
            Location = new Point(46, 82),
            AutoSize = true
        };

        var lblUser = Theme.CreateFieldLabel("Tên đăng nhập");
        lblUser.Location = new Point(46, 128);
        _txtUsername = Theme.CreateTextBox("VD: admin hoặc nv01", 336);
        _txtUsername.Location = new Point(46, 152);
        _txtUsername.Text = "admin";

        var lblPass = Theme.CreateFieldLabel("Mật khẩu");
        lblPass.Location = new Point(46, 198);
        _txtPassword = Theme.CreateTextBox("Nhập mật khẩu", 336);
        _txtPassword.Location = new Point(46, 222);
        _txtPassword.UseSystemPasswordChar = true;
        _txtPassword.Text = "admin123";

        _chkShowPass = new CheckBox
        {
            Text = "Hiển thị mật khẩu",
            Font = Theme.FontSmall,
            ForeColor = Theme.TextSecondary,
            Location = new Point(46, 260),
            AutoSize = true
        };
        _chkShowPass.CheckedChanged += (_, _) => _txtPassword.UseSystemPasswordChar = !_chkShowPass.Checked;

        var btnLogin = Theme.CreateButton("ĐĂNG NHẬP HỆ THỐNG", Theme.Accent, 336, 44, Theme.Icons.Check);
        btnLogin.Location = new Point(46, 298);
        btnLogin.Click += (_, _) => AttemptLogin();

        var demoCard = new RoundedCardPanel
        {
            Location = new Point(46, 360),
            Size = new Size(336, 68),
            CornerRadius = 10,
            FillColor = Theme.PageBg,
            BorderColor = Theme.CardBorder,
            Padding = new Padding(12, 8, 12, 8)
        };
        var lblDemo = new Label
        {
            Text = "Tài khoản dùng thử:\n• Quản trị viên: admin / admin123\n• Nhân viên bán hàng: nv01 / 123456",
            Font = Theme.FontSmall,
            ForeColor = Theme.TextSecondary,
            Dock = DockStyle.Fill
        };
        demoCard.Controls.Add(lblDemo);

        formPanel.Controls.AddRange(new Control[]
        {
            lblWelcome, lblHint, lblUser, _txtUsername, lblPass, _txtPassword, _chkShowPass, btnLogin, demoCard
        });

        layout.Controls.Add(brandPanel, 0, 0);
        layout.Controls.Add(formPanel, 1, 0);
        Controls.Add(layout);

        AcceptButton = btnLogin;
    }

    private void AttemptLogin()
    {
        try
        {
            var user = _services.Users.Authenticate(_txtUsername.Text.Trim(), _txtPassword.Text);
            if (user == null)
            {
                Theme.ShowWarning("Tên đăng nhập hoặc mật khẩu không chính xác.");
                _txtPassword.SelectAll();
                _txtPassword.Focus();
                return;
            }

            AuthenticatedUser = user;
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            Theme.ShowError(ex.Message);
        }
    }
}
