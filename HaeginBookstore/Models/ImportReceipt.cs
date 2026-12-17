namespace HaeginBookstore.Models;

public class ImportReceiptItem
{
    public string BookId { get; set; } = string.Empty;
    public string BookTitle { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal ImportPrice { get; set; }
    public decimal LineTotal => Quantity * ImportPrice;
}

public class ImportReceipt
{
    public string Id { get; set; } = string.Empty;
    public DateTime ImportDate { get; set; } = DateTime.Now;
    public string PublisherId { get; set; } = string.Empty;
    public string PublisherName { get; set; } = string.Empty;
    public string StaffId { get; set; } = string.Empty;
    public string StaffName { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public string Note { get; set; } = string.Empty;
    public List<ImportReceiptItem> Items { get; set; } = new();
}
