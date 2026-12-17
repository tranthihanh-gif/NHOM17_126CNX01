namespace HaeginBookstore.Models;

public class InvoiceItem
{
    public string BookId { get; set; } = string.Empty;
    public string BookTitle { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal ImportPriceSnapshot { get; set; }
    public decimal LineTotal => Quantity * UnitPrice;
}

public class Invoice
{
    public string Id { get; set; } = string.Empty;
    public DateTime InvoiceDate { get; set; } = DateTime.Now;
    public string CustomerId { get; set; } = string.Empty;
    public string CustomerName { get; set; } = "Khách vãng lai";
    public string StaffId { get; set; } = string.Empty;
    public string StaffName { get; set; } = string.Empty;
    public decimal Subtotal { get; set; }
    public decimal DiscountPercent { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public string PaymentMethod { get; set; } = "Tiền mặt"; // Tiền mặt | Chuyển khoản | Thẻ ngân hàng
    public string Note { get; set; } = string.Empty;
    public string Status { get; set; } = "Completed"; // Completed | Cancelled
    public List<InvoiceItem> Items { get; set; } = new();

    public string StatusDisplay => Status == "Completed" ? "Hoàn thành" : "Đã hủy";
}
