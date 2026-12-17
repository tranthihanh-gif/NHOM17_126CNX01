namespace HaeginBookstore.Models;

public class User
{
    public string Id { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = "NhanVien"; // Admin | NhanVien
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedDate { get; set; } = DateTime.Now;

    public bool IsAdmin => string.Equals(Role, "Admin", StringComparison.OrdinalIgnoreCase);
    public string RoleDisplay => IsAdmin ? "Quản trị viên" : "Nhân viên";
    public string StatusDisplay => IsActive ? "Đang hoạt động" : "Đã khóa";
}
