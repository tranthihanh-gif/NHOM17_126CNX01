namespace HaeginBookstore.Models;

public class Customer
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string MembershipTier { get; set; } = "Thuong"; // Thuong | Bac | Vang | KimCuong
    public int LoyaltyPoints { get; set; }
    public decimal TotalSpent { get; set; }
    public DateTime CreatedDate { get; set; } = DateTime.Now;

    public decimal DefaultDiscountPercent => MembershipTier switch
    {
        "KimCuong" => 10m,
        "Vang" => 5m,
        "Bac" => 3m,
        _ => 0m
    };

    public string TierDisplay => MembershipTier switch
    {
        "KimCuong" => "Kim Cương",
        "Vang" => "Vàng",
        "Bac" => "Bạc",
        _ => "Thường"
    };

    public static string CalculateTier(decimal totalSpent)
    {
        if (totalSpent >= 5_000_000m) return "KimCuong";
        if (totalSpent >= 2_000_000m) return "Vang";
        if (totalSpent >= 500_000m) return "Bac";
        return "Thuong";
    }

    public override string ToString() => string.IsNullOrWhiteSpace(Phone) ? FullName : $"{FullName} ({Phone})";
}
