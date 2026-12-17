namespace HaeginBookstore.Models;

public class Book
{
    public string Id { get; set; } = string.Empty;
    public string ISBN { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string AuthorId { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public string CategoryId { get; set; } = string.Empty;
    public string PublisherId { get; set; } = string.Empty;
    public int PublishYear { get; set; } = DateTime.Now.Year;
    public decimal ImportPrice { get; set; }
    public decimal SalePrice { get; set; }
    public int StockQuantity { get; set; }
    public int MinStockLevel { get; set; } = 5;
    public string ShelfLocation { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = "DangBan"; // DangBan | NgungBan

    public bool IsOutOfStock => StockQuantity <= 0;
    public bool IsLowStock => StockQuantity > 0 && StockQuantity <= MinStockLevel;
    public bool NeedsRestock => Status == "DangBan" && StockQuantity <= MinStockLevel;

    public string StockAlertDisplay => StockQuantity <= 0
        ? "Hết hàng"
        : StockQuantity <= MinStockLevel
            ? "Sắp hết"
            : "Còn hàng";

    public string StatusDisplay => Status == "DangBan" ? "Đang bán" : "Ngừng bán";

    public override string ToString() => $"{Id} - {Title}";
}
