using System.Xml.Linq;
using HaeginBookstore.Models;
using HaeginBookstore.Utils;

namespace HaeginBookstore.Services;

public class UserService : XmlRepositoryBase
{
    private readonly XmlDataPaths _paths;

    public UserService(XmlDataPaths paths)
    {
        _paths = paths;
    }

    public List<User> GetAll()
    {
        var doc = LoadOrCreate(_paths.UsersFile, "DanhSachTaiKhoan");
        return doc.Root!
            .Elements("TaiKhoan")
            .Select(MapFromElement)
            .OrderBy(u => u.Id, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public User? GetById(string id)
    {
        var doc = LoadOrCreate(_paths.UsersFile, "DanhSachTaiKhoan");
        var el = doc.Root!
            .Elements("TaiKhoan")
            .FirstOrDefault(x => string.Equals(Attr(x, "maNhanVien"), id, StringComparison.OrdinalIgnoreCase));
        return el == null ? null : MapFromElement(el);
    }

    public User? Authenticate(string username, string plainPassword)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(plainPassword))
            return null;

        var doc = LoadOrCreate(_paths.UsersFile, "DanhSachTaiKhoan");
        var el = doc.Root!
            .Elements("TaiKhoan")
            .FirstOrDefault(x => string.Equals(Attr(x, "tenDangNhap"), username.Trim(), StringComparison.OrdinalIgnoreCase));

        if (el == null) return null;

        var user = MapFromElement(el);
        if (!user.IsActive)
            throw new InvalidOperationException("Tài khoản này đã bị khóa. Vui lòng liên hệ Quản trị viên.");

        return PasswordHelper.VerifyPassword(plainPassword, user.PasswordHash) ? user : null;
    }

    public User Add(User user, string plainPassword)
    {
        if (string.IsNullOrWhiteSpace(user.Username))
            throw new ArgumentException("Tên đăng nhập không được để trống.");
        if (string.IsNullOrWhiteSpace(user.FullName))
            throw new ArgumentException("Họ tên nhân viên không được để trống.");
        if (string.IsNullOrWhiteSpace(plainPassword) || plainPassword.Length < 4)
            throw new ArgumentException("Mật khẩu phải có ít nhất 4 ký tự.");

        var doc = LoadOrCreate(_paths.UsersFile, "DanhSachTaiKhoan");
        var elements = doc.Root!.Elements("TaiKhoan").ToList();

        if (string.IsNullOrWhiteSpace(user.Id))
        {
            user.Id = GenerateNextId(elements.Select(x => Attr(x, "maNhanVien")), "NV", 2);
        }

        if (elements.Any(x => string.Equals(Attr(x, "tenDangNhap"), user.Username.Trim(), StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException($"Tên đăng nhập '{user.Username}' đã tồn tại.");

        user.PasswordHash = PasswordHelper.HashPassword(plainPassword);
        if (user.CreatedDate == default) user.CreatedDate = DateTime.Now;

        doc.Root!.Add(MapToElement(user));
        SaveDocument(doc, _paths.UsersFile);
        return user;
    }

    public void Update(User user)
    {
        if (string.IsNullOrWhiteSpace(user.FullName))
            throw new ArgumentException("Họ tên không được để trống.");

        var doc = LoadOrCreate(_paths.UsersFile, "DanhSachTaiKhoan");
        var elements = doc.Root!.Elements("TaiKhoan").ToList();
        var existing = elements.FirstOrDefault(x => string.Equals(Attr(x, "maNhanVien"), user.Id, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"Không tìm thấy tài khoản '{user.Id}'.");

        if (string.Equals(Attr(existing, "vaiTro"), "Admin", StringComparison.OrdinalIgnoreCase) &&
            (!user.IsActive || !user.IsAdmin))
        {
            int otherActiveAdmins = elements.Count(x =>
                !ReferenceEquals(x, existing) &&
                string.Equals(Attr(x, "vaiTro"), "Admin", StringComparison.OrdinalIgnoreCase) &&
                AttrBool(x, "hoatDong", true));
            if (otherActiveAdmins == 0)
                throw new InvalidOperationException("Hệ thống phải có ít nhất một tài khoản Quản trị viên đang hoạt động.");
        }

        existing.SetAttributeValue("vaiTro", user.Role);
        existing.SetAttributeValue("hoatDong", user.IsActive.ToString().ToLowerInvariant());
        existing.SetElementValue("HoTen", user.FullName.Trim());
        existing.SetElementValue("DienThoai", user.Phone.Trim());
        existing.SetElementValue("Email", user.Email.Trim());

        SaveDocument(doc, _paths.UsersFile);
    }

    public void ChangePassword(string userId, string currentPassword, string newPassword)
    {
        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 4)
            throw new ArgumentException("Mật khẩu mới phải có ít nhất 4 ký tự.");

        var doc = LoadOrCreate(_paths.UsersFile, "DanhSachTaiKhoan");
        var existing = doc.Root!.Elements("TaiKhoan")
            .FirstOrDefault(x => string.Equals(Attr(x, "maNhanVien"), userId, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException("Không tìm thấy tài khoản.");

        string currentHash = Elem(existing, "MatKhauHash");
        if (!PasswordHelper.VerifyPassword(currentPassword, currentHash))
            throw new InvalidOperationException("Mật khẩu hiện tại không chính xác.");

        existing.SetElementValue("MatKhauHash", PasswordHelper.HashPassword(newPassword));
        SaveDocument(doc, _paths.UsersFile);
    }

    public void ResetPassword(string userId, string newPassword)
    {
        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 4)
            throw new ArgumentException("Mật khẩu mới phải có ít nhất 4 ký tự.");

        var doc = LoadOrCreate(_paths.UsersFile, "DanhSachTaiKhoan");
        var existing = doc.Root!.Elements("TaiKhoan")
            .FirstOrDefault(x => string.Equals(Attr(x, "maNhanVien"), userId, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException("Không tìm thấy tài khoản.");

        existing.SetElementValue("MatKhauHash", PasswordHelper.HashPassword(newPassword));
        SaveDocument(doc, _paths.UsersFile);
    }

    private static User MapFromElement(XElement el) => new()
    {
        Id = Attr(el, "maNhanVien"),
        Username = Attr(el, "tenDangNhap"),
        Role = Attr(el, "vaiTro", "NhanVien"),
        IsActive = AttrBool(el, "hoatDong", true),
        CreatedDate = AttrDateTime(el, "ngayTao"),
        PasswordHash = Elem(el, "MatKhauHash"),
        FullName = Elem(el, "HoTen"),
        Phone = Elem(el, "DienThoai"),
        Email = Elem(el, "Email")
    };

    private static XElement MapToElement(User u) => new("TaiKhoan",
        new XAttribute("maNhanVien", u.Id.Trim()),
        new XAttribute("tenDangNhap", u.Username.Trim()),
        new XAttribute("vaiTro", u.Role),
        new XAttribute("hoatDong", u.IsActive.ToString().ToLowerInvariant()),
        new XAttribute("ngayTao", FormatDateTime(u.CreatedDate)),
        new XElement("MatKhauHash", u.PasswordHash),
        new XElement("HoTen", u.FullName.Trim()),
        new XElement("DienThoai", u.Phone.Trim()),
        new XElement("Email", u.Email.Trim())
    );
}
