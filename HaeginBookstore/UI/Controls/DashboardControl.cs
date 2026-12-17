using HaeginBookstore.Services;
using HaeginBookstore.Utils;

namespace HaeginBookstore.UI.Controls;

public class DashboardControl : UserControl
{
    private readonly ServiceContainer _services;
    private readonly Action<string> _navigate;

    private readonly StatCard _cardTodayRevenue;
    private readonly StatCard _cardMonthRevenue;
    private readonly StatCard _cardInventory;
    private readonly StatCard _cardAlerts;
    private readonly RevenueChartControl _chart;
    private readonly DataGridView _dgvTopBooks;
    private readonly DataGridView _dgvLowStock;

    public DashboardControl(ServiceContainer services, Action<string> navigate)
    {
        _services = services;
        _navigate = navigate;

        Dock = DockStyle.Fill;
        BackColor = Theme.PageBg;
        Padding = new Padding(16);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 128));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // Hàng 1: 4 thẻ KPI
        var kpiRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 1,
            Margin = new Padding(0, 0, 0, 10)
        };
        for (int i = 0; i < 4; i++) kpiRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));

        _cardTodayRevenue = new StatCard("Doanh thu hôm nay", Theme.Accent, Theme.Icons.Sales) { Dock = DockStyle.Fill };
        _cardMonthRevenue = new StatCard("Doanh thu tháng này", Theme.Success, Theme.Icons.Reports) { Dock = DockStyle.Fill };
        _cardInventory = new StatCard("Kho sách hiện có", Theme.AccentDark, Theme.Icons.Books) { Dock = DockStyle.Fill };
        _cardAlerts = new StatCard("Cảnh báo tồn kho", Theme.Danger, Theme.Icons.Import) { Dock = DockStyle.Fill };

        kpiRow.Controls.Add(_cardTodayRevenue, 0, 0);
        kpiRow.Controls.Add(_cardMonthRevenue, 1, 0);
        kpiRow.Controls.Add(_cardInventory, 2, 0);
        kpiRow.Controls.Add(_cardAlerts, 3, 0);

        // Hàng 2: Biểu đồ trái + 2 bảng phải
        var contentRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        contentRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56));
        contentRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44));

        // Card biểu đồ bên trái
        var chartCard = Theme.CreateCardPanel(new Padding(16));
        chartCard.Dock = DockStyle.Fill;
        chartCard.Margin = new Padding(6);

        var chartHeader = new Panel { Dock = DockStyle.Top, Height = 40 };
        var lblChartTitle = Theme.CreateSectionHeader("Biểu đồ doanh thu 7 ngày gần nhất");
        lblChartTitle.Location = new Point(0, 6);

        var btnRefresh = Theme.CreateOutlineButton("Làm mới", 112, 34, Theme.Icons.Refresh);
        btnRefresh.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnRefresh.Location = new Point(chartHeader.Width - 114, 2);
        btnRefresh.Click += (_, _) => LoadData();

        chartHeader.Controls.Add(lblChartTitle);
        chartHeader.Controls.Add(btnRefresh);

        var quickBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 48,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0, 8, 0, 0)
        };

        var btnQuickSale = Theme.CreateButton("Bán hàng ngay", Theme.Accent, 152, 36, Theme.Icons.Sales);
        btnQuickSale.Click += (_, _) => _navigate("SALES");
        var btnQuickImport = Theme.CreateButton("Nhập kho sách", Theme.Success, 152, 36, Theme.Icons.Import);
        btnQuickImport.Click += (_, _) => _navigate("IMPORT");
        var btnQuickBooks = Theme.CreateOutlineButton("Quản lý kho sách", 160, 36, Theme.Icons.Books);
        btnQuickBooks.Click += (_, _) => _navigate("BOOKS");

        quickBar.Controls.AddRange(new Control[] { btnQuickSale, btnQuickImport, btnQuickBooks });

        _chart = new RevenueChartControl { Dock = DockStyle.Fill };

        chartCard.Controls.Add(_chart);
        chartCard.Controls.Add(quickBar);
        chartCard.Controls.Add(chartHeader);

        // Cột phải: Top sách bán chạy + Sách sắp hết hàng
        var rightStack = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Margin = new Padding(0)
        };
        rightStack.RowStyles.Add(new RowStyle(SizeType.Percent, 52));
        rightStack.RowStyles.Add(new RowStyle(SizeType.Percent, 48));

        var topBooksCard = Theme.CreateCardPanel(new Padding(14));
        topBooksCard.Dock = DockStyle.Fill;
        topBooksCard.Margin = new Padding(6, 6, 6, 6);
        var lblTopBooks = Theme.CreateSectionHeader("Top 5 sách bán chạy");
        lblTopBooks.Dock = DockStyle.Top;
        lblTopBooks.Height = 30;
        _dgvTopBooks = new DataGridView { Dock = DockStyle.Fill };
        Theme.StyleDataGridView(_dgvTopBooks);
        topBooksCard.Controls.Add(_dgvTopBooks);
        topBooksCard.Controls.Add(lblTopBooks);

        var lowStockCard = Theme.CreateCardPanel(new Padding(14));
        lowStockCard.Dock = DockStyle.Fill;
        lowStockCard.Margin = new Padding(6, 6, 6, 6);
        var lblLowStock = Theme.CreateSectionHeader("Cảnh báo sách sắp hết / hết hàng");
        lblLowStock.Dock = DockStyle.Top;
        lblLowStock.Height = 30;
        _dgvLowStock = new DataGridView { Dock = DockStyle.Fill };
        Theme.StyleDataGridView(_dgvLowStock);
        lowStockCard.Controls.Add(_dgvLowStock);
        lowStockCard.Controls.Add(lblLowStock);

        rightStack.Controls.Add(topBooksCard, 0, 0);
        rightStack.Controls.Add(lowStockCard, 0, 1);

        contentRow.Controls.Add(chartCard, 0, 0);
        contentRow.Controls.Add(rightStack, 1, 0);

        root.Controls.Add(kpiRow, 0, 0);
        root.Controls.Add(contentRow, 0, 1);
        Controls.Add(root);

        LoadData();
    }

    public void LoadData()
    {
        var summary = _services.Reports.GetDashboardSummary();
        _cardTodayRevenue.SetData(
            FormatHelper.Currency(summary.TodayRevenue),
            $"{summary.TodayInvoiceCount} hóa đơn hoàn thành hôm nay",
            Theme.Primary);

        _cardMonthRevenue.SetData(
            FormatHelper.Currency(summary.MonthRevenue),
            $"Tổng lũy kế: {FormatHelper.Currency(summary.TotalRevenue)} ({summary.TotalInvoiceCount} HĐ)",
            Theme.Success);

        _cardInventory.SetData(
            $"{summary.TotalBookTitles} đầu sách",
            $"Tổng tồn kho: {FormatHelper.Number(summary.TotalStockUnits)} cuốn  •  {summary.TotalCustomers} khách hàng");

        int alertTotal = summary.LowStockCount + summary.OutOfStockCount;
        _cardAlerts.SetAccent(alertTotal > 0 ? Theme.Danger : Theme.Success);
        _cardAlerts.SetData(
            $"{alertTotal} đầu sách",
            $"Sắp hết: {summary.LowStockCount}  •  Hết hàng: {summary.OutOfStockCount}",
            alertTotal > 0 ? Theme.Danger : Theme.Success);

        _chart.SetData(_services.Reports.GetDailyRevenue(7));

        var topBooks = _services.Reports.GetTopSellingBooks(5);
        _dgvTopBooks.DataSource = topBooks.Select(b => new
        {
            Ma = b.BookId,
            TenSach = b.BookTitle,
            DaBan = b.QuantitySold,
            DoanhThu = FormatHelper.Currency(b.Revenue)
        }).ToList();
        if (_dgvTopBooks.Columns.Count >= 4)
        {
            _dgvTopBooks.Columns[0].HeaderText = "Mã";
            _dgvTopBooks.Columns[0].FillWeight = 16;
            _dgvTopBooks.Columns[1].HeaderText = "Tên sách";
            _dgvTopBooks.Columns[1].FillWeight = 44;
            _dgvTopBooks.Columns[2].HeaderText = "Đã bán";
            _dgvTopBooks.Columns[2].FillWeight = 16;
            _dgvTopBooks.Columns[3].HeaderText = "Doanh thu";
            _dgvTopBooks.Columns[3].FillWeight = 24;
        }

        var lowBooks = _services.Books.GetAll()
            .Where(b => b.Status == "DangBan" && (b.IsLowStock || b.IsOutOfStock))
            .OrderBy(b => b.StockQuantity)
            .ToList();

        _dgvLowStock.DataSource = lowBooks.Select(b => new
        {
            Ma = b.Id,
            TenSach = b.Title,
            Ton = b.StockQuantity,
            ToiThieu = b.MinStockLevel,
            TinhTrang = b.IsOutOfStock ? "Hết hàng" : "Sắp hết"
        }).ToList();
        if (_dgvLowStock.Columns.Count >= 5)
        {
            _dgvLowStock.Columns[0].HeaderText = "Mã";
            _dgvLowStock.Columns[0].FillWeight = 15;
            _dgvLowStock.Columns[1].HeaderText = "Tên sách";
            _dgvLowStock.Columns[1].FillWeight = 43;
            _dgvLowStock.Columns[2].HeaderText = "Tồn";
            _dgvLowStock.Columns[2].FillWeight = 12;
            _dgvLowStock.Columns[3].HeaderText = "Ngưỡng";
            _dgvLowStock.Columns[3].FillWeight = 13;
            _dgvLowStock.Columns[4].HeaderText = "Trạng thái";
            _dgvLowStock.Columns[4].FillWeight = 17;
        }
    }
}
