using HaeginBookstore.Models;
using HaeginBookstore.Services;
using HaeginBookstore.Utils;

namespace HaeginBookstore.UI.Controls;

public class ReportsControl : UserControl
{
    private readonly ServiceContainer _services;

    private readonly DateTimePicker _dtpFrom;
    private readonly DateTimePicker _dtpTo;
    private readonly ComboBox _cboChartMode;

    // 5 KPI Cards đầy đủ số liệu thực tế từ XML
    private readonly StatCard _cardTotalRevenue;
    private readonly StatCard _cardTotalInvoices;
    private readonly StatCard _cardBooksStock;
    private readonly StatCard _cardCustomers;
    private readonly StatCard _cardLowStock;

    // Biểu đồ + Bảng doanh thu theo ngày/tháng
    private readonly Label _lblChartTitle;
    private readonly RevenueChartControl _revenueChart;
    private readonly DataGridView _dgvTimeSeries;

    // 4 Bảng phân tích chi tiết
    private readonly DataGridView _dgvTopBooks;
    private readonly DataGridView _dgvLowStock;
    private readonly DataGridView _dgvByCategory;
    private readonly DataGridView _dgvTopCustomers;

    private List<Book> _lowStockDisplayed = new();

    public ReportsControl(ServiceContainer services)
    {
        _services = services;
        Dock = DockStyle.Fill;
        BackColor = Theme.PageBg;
        Padding = new Padding(14);

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 126));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // ===== HÀNG 1: BỘ LỌC THỜI GIAN & CHẾ ĐỘ THỐNG KÊ =====
        var filterCard = Theme.CreateCardPanel(new Padding(12, 8, 12, 8));
        filterCard.Dock = DockStyle.Fill;
        filterCard.Margin = new Padding(6, 0, 6, 8);

        var filterFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        _dtpFrom = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 108, Value = DateTime.Today.AddDays(-6), Font = Theme.FontBase };
        _dtpTo = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 108, Value = DateTime.Today, Font = Theme.FontBase };

        _cboChartMode = Theme.CreateComboBox(136);
        _cboChartMode.Items.AddRange(new object[] { "Theo ngày", "Theo tháng" });
        _cboChartMode.SelectedIndex = 0;
        _cboChartMode.SelectedIndexChanged += (_, _) => LoadReport();

        var btnAnalyze = Theme.CreateButton("Thống kê", Theme.Accent, 114, 34, Theme.Icons.Search);
        btnAnalyze.Click += (_, _) => LoadReport();

        var btn7Days = Theme.CreateOutlineButton("7 ngày", 82, 34, "");
        btn7Days.Click += (_, _) =>
        {
            _dtpFrom.Value = DateTime.Today.AddDays(-6);
            _dtpTo.Value = DateTime.Today;
            _cboChartMode.SelectedIndex = 0;
            LoadReport();
        };

        var btnThisMonth = Theme.CreateOutlineButton("Tháng này", 98, 34, "");
        btnThisMonth.Click += (_, _) =>
        {
            _dtpFrom.Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            _dtpTo.Value = DateTime.Today;
            _cboChartMode.SelectedIndex = 0;
            LoadReport();
        };

        var btnThisYear = Theme.CreateOutlineButton("Năm nay", 88, 34, "");
        btnThisYear.Click += (_, _) =>
        {
            _dtpFrom.Value = new DateTime(DateTime.Today.Year, 1, 1);
            _dtpTo.Value = DateTime.Today;
            _cboChartMode.SelectedIndex = 1;
            LoadReport();
        };

        var btnExportXml = Theme.CreateButton("Xuất XML", Theme.Success, 114, 34, Theme.Icons.Export);
        btnExportXml.Click += (_, _) => ExportXml();

        var btnExportCsv = Theme.CreateOutlineButton("Xuất CSV", 110, 34, Theme.Icons.Export);
        btnExportCsv.Click += (_, _) => ExportCsv();

        filterFlow.Controls.AddRange(new Control[]
        {
            new Label { Text = "Từ:", AutoSize = true, Margin = new Padding(0, 8, 3, 0), Font = Theme.FontSmallBold },
            _dtpFrom,
            new Label { Text = "Đến:", AutoSize = true, Margin = new Padding(6, 8, 3, 0), Font = Theme.FontSmallBold },
            _dtpTo,
            _cboChartMode,
            btnAnalyze,
            btn7Days,
            btnThisMonth,
            btnThisYear,
            btnExportXml,
            btnExportCsv
        });
        filterCard.Controls.Add(filterFlow);

        // ===== HÀNG 2: 5 CARD THỐNG KÊ KPI TỪ DỮ LIỆU XML =====
        var kpiRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 5, RowCount = 1 };
        for (int i = 0; i < 5; i++) kpiRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));

        _cardTotalRevenue = new StatCard("Tổng doanh thu", Theme.Accent, Theme.Icons.Sales) { Dock = DockStyle.Fill };
        _cardTotalInvoices = new StatCard("Tổng số hóa đơn", Theme.Success, Theme.Icons.Invoices) { Dock = DockStyle.Fill };
        _cardBooksStock = new StatCard("Đầu sách & Tồn kho", Theme.AccentDark, Theme.Icons.Books) { Dock = DockStyle.Fill };
        _cardCustomers = new StatCard("Khách hàng", Theme.Accent, Theme.Icons.Customers) { Dock = DockStyle.Fill };
        _cardLowStock = new StatCard("Sách tồn kho thấp", Theme.Danger, Theme.Icons.Import) { Dock = DockStyle.Fill };

        kpiRow.Controls.Add(_cardTotalRevenue, 0, 0);
        kpiRow.Controls.Add(_cardTotalInvoices, 1, 0);
        kpiRow.Controls.Add(_cardBooksStock, 2, 0);
        kpiRow.Controls.Add(_cardCustomers, 3, 0);
        kpiRow.Controls.Add(_cardLowStock, 4, 0);

        // ===== HÀNG 3: BIỂU ĐỒ DOANH THU NGÀY/THÁNG (TRÁI) + 4 BẢNG CHI TIẾT (PHẢI) =====
        var bodySplit = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0, 8, 0, 0) };
        bodySplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46));
        bodySplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54));

        // Cột trái: Biểu đồ + Bảng doanh thu theo ngày/tháng
        var leftCard = Theme.CreateCardPanel(new Padding(14));
        leftCard.Dock = DockStyle.Fill;
        leftCard.Margin = new Padding(6, 4, 6, 4);

        _lblChartTitle = Theme.CreateSectionHeader("Biểu đồ doanh thu theo ngày");
        _lblChartTitle.Dock = DockStyle.Top;
        _lblChartTitle.Height = 30;

        var leftSplit = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        leftSplit.RowStyles.Add(new RowStyle(SizeType.Percent, 58));
        leftSplit.RowStyles.Add(new RowStyle(SizeType.Percent, 42));

        _revenueChart = new RevenueChartControl { Dock = DockStyle.Fill };
        _dgvTimeSeries = new DataGridView { Dock = DockStyle.Fill };
        Theme.StyleDataGridView(_dgvTimeSeries);

        leftSplit.Controls.Add(_revenueChart, 0, 0);
        leftSplit.Controls.Add(_dgvTimeSeries, 0, 1);

        leftCard.Controls.Add(leftSplit);
        leftCard.Controls.Add(_lblChartTitle);

        // Cột phải: 4 Tab bảng thống kê
        var rightCard = Theme.CreateCardPanel(new Padding(12));
        rightCard.Dock = DockStyle.Fill;
        rightCard.Margin = new Padding(6, 4, 6, 4);

        var tabs = new TabControl { Dock = DockStyle.Fill, Font = Theme.FontBold };

        var tabTopBooks = new TabPage("Sách bán chạy") { BackColor = Theme.CardBg, Padding = new Padding(8) };
        _dgvTopBooks = new DataGridView { Dock = DockStyle.Fill };
        Theme.StyleDataGridView(_dgvTopBooks);
        tabTopBooks.Controls.Add(_dgvTopBooks);

        var tabLowStock = new TabPage("Sách tồn kho thấp") { BackColor = Theme.CardBg, Padding = new Padding(8) };
        _dgvLowStock = new DataGridView { Dock = DockStyle.Fill };
        Theme.StyleDataGridView(_dgvLowStock);
        _dgvLowStock.CellFormatting += DgvLowStock_CellFormatting;
        tabLowStock.Controls.Add(_dgvLowStock);

        var tabCat = new TabPage("Theo thể loại") { BackColor = Theme.CardBg, Padding = new Padding(8) };
        _dgvByCategory = new DataGridView { Dock = DockStyle.Fill };
        Theme.StyleDataGridView(_dgvByCategory);
        tabCat.Controls.Add(_dgvByCategory);

        var tabCus = new TabPage("Khách hàng VIP") { BackColor = Theme.CardBg, Padding = new Padding(8) };
        _dgvTopCustomers = new DataGridView { Dock = DockStyle.Fill };
        Theme.StyleDataGridView(_dgvTopCustomers);
        tabCus.Controls.Add(_dgvTopCustomers);

        tabs.TabPages.AddRange(new[] { tabTopBooks, tabLowStock, tabCat, tabCus });
        rightCard.Controls.Add(tabs);

        bodySplit.Controls.Add(leftCard, 0, 0);
        bodySplit.Controls.Add(rightCard, 1, 0);

        root.Controls.Add(filterCard, 0, 0);
        root.Controls.Add(kpiRow, 0, 1);
        root.Controls.Add(bodySplit, 0, 2);
        Controls.Add(root);

        LoadReport();
    }

    public void LoadReport()
    {
        DateTime from = _dtpFrom.Value.Date;
        DateTime to = _dtpTo.Value.Date;
        if (from > to)
        {
            Theme.ShowWarning("Ngày bắt đầu không được lớn hơn ngày kết thúc.");
            return;
        }

        // Đọc số liệu trực tiếp từ các tệp XML bằng LINQ to XML
        var dash = _services.Reports.GetDashboardSummary();
        var period = _services.Reports.GetPeriodSummary(from, to);
        var categories = _services.Categories.GetAll().ToDictionary(c => c.Id, c => c.Name, StringComparer.OrdinalIgnoreCase);

        // Cập nhật 5 KPI Cards (không ghi cứng bất kỳ con số nào)
        _cardTotalRevenue.SetData(
            FormatHelper.Currency(period.NetRevenue),
            $"Lãi gộp ước tính: {FormatHelper.Currency(period.EstimatedProfit)}",
            Theme.AccentDark);

        _cardTotalInvoices.SetData(
            $"{period.CompletedInvoices} hóa đơn",
            $"Đã bán: {FormatHelper.Number(period.TotalBooksSold)} cuốn  •  Hủy: {period.CancelledInvoices}",
            Theme.Success);

        _cardBooksStock.SetData(
            $"{dash.TotalBookTitles} đầu sách",
            $"Tổng tồn kho: {FormatHelper.Number(dash.TotalStockUnits)} cuốn");

        _cardCustomers.SetData(
            $"{dash.TotalCustomers} khách",
            $"Tổng lũy kế: {dash.TotalInvoiceCount} HĐ toàn thời gian");

        int lowTotal = dash.LowStockCount + dash.OutOfStockCount;
        _cardLowStock.SetAccent(lowTotal > 0 ? Theme.Danger : Theme.Success);
        _cardLowStock.SetData(
            $"{lowTotal} đầu sách",
            $"Sắp hết: {dash.LowStockCount}  •  Hết hàng: {dash.OutOfStockCount}",
            lowTotal > 0 ? Theme.Danger : Theme.Success);

        // Biểu đồ + bảng doanh thu theo ngày hoặc tháng
        bool byMonth = _cboChartMode.SelectedIndex == 1;
        _lblChartTitle.Text = byMonth
            ? $"Doanh thu theo tháng ({from:MM/yyyy} - {to:MM/yyyy})"
            : $"Doanh thu theo ngày ({from:dd/MM/yyyy} - {to:dd/MM/yyyy})";

        var timeSeries = byMonth
            ? _services.Reports.GetRevenueByMonth(from, to)
            : _services.Reports.GetRevenueByDay(from, to);

        _revenueChart.SetData(timeSeries);

        _dgvTimeSeries.DataSource = timeSeries.Select(p => new
        {
            MocThoiGian = byMonth ? $"Tháng {p.Label}" : p.Date.ToString("dd/MM/yyyy"),
            SoHoaDon = p.InvoiceCount,
            DoanhThu = FormatHelper.Currency(p.Revenue)
        }).ToList();
        if (_dgvTimeSeries.Columns.Count >= 3)
        {
            _dgvTimeSeries.Columns[0].HeaderText = byMonth ? "Tháng" : "Ngày";
            _dgvTimeSeries.Columns[1].HeaderText = "Số hóa đơn";
            _dgvTimeSeries.Columns[2].HeaderText = "Doanh thu";
        }

        // Tab 1: Sách bán chạy
        var topBooks = _services.Reports.GetTopSellingBooks(20, from, to);
        _dgvTopBooks.DataSource = topBooks.Select(b => new
        {
            MaSach = b.BookId,
            TenSach = b.BookTitle,
            TheLoai = b.CategoryName,
            DaBan = b.QuantitySold,
            DoanhThu = FormatHelper.Currency(b.Revenue),
            TonHienTai = b.CurrentStock
        }).ToList();
        if (_dgvTopBooks.Columns.Count >= 6)
        {
            _dgvTopBooks.Columns[0].HeaderText = "Mã";
            _dgvTopBooks.Columns[0].FillWeight = 11;
            _dgvTopBooks.Columns[1].HeaderText = "Tên sách";
            _dgvTopBooks.Columns[1].FillWeight = 33;
            _dgvTopBooks.Columns[2].HeaderText = "Thể loại";
            _dgvTopBooks.Columns[2].FillWeight = 18;
            _dgvTopBooks.Columns[3].HeaderText = "Đã bán";
            _dgvTopBooks.Columns[3].FillWeight = 11;
            _dgvTopBooks.Columns[4].HeaderText = "Doanh thu";
            _dgvTopBooks.Columns[4].FillWeight = 17;
            _dgvTopBooks.Columns[5].HeaderText = "Tồn";
            _dgvTopBooks.Columns[5].FillWeight = 10;
        }

        // Tab 2: Sách tồn kho thấp
        _lowStockDisplayed = _services.Reports.GetLowStockBooksReport();
        _dgvLowStock.DataSource = _lowStockDisplayed.Select(b => new
        {
            Ma = b.Id,
            TenSach = b.Title,
            TheLoai = categories.GetValueOrDefault(b.CategoryId, b.CategoryId),
            TonKho = b.StockQuantity,
            ToiThieu = b.MinStockLevel,
            CanhBao = b.StockAlertDisplay
        }).ToList();
        if (_dgvLowStock.Columns.Count >= 6)
        {
            _dgvLowStock.Columns[0].HeaderText = "Mã";
            _dgvLowStock.Columns[0].FillWeight = 11;
            _dgvLowStock.Columns[1].HeaderText = "Tên sách";
            _dgvLowStock.Columns[1].FillWeight = 36;
            _dgvLowStock.Columns[2].HeaderText = "Thể loại";
            _dgvLowStock.Columns[2].FillWeight = 19;
            _dgvLowStock.Columns[3].HeaderText = "Tồn";
            _dgvLowStock.Columns[3].FillWeight = 10;
            _dgvLowStock.Columns[4].HeaderText = "Ngưỡng";
            _dgvLowStock.Columns[4].FillWeight = 10;
            _dgvLowStock.Columns[5].HeaderText = "Tình trạng";
            _dgvLowStock.Columns[5].FillWeight = 14;
        }

        // Tab 3: Doanh thu theo thể loại
        var byCategory = _services.Reports.GetRevenueByCategory(from, to);
        _dgvByCategory.DataSource = byCategory.Select(c => new
        {
            MaTL = c.CategoryId,
            TenTheLoai = c.CategoryName,
            SoLuongBan = c.BooksSold,
            DoanhThu = FormatHelper.Currency(c.Revenue),
            TyTrong = $"{c.SharePercent:0.#}%"
        }).ToList();
        if (_dgvByCategory.Columns.Count >= 5)
        {
            _dgvByCategory.Columns[0].HeaderText = "Mã TL";
            _dgvByCategory.Columns[1].HeaderText = "Tên thể loại";
            _dgvByCategory.Columns[2].HeaderText = "SL bán";
            _dgvByCategory.Columns[3].HeaderText = "Doanh thu";
            _dgvByCategory.Columns[4].HeaderText = "Tỷ trọng";
        }

        // Tab 4: Top khách hàng
        var topCustomers = _services.Reports.GetTopCustomers(20, from, to);
        _dgvTopCustomers.DataSource = topCustomers.Select(c => new
        {
            MaKH = c.CustomerId,
            HoTen = c.FullName,
            DienThoai = c.Phone,
            Hang = c.TierDisplay,
            SoDon = c.OrderCount,
            TongChi = FormatHelper.Currency(c.TotalSpent)
        }).ToList();
        if (_dgvTopCustomers.Columns.Count >= 6)
        {
            _dgvTopCustomers.Columns[0].HeaderText = "Mã KH";
            _dgvTopCustomers.Columns[1].HeaderText = "Họ và tên";
            _dgvTopCustomers.Columns[2].HeaderText = "Điện thoại";
            _dgvTopCustomers.Columns[3].HeaderText = "Hạng";
            _dgvTopCustomers.Columns[4].HeaderText = "Số HĐ";
            _dgvTopCustomers.Columns[5].HeaderText = "Chi tiêu trong kỳ";
        }
    }

    private void DgvLowStock_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _lowStockDisplayed.Count) return;
        var b = _lowStockDisplayed[e.RowIndex];
        if (e.ColumnIndex == 3 || e.ColumnIndex == 5)
        {
            if (b.IsOutOfStock)
            {
                e.CellStyle!.ForeColor = Theme.Danger;
                e.CellStyle.Font = Theme.FontSmallBold;
                e.CellStyle.BackColor = ColorTranslator.FromHtml("#FEF2F2");
            }
            else
            {
                e.CellStyle!.ForeColor = ColorTranslator.FromHtml("#D97706");
                e.CellStyle.Font = Theme.FontSmallBold;
                e.CellStyle.BackColor = ColorTranslator.FromHtml("#FFFBEB");
            }
        }
    }

    private void ExportXml()
    {
        using var sfd = new SaveFileDialog
        {
            Filter = "XML files (*.xml)|*.xml",
            FileName = $"BaoCaoThongKe_HAEGIN_{_dtpFrom.Value:yyyyMMdd}_{_dtpTo.Value:yyyyMMdd}.xml"
        };
        if (sfd.ShowDialog() != DialogResult.OK) return;

        try
        {
            _services.Reports.ExportReportToXml(sfd.FileName, _dtpFrom.Value.Date, _dtpTo.Value.Date);
            Theme.ShowInfo($"Đã xuất báo cáo thống kê XML thành công:\n{sfd.FileName}");
        }
        catch (Exception ex) { Theme.ShowError(ex.Message); }
    }

    private void ExportCsv()
    {
        using var sfd = new SaveFileDialog
        {
            Filter = "CSV files (*.csv)|*.csv",
            FileName = $"BaoCaoThongKe_HAEGIN_{_dtpFrom.Value:yyyyMMdd}_{_dtpTo.Value:yyyyMMdd}.csv"
        };
        if (sfd.ShowDialog() != DialogResult.OK) return;

        try
        {
            _services.Reports.ExportReportToCsv(sfd.FileName, _dtpFrom.Value.Date, _dtpTo.Value.Date);
            Theme.ShowInfo($"Đã xuất báo cáo thống kê CSV thành công:\n{sfd.FileName}");
        }
        catch (Exception ex) { Theme.ShowError(ex.Message); }
    }
}
