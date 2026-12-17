namespace HaeginBookstore.Models;

public class DashboardSummary
{
    public decimal TodayRevenue { get; set; }
    public decimal MonthRevenue { get; set; }
    public decimal TotalRevenue { get; set; }
    public int TodayInvoiceCount { get; set; }
    public int TotalInvoiceCount { get; set; }
    public int TotalBookTitles { get; set; }
    public int TotalStockUnits { get; set; }
    public int LowStockCount { get; set; }
    public int OutOfStockCount { get; set; }
    public int TotalCustomers { get; set; }
}

public class DailyRevenuePoint
{
    public DateTime Date { get; set; }
    public string Label { get; set; } = string.Empty;
    public decimal Revenue { get; set; }
    public int InvoiceCount { get; set; }
}

public class TopBookReport
{
    public string BookId { get; set; } = string.Empty;
    public string BookTitle { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public int QuantitySold { get; set; }
    public decimal Revenue { get; set; }
    public int CurrentStock { get; set; }
}

public class CategoryRevenueReport
{
    public string CategoryId { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public int BooksSold { get; set; }
    public decimal Revenue { get; set; }
    public decimal SharePercent { get; set; }
}

public class TopCustomerReport
{
    public string CustomerId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string TierDisplay { get; set; } = string.Empty;
    public int OrderCount { get; set; }
    public decimal TotalSpent { get; set; }
}

public class PeriodReportSummary
{
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public int CompletedInvoices { get; set; }
    public int CancelledInvoices { get; set; }
    public int TotalBooksSold { get; set; }
    public decimal GrossRevenue { get; set; }
    public decimal TotalDiscount { get; set; }
    public decimal NetRevenue { get; set; }
    public decimal EstimatedCostOfGoods { get; set; }
    public decimal EstimatedProfit => NetRevenue - EstimatedCostOfGoods;
    public decimal TotalImportSpending { get; set; }
}

public class XmlFileHealthInfo
{
    public string FileName { get; set; } = string.Empty;
    public string FullPath { get; set; } = string.Empty;
    public bool Exists { get; set; }
    public bool IsWellFormed { get; set; }
    public int RecordCount { get; set; }
    public long SizeBytes { get; set; }
    public DateTime LastModified { get; set; }
    public string Message { get; set; } = string.Empty;
}
