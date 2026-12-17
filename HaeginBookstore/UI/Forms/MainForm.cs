using System.Globalization;
using HaeginBookstore.Models;
using HaeginBookstore.Services;
using HaeginBookstore.UI.Controls;

namespace HaeginBookstore.UI.Forms;

public class MainForm : Form
{
    private readonly ServiceContainer _services;
    private readonly User _currentUser;

    private readonly Panel _contentHost;
    private readonly Label _lblPageTitle;
    private readonly Label _lblPageSubtitle;
    private readonly Label _lblDate;
    private readonly System.Windows.Forms.Timer _clockTimer;
    private readonly Dictionary<string, NavMenuButton> _navButtons = new();

    private DashboardControl? _dashboardControl;
    private SalesControl? _salesControl;
    private BooksControl? _booksControl;
    private CatalogControl? _catalogControl;
    private ImportControl? _importControl;
    private CustomersControl? _customersControl;
    private InvoicesControl? _invoicesControl;
    private ReportsControl? _reportsControl;
    private AdminXmlControl? _adminXmlControl;

    public bool RequestedLogout { get; private set; }

    public MainForm(ServiceContainer services, User currentUser)
    {
        _services = services;
        _currentUser = currentUser;

        Text = "HAEGIN BOOKSTORE - Hệ thống Quản lý Nhà sách (XML)";
        Size = new Size(1380, 840);
        MinimumSize = new Size(1140, 700);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.PageBg;
        Font = Theme.FontBase;

        // ===== SIDEBAR BÊN TRÁI (THANH LỊCH NỀN TRẮNG + VIỀN TÍM NHẠT) =====
        var sidebar = new Panel
        {
            Dock = DockStyle.Left,
            Width = 246,
            BackColor = Theme.SidebarBg
        };
        sidebar.Paint += (s, e) =>
        {
            if (s is Panel p)
            {
                using var pen = new Pen(Theme.SidebarBorder, 1f);
                e.Graphics.DrawLine(pen, p.Width - 1, 0, p.Width - 1, p.Height);
            }
        };

        var logoPanel = new HaeginLogoPanel { Dock = DockStyle.Top };

        var navPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(14, 14, 14, 10),
            AutoScroll = true,
            BackColor = Theme.SidebarBg
        };

        AddNavSectionLabel(navPanel, "VẬN HÀNH");
        AddNavButton(navPanel, "DASHBOARD", "Tổng quan", Theme.Icons.Dashboard,
            "Tổng quan nhà sách", "Thống kê trực quan hoạt động kinh doanh HAEGIN Bookstore");
        AddNavButton(navPanel, "SALES", "Bán hàng (POS)", Theme.Icons.Sales,
            "Bán hàng & Lập hóa đơn", "Tạo hóa đơn nhanh, tự động trừ tồn kho và tích điểm thành viên");
        AddNavButton(navPanel, "INVOICES", "Hóa đơn", Theme.Icons.Invoices,
            "Quản lý Hóa đơn", "Tra cứu, xem chi tiết, in phiếu và xử lý hủy hóa đơn");

        AddNavSectionLabel(navPanel, "KHO & DANH MỤC");
        AddNavButton(navPanel, "BOOKS", "Quản lý Sách", Theme.Icons.Books,
            "Quản lý Kho Sách", "Thêm, sửa, xóa, tìm kiếm đa tiêu chí và xuất dữ liệu Sach.xml");
        AddNavButton(navPanel, "AUTHORS", "Quản lý Tác giả", Theme.Icons.Customers,
            "Quản lý Tác giả", "Thêm, sửa, xóa, tìm kiếm tác giả lưu trữ trong TacGia.xml");
        AddNavButton(navPanel, "CATEGORIES", "Quản lý Thể loại", Theme.Icons.Catalog,
            "Quản lý Thể loại & NXB", "Quản lý danh mục thể loại (TheLoai.xml) và nhà xuất bản (NhaXuatBan.xml)");
        AddNavButton(navPanel, "IMPORT", "Nhập kho", Theme.Icons.Import,
            "Quản lý Nhập kho", "Lập phiếu nhập sách (PhieuNhap.xml) và tự động cộng tồn kho");

        AddNavSectionLabel(navPanel, "KHÁCH HÀNG & HỆ THỐNG");
        AddNavButton(navPanel, "CUSTOMERS", "Khách hàng", Theme.Icons.Customers,
            "Khách hàng thành viên", "Quản lý hạng thẻ, điểm thưởng và lịch sử mua hàng");
        AddNavButton(navPanel, "REPORTS", "Báo cáo & Thống kê", Theme.Icons.Reports,
            "Báo cáo & Thống kê", "Phân tích doanh thu, lợi nhuận bằng LINQ to XML và xuất báo cáo");
        AddNavButton(navPanel, "ADMIN_XML", _currentUser.IsAdmin ? "Tài khoản & XML" : "Công cụ XML", Theme.Icons.AdminXml,
            "Quản trị & Dữ liệu XML", "Quản lý tài khoản, kiểm tra cấu trúc, sao lưu và khôi phục XML");

        // Khối chân Sidebar gọn gàng (Trạng thái kho XML + Đổi MK / Đăng xuất)
        var sideFooter = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 96,
            BackColor = Theme.SidebarBg,
            Padding = new Padding(14, 10, 14, 12)
        };
        sideFooter.Paint += (s, e) =>
        {
            if (s is Panel p)
            {
                using var pen = new Pen(Theme.SidebarBorder, 1f);
                e.Graphics.DrawLine(pen, 16, 0, p.Width - 16, 0);
            }
        };

        var xmlPill = new RoundedCardPanel
        {
            Dock = DockStyle.Top,
            Height = 32,
            CornerRadius = 8,
            FillColor = Theme.BrandSoft,
            BorderColor = Theme.BrandPrimary,
            Padding = new Padding(10, 0, 10, 0)
        };
        var lblXmlTag = new Label
        {
            Text = "●  Kho XML đang hoạt động",
            Font = Theme.FontSmallBold,
            ForeColor = Theme.AccentDark,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter
        };
        xmlPill.Controls.Add(lblXmlTag);

        var footerBtns = new TableLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 36,
            ColumnCount = 2,
            RowCount = 1
        };
        footerBtns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        footerBtns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        var btnChangePw = Theme.CreateOutlineButton("Đổi MK", 100, 34, Theme.Icons.Lock);
        btnChangePw.Dock = DockStyle.Fill;
        btnChangePw.Margin = new Padding(0, 0, 4, 0);
        btnChangePw.Click += (_, _) =>
        {
            using var dlg = new ChangePasswordForm(_services, _currentUser);
            dlg.ShowDialog(this);
        };

        var btnLogout = Theme.CreateButton("Đăng xuất", Theme.Danger, 100, 34, Theme.Icons.Logout);
        btnLogout.Dock = DockStyle.Fill;
        btnLogout.Margin = new Padding(4, 0, 0, 0);
        btnLogout.Click += (_, _) =>
        {
            if (Theme.Confirm("Bạn có muốn đăng xuất khỏi hệ thống HAEGIN?"))
            {
                RequestedLogout = true;
                Close();
            }
        };

        footerBtns.Controls.Add(btnChangePw, 0, 0);
        footerBtns.Controls.Add(btnLogout, 1, 0);

        sideFooter.Controls.Add(footerBtns);
        sideFooter.Controls.Add(xmlPill);

        sidebar.Controls.Add(navPanel);
        sidebar.Controls.Add(logoPanel);
        sidebar.Controls.Add(sideFooter);

        // ===== KHU VỰC PHẢI: HEADER + NỘI DUNG =====
        var rightArea = new Panel { Dock = DockStyle.Fill, BackColor = Theme.PageBg };

        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 74,
            BackColor = Theme.CardBg,
            Padding = new Padding(22, 10, 22, 10)
        };
        header.Paint += (s, e) =>
        {
            if (s is Panel p)
            {
                using var pen = new Pen(Theme.SidebarBorder, 1f);
                e.Graphics.DrawLine(pen, 0, p.Height - 1, p.Width, p.Height - 1);
            }
        };

        // Bên trái Header: Tên màn hình & mô tả
        var titleBox = new Panel { Dock = DockStyle.Left, Width = 520, BackColor = Theme.CardBg };
        _lblPageTitle = new Label
        {
            Text = "Tổng quan nhà sách",
            Font = Theme.FontTitle,
            ForeColor = Theme.AccentDark,
            Location = new Point(0, 4),
            AutoSize = true
        };
        _lblPageSubtitle = new Label
        {
            Text = "Hệ thống Quản lý Nhà sách HAEGIN Bookstore",
            Font = Theme.FontSmall,
            ForeColor = Theme.TextMuted,
            Location = new Point(2, 34),
            AutoSize = true
        };
        titleBox.Controls.AddRange(new Control[] { _lblPageTitle, _lblPageSubtitle });

        // Bên phải Header: Ngày tháng + Thông tin người dùng
        var headerRight = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Theme.CardBg,
            Padding = new Padding(0, 7, 0, 0)
        };

        // Badge ngày tháng
        var dateCard = new RoundedCardPanel
        {
            Size = new Size(215, 40),
            CornerRadius = 10,
            FillColor = Theme.PageBg,
            BorderColor = Theme.CardBorder,
            Padding = new Padding(12, 0, 12, 0),
            Margin = new Padding(0, 0, 12, 0)
        };
        _lblDate = new Label
        {
            Dock = DockStyle.Fill,
            Font = Theme.FontSmallBold,
            ForeColor = Theme.TextSecondary,
            TextAlign = ContentAlignment.MiddleCenter
        };
        dateCard.Controls.Add(_lblDate);

        // Khối thông tin người dùng
        var userCard = new RoundedCardPanel
        {
            Size = new Size(220, 44),
            CornerRadius = 12,
            FillColor = Theme.PrimarySoft,
            BorderColor = Theme.BrandPrimary,
            Padding = new Padding(8, 3, 12, 3),
            Margin = new Padding(0, -2, 0, 0)
        };
        var avatar = new UserAvatarBadge
        {
            Initials = GetInitials(_currentUser.FullName),
            Location = new Point(8, 3),
            Size = new Size(36, 36)
        };
        var lblUserName = new Label
        {
            Text = _currentUser.FullName,
            Font = Theme.FontSmallBold,
            ForeColor = Theme.AccentDark,
            Location = new Point(52, 5),
            Size = new Size(156, 17),
            AutoEllipsis = true
        };
        var lblUserRole = new Label
        {
            Text = $"{_currentUser.RoleDisplay}  •  @{_currentUser.Username}",
            Font = new Font(Theme.FontFamilyName, 7.8f),
            ForeColor = Theme.TextSecondary,
            Location = new Point(52, 22),
            Size = new Size(156, 15),
            AutoEllipsis = true
        };
        userCard.Controls.AddRange(new Control[] { avatar, lblUserName, lblUserRole });

        headerRight.Controls.Add(dateCard);
        headerRight.Controls.Add(userCard);

        header.Controls.Add(headerRight);
        header.Controls.Add(titleBox);

        _contentHost = new Panel { Dock = DockStyle.Fill, BackColor = Theme.PageBg };

        rightArea.Controls.Add(_contentHost);
        rightArea.Controls.Add(header);

        Controls.Add(rightArea);
        Controls.Add(sidebar);

        UpdateClock();
        _clockTimer = new System.Windows.Forms.Timer { Interval = 30_000 };
        _clockTimer.Tick += (_, _) => UpdateClock();
        _clockTimer.Start();
        FormClosed += (_, _) => _clockTimer.Dispose();

        NavigateTo("DASHBOARD");
    }

    private void UpdateClock()
    {
        var vi = new CultureInfo("vi-VN");
        string dayName = vi.DateTimeFormat.GetDayName(DateTime.Now.DayOfWeek);
        dayName = char.ToUpper(dayName[0], vi) + dayName[1..];
        _lblDate.Text = $"{dayName}, {DateTime.Now:dd/MM/yyyy  HH:mm}";
    }

    private static string GetInitials(string fullName)
    {
        var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return "HB";
        if (parts.Length == 1) return parts[0][..Math.Min(2, parts[0].Length)].ToUpperInvariant();
        return $"{parts[0][0]}{parts[^1][0]}".ToUpperInvariant();
    }

    private static void AddNavSectionLabel(FlowLayoutPanel container, string text)
    {
        var lbl = new Label
        {
            Text = text,
            Font = new Font(Theme.FontFamilyName, 7.5f, FontStyle.Bold),
            ForeColor = Theme.TextMuted,
            AutoSize = true,
            Margin = new Padding(10, 12, 0, 4)
        };
        container.Controls.Add(lbl);
    }

    private void AddNavButton(FlowLayoutPanel container, string key, string text, string iconGlyph, string pageTitle, string pageSubtitle)
    {
        var btn = new NavMenuButton
        {
            Text = text,
            IconGlyph = iconGlyph,
            Tag = (key, pageTitle, pageSubtitle)
        };
        btn.Click += (_, _) => NavigateTo(key);

        _navButtons[key] = btn;
        container.Controls.Add(btn);
    }

    public void NavigateTo(string key)
    {
        foreach (var kv in _navButtons)
        {
            bool active = kv.Key == key;
            kv.Value.IsActive = active;

            if (active && kv.Value.Tag is ValueTuple<string, string, string> meta)
            {
                _lblPageTitle.Text = meta.Item2;
                _lblPageSubtitle.Text = meta.Item3;
            }
        }

        UserControl target = key switch
        {
            "DASHBOARD" => GetOrInit(ref _dashboardControl, () => new DashboardControl(_services, NavigateTo), c => c.LoadData()),
            "SALES" => GetSalesScreen(),
            "BOOKS" => GetBooksScreen(),
            "AUTHORS" => GetCatalogScreen(0),
            "CATEGORIES" or "CATALOG" => GetCatalogScreen(1),
            "IMPORT" => GetImportScreen(),
            "CUSTOMERS" => GetCustomersScreen(),
            "INVOICES" => GetInvoicesScreen(),
            "REPORTS" => GetOrInit(ref _reportsControl, () => new ReportsControl(_services), c => c.LoadReport()),
            "ADMIN_XML" => GetAdminXmlScreen(),
            _ => GetOrInit(ref _dashboardControl, () => new DashboardControl(_services, NavigateTo), c => c.LoadData())
        };

        _contentHost.SuspendLayout();
        _contentHost.Controls.Clear();
        target.Dock = DockStyle.Fill;
        _contentHost.Controls.Add(target);
        _contentHost.ResumeLayout();
    }

    private SalesControl GetSalesScreen()
    {
        if (_salesControl == null)
        {
            _salesControl = new SalesControl(_services, _currentUser);
            _salesControl.InvoiceCompleted += () =>
            {
                _dashboardControl?.LoadData();
                _booksControl?.ReloadAll();
                _invoicesControl?.LoadInvoices();
                _customersControl?.ReloadAll();
                _reportsControl?.LoadReport();
            };
        }
        else
        {
            _salesControl.ReloadAll();
        }
        return _salesControl;
    }

    private CatalogControl GetCatalogScreen(int tabIndex)
    {
        if (_catalogControl == null)
        {
            _catalogControl = new CatalogControl(_services);
            _catalogControl.CatalogChanged += () =>
            {
                _booksControl?.ReloadAll();
                _salesControl?.ReloadAll();
                _importControl?.ReloadAll();
            };
        }
        else
        {
            _catalogControl.ReloadAll();
        }
        _catalogControl.SelectTab(tabIndex);
        return _catalogControl;
    }

    private CustomersControl GetCustomersScreen()
    {
        if (_customersControl == null)
        {
            _customersControl = new CustomersControl(_services);
            _customersControl.CustomerChanged += () => _salesControl?.ReloadAll();
        }
        else
        {
            _customersControl.ReloadAll();
        }
        return _customersControl;
    }

    private InvoicesControl GetInvoicesScreen()
    {
        if (_invoicesControl == null)
        {
            _invoicesControl = new InvoicesControl(_services, _currentUser);
            _invoicesControl.InvoiceChanged += () =>
            {
                _dashboardControl?.LoadData();
                _booksControl?.ReloadAll();
                _customersControl?.ReloadAll();
                _reportsControl?.LoadReport();
            };
        }
        else
        {
            _invoicesControl.LoadInvoices();
        }
        return _invoicesControl;
    }

    private ImportControl GetImportScreen()
    {
        if (_importControl == null)
        {
            _importControl = new ImportControl(_services, _currentUser);
            _importControl.ImportCompleted += () =>
            {
                _dashboardControl?.LoadData();
                _booksControl?.ReloadAll();
                _reportsControl?.LoadReport();
            };
        }
        else
        {
            _importControl.ReloadAll();
        }
        return _importControl;
    }

    private BooksControl GetBooksScreen()
    {
        if (_booksControl == null)
        {
            _booksControl = new BooksControl(_services);
            _booksControl.BooksChanged += () =>
            {
                _dashboardControl?.LoadData();
                _salesControl?.ReloadAll();
                _importControl?.ReloadAll();
                _reportsControl?.LoadReport();
            };
        }
        else
        {
            _booksControl.ReloadAll();
        }
        return _booksControl;
    }

    private AdminXmlControl GetAdminXmlScreen()
    {
        if (_adminXmlControl == null)
        {
            _adminXmlControl = new AdminXmlControl(_services, _currentUser);
            _adminXmlControl.DataRestored += () =>
            {
                _dashboardControl?.LoadData();
                _booksControl?.ReloadAll();
                _catalogControl?.ReloadAll();
                _customersControl?.ReloadAll();
                _salesControl?.ReloadAll();
                _invoicesControl?.LoadInvoices();
                _importControl?.ReloadAll();
                _reportsControl?.LoadReport();
            };
        }
        else
        {
            _adminXmlControl.ReloadAll();
        }
        return _adminXmlControl;
    }

    private static T GetOrInit<T>(ref T? field, Func<T> factory, Action<T> refresh) where T : UserControl
    {
        if (field == null) field = factory();
        else refresh(field);
        return field;
    }
}
