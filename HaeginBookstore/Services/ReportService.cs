using System.Text;
using System.Xml.Linq;
using HaeginBookstore.Models;
using HaeginBookstore.Utils;

namespace HaeginBookstore.Services;

public class ReportService : XmlRepositoryBase
{
    private readonly BookService _bookService;
    private readonly CategoryService _categoryService;
    private readonly CustomerService _customerService;
    private readonly InvoiceService _invoiceService;
    private readonly ImportService _importService;

    public ReportService(
        BookService bookService,
        CategoryService categoryService,
        CustomerService customerService,
        InvoiceService invoiceService,
        ImportService importService)
    {
        _bookService = bookService;
        _categoryService = categoryService;
        _customerService = customerService;
        _invoiceService = invoiceService;
        _importService = importService;
    }

    public DashboardSummary GetDashboardSummary()
    {
        var today = DateTime.Today;
        var monthStart = new DateTime(today.Year, today.Month, 1);

        var books = _bookService.GetAll();
        var customers = _customerService.GetAll();
        var completedInvoices = _invoiceService.GetAll().Where(i => i.Status == "Completed").ToList();

        var todayInvoices = completedInvoices.Where(i => i.InvoiceDate.Date == today).ToList();
        var monthInvoices = completedInvoices.Where(i => i.InvoiceDate.Date >= monthStart).ToList();

        return new DashboardSummary
        {
            TodayRevenue = todayInvoices.Sum(i => i.TotalAmount),
            MonthRevenue = monthInvoices.Sum(i => i.TotalAmount),
            TotalRevenue = completedInvoices.Sum(i => i.TotalAmount),
            TodayInvoiceCount = todayInvoices.Count,
            TotalInvoiceCount = completedInvoices.Count,
            TotalBookTitles = books.Count,
            TotalStockUnits = books.Sum(b => b.StockQuantity),
            LowStockCount = books.Count(b => b.Status == "DangBan" && b.IsLowStock),
            OutOfStockCount = books.Count(b => b.Status == "DangBan" && b.IsOutOfStock),
            TotalCustomers = customers.Count
        };
    }

    public List<DailyRevenuePoint> GetDailyRevenue(int days = 7)
    {
        var startDate = DateTime.Today.AddDays(-(days - 1));
        var completed = _invoiceService.GetAll()
            .Where(i => i.Status == "Completed" && i.InvoiceDate.Date >= startDate)
            .ToList();

        var result = new List<DailyRevenuePoint>();
        for (int i = 0; i < days; i++)
        {
            var date = startDate.AddDays(i);
            var dayInvoices = completed.Where(inv => inv.InvoiceDate.Date == date).ToList();
            result.Add(new DailyRevenuePoint
            {
                Date = date,
                Label = date.ToString("dd/MM"),
                Revenue = dayInvoices.Sum(inv => inv.TotalAmount),
                InvoiceCount = dayInvoices.Count
            });
        }
        return result;
    }

    public List<DailyRevenuePoint> GetRevenueByDay(DateTime from, DateTime to)
    {
        DateTime start = from.Date;
        DateTime end = to.Date;
        if (start > end) (start, end) = (end, start);

        var completed = _invoiceService.Search(start, end, status: "Completed");
        var grouped = completed
            .GroupBy(i => i.InvoiceDate.Date)
            .ToDictionary(g => g.Key, g => (Revenue: g.Sum(x => x.TotalAmount), Count: g.Count()));

        int totalDays = (end - start).Days + 1;
        // Nếu khoảng lọc <= 31 ngày thì hiển thị đủ từng ngày liên tiếp; nếu dài hơn chỉ lấy các ngày phát sinh doanh thu
        if (totalDays <= 31)
        {
            var points = new List<DailyRevenuePoint>();
            for (int i = 0; i < totalDays; i++)
            {
                var d = start.AddDays(i);
                grouped.TryGetValue(d, out var stat);
                points.Add(new DailyRevenuePoint
                {
                    Date = d,
                    Label = d.ToString("dd/MM"),
                    Revenue = stat.Revenue,
                    InvoiceCount = stat.Count
                });
            }
            return points;
        }

        return grouped
            .OrderBy(kv => kv.Key)
            .Select(kv => new DailyRevenuePoint
            {
                Date = kv.Key,
                Label = kv.Key.ToString("dd/MM"),
                Revenue = kv.Value.Revenue,
                InvoiceCount = kv.Value.Count
            })
            .ToList();
    }

    public List<DailyRevenuePoint> GetRevenueByMonth(DateTime from, DateTime to)
    {
        DateTime start = new(from.Year, from.Month, 1);
        DateTime end = new(to.Year, to.Month, 1);
        if (start > end) (start, end) = (end, start);

        var completed = _invoiceService.Search(from.Date, to.Date, status: "Completed");
        var grouped = completed
            .GroupBy(i => new DateTime(i.InvoiceDate.Year, i.InvoiceDate.Month, 1))
            .ToDictionary(g => g.Key, g => (Revenue: g.Sum(x => x.TotalAmount), Count: g.Count()));

        var points = new List<DailyRevenuePoint>();
        for (var m = start; m <= end; m = m.AddMonths(1))
        {
            grouped.TryGetValue(m, out var stat);
            points.Add(new DailyRevenuePoint
            {
                Date = m,
                Label = m.ToString("MM/yyyy"),
                Revenue = stat.Revenue,
                InvoiceCount = stat.Count
            });
        }
        return points;
    }

    public List<Book> GetLowStockBooksReport()
        => _bookService.GetLowStockBooks();

    public List<TopBookReport> GetTopSellingBooks(int top = 10, DateTime? from = null, DateTime? to = null)
    {
        var books = _bookService.GetAll().ToDictionary(b => b.Id, StringComparer.OrdinalIgnoreCase);
        var categories = _categoryService.GetAll().ToDictionary(c => c.Id, c => c.Name, StringComparer.OrdinalIgnoreCase);

        var invoices = _invoiceService.Search(from, to, status: "Completed");

        return invoices
            .SelectMany(inv => inv.Items)
            .GroupBy(it => it.BookId, StringComparer.OrdinalIgnoreCase)
            .Select(g =>
            {
                books.TryGetValue(g.Key, out var book);
                string catName = book != null && categories.TryGetValue(book.CategoryId, out var cn) ? cn : "Khác";
                return new TopBookReport
                {
                    BookId = g.Key,
                    BookTitle = book?.Title ?? g.First().BookTitle,
                    CategoryName = catName,
                    QuantitySold = g.Sum(x => x.Quantity),
                    Revenue = g.Sum(x => x.LineTotal),
                    CurrentStock = book?.StockQuantity ?? 0
                };
            })
            .OrderByDescending(x => x.QuantitySold)
            .ThenByDescending(x => x.Revenue)
            .Take(top)
            .ToList();
    }

    public List<CategoryRevenueReport> GetRevenueByCategory(DateTime? from = null, DateTime? to = null)
    {
        var books = _bookService.GetAll().ToDictionary(b => b.Id, StringComparer.OrdinalIgnoreCase);
        var categories = _categoryService.GetAll().ToDictionary(c => c.Id, c => c.Name, StringComparer.OrdinalIgnoreCase);
        var invoices = _invoiceService.Search(from, to, status: "Completed");

        var grouped = invoices
            .SelectMany(inv => inv.Items)
            .GroupBy(it =>
            {
                if (books.TryGetValue(it.BookId, out var book)) return book.CategoryId;
                return "OTHER";
            }, StringComparer.OrdinalIgnoreCase)
            .Select(g => new CategoryRevenueReport
            {
                CategoryId = g.Key,
                CategoryName = categories.TryGetValue(g.Key, out var name) ? name : "Khác",
                BooksSold = g.Sum(x => x.Quantity),
                Revenue = g.Sum(x => x.LineTotal)
            })
            .OrderByDescending(x => x.Revenue)
            .ToList();

        decimal total = grouped.Sum(x => x.Revenue);
        foreach (var row in grouped)
        {
            row.SharePercent = total > 0 ? Math.Round(row.Revenue * 100m / total, 1) : 0m;
        }
        return grouped;
    }

    public List<TopCustomerReport> GetTopCustomers(int top = 10, DateTime? from = null, DateTime? to = null)
    {
        var customers = _customerService.GetAll().ToDictionary(c => c.Id, StringComparer.OrdinalIgnoreCase);
        var invoices = _invoiceService.Search(from, to, status: "Completed")
            .Where(i => !string.IsNullOrWhiteSpace(i.CustomerId));

        return invoices
            .GroupBy(i => i.CustomerId, StringComparer.OrdinalIgnoreCase)
            .Select(g =>
            {
                customers.TryGetValue(g.Key, out var cus);
                return new TopCustomerReport
                {
                    CustomerId = g.Key,
                    FullName = cus?.FullName ?? g.First().CustomerName,
                    Phone = cus?.Phone ?? "",
                    TierDisplay = cus?.TierDisplay ?? "Thường",
                    OrderCount = g.Count(),
                    TotalSpent = g.Sum(x => x.TotalAmount)
                };
            })
            .OrderByDescending(x => x.TotalSpent)
            .Take(top)
            .ToList();
    }

    public PeriodReportSummary GetPeriodSummary(DateTime from, DateTime to)
    {
        var invoices = _invoiceService.Search(from, to);
        var completed = invoices.Where(i => i.Status == "Completed").ToList();
        var cancelled = invoices.Where(i => i.Status == "Cancelled").ToList();
        var imports = _importService.Search(from, to);

        return new PeriodReportSummary
        {
            FromDate = from.Date,
            ToDate = to.Date,
            CompletedInvoices = completed.Count,
            CancelledInvoices = cancelled.Count,
            TotalBooksSold = completed.SelectMany(i => i.Items).Sum(it => it.Quantity),
            GrossRevenue = completed.Sum(i => i.Subtotal),
            TotalDiscount = completed.Sum(i => i.DiscountAmount),
            NetRevenue = completed.Sum(i => i.TotalAmount),
            EstimatedCostOfGoods = completed.SelectMany(i => i.Items).Sum(it => it.Quantity * it.ImportPriceSnapshot),
            TotalImportSpending = imports.Sum(r => r.TotalAmount)
        };
    }

    public void ExportReportToXml(string targetFilePath, DateTime from, DateTime to)
    {
        var summary = GetPeriodSummary(from, to);
        var byCategory = GetRevenueByCategory(from, to);
        var topBooks = GetTopSellingBooks(10, from, to);
        var topCustomers = GetTopCustomers(10, from, to);

        var doc = new XDocument(
            new XDeclaration("1.0", "utf-8", "yes"),
            new XElement("HaeginSalesReport",
                new XAttribute("generatedAt", FormatDateTime(DateTime.Now)),
                new XAttribute("fromDate", from.ToString("yyyy-MM-dd")),
                new XAttribute("toDate", to.ToString("yyyy-MM-dd")),
                new XElement("Summary",
                    new XElement("CompletedInvoices", summary.CompletedInvoices),
                    new XElement("CancelledInvoices", summary.CancelledInvoices),
                    new XElement("TotalBooksSold", summary.TotalBooksSold),
                    new XElement("GrossRevenue", FormatDecimal(summary.GrossRevenue)),
                    new XElement("TotalDiscount", FormatDecimal(summary.TotalDiscount)),
                    new XElement("NetRevenue", FormatDecimal(summary.NetRevenue)),
                    new XElement("EstimatedCostOfGoods", FormatDecimal(summary.EstimatedCostOfGoods)),
                    new XElement("EstimatedProfit", FormatDecimal(summary.EstimatedProfit)),
                    new XElement("TotalImportSpending", FormatDecimal(summary.TotalImportSpending))
                ),
                new XElement("RevenueByCategory",
                    byCategory.Select(c => new XElement("Category",
                        new XAttribute("id", c.CategoryId),
                        new XAttribute("sharePercent", FormatDecimal(c.SharePercent)),
                        new XElement("Name", c.CategoryName),
                        new XElement("BooksSold", c.BooksSold),
                        new XElement("Revenue", FormatDecimal(c.Revenue))
                    ))
                ),
                new XElement("TopSellingBooks",
                    topBooks.Select(b => new XElement("Book",
                        new XAttribute("id", b.BookId),
                        new XElement("Title", b.BookTitle),
                        new XElement("Category", b.CategoryName),
                        new XElement("QuantitySold", b.QuantitySold),
                        new XElement("Revenue", FormatDecimal(b.Revenue)),
                        new XElement("CurrentStock", b.CurrentStock)
                    ))
                ),
                new XElement("TopCustomers",
                    topCustomers.Select(c => new XElement("Customer",
                        new XAttribute("id", c.CustomerId),
                        new XAttribute("tier", c.TierDisplay),
                        new XElement("FullName", c.FullName),
                        new XElement("Phone", c.Phone),
                        new XElement("OrderCount", c.OrderCount),
                        new XElement("TotalSpent", FormatDecimal(c.TotalSpent))
                    ))
                )
            )
        );

        SaveDocument(doc, targetFilePath);
    }

    public void ExportReportToCsv(string targetFilePath, DateTime from, DateTime to)
    {
        var summary = GetPeriodSummary(from, to);
        var byCategory = GetRevenueByCategory(from, to);
        var topBooks = GetTopSellingBooks(20, from, to);

        var sb = new StringBuilder();
        sb.AppendLine($"BAO CAO DOANH THU NHA SACH HAEGIN ({from:dd/MM/yyyy} - {to:dd/MM/yyyy})");
        sb.AppendLine($"Hoa don hoan thanh,{summary.CompletedInvoices}");
        sb.AppendLine($"Hoa don da huy,{summary.CancelledInvoices}");
        sb.AppendLine($"Tong so sach da ban,{summary.TotalBooksSold}");
        sb.AppendLine($"Doanh thu thuan,{FormatDecimal(summary.NetRevenue)}");
        sb.AppendLine($"Gia von uoc tinh,{FormatDecimal(summary.EstimatedCostOfGoods)}");
        sb.AppendLine($"Loi nhuan gop uoc tinh,{FormatDecimal(summary.EstimatedProfit)}");
        sb.AppendLine($"Chi phi nhap hang,{FormatDecimal(summary.TotalImportSpending)}");
        sb.AppendLine();
        sb.AppendLine("THONG KE THEO THE LOAI");
        sb.AppendLine("MaTheLoai,TenTheLoai,SoLuongBan,DoanhThu,TyTrong(%)");
        foreach (var c in byCategory)
        {
            sb.AppendLine($"{FormatHelper.EscapeCsv(c.CategoryId)},{FormatHelper.EscapeCsv(c.CategoryName)},{c.BooksSold},{FormatDecimal(c.Revenue)},{FormatDecimal(c.SharePercent)}");
        }
        sb.AppendLine();
        sb.AppendLine("TOP SACH BAN CHAY");
        sb.AppendLine("MaSach,TenSach,TheLoai,SoLuongBan,DoanhThu,TonKho");
        foreach (var b in topBooks)
        {
            sb.AppendLine($"{FormatHelper.EscapeCsv(b.BookId)},{FormatHelper.EscapeCsv(b.BookTitle)},{FormatHelper.EscapeCsv(b.CategoryName)},{b.QuantitySold},{FormatDecimal(b.Revenue)},{b.CurrentStock}");
        }

        File.WriteAllText(targetFilePath, sb.ToString(), new UTF8Encoding(true));
    }
}
