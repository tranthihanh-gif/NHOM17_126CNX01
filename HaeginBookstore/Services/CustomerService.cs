using System.Text.RegularExpressions;
using System.Xml.Linq;
using HaeginBookstore.Models;
using HaeginBookstore.Utils;

namespace HaeginBookstore.Services;

public class CustomerService : XmlRepositoryBase
{
    private static readonly Regex PhoneRegex = new(@"^(0\d{9,10}|\+84\d{9,10})$", RegexOptions.Compiled);
    private static readonly Regex EmailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

    private readonly XmlDataPaths _paths;

    public CustomerService(XmlDataPaths paths)
    {
        _paths = paths;
    }

    public List<Customer> GetAll()
    {
        var doc = LoadOrCreate(_paths.CustomersFile, "DanhSachKhachHang");
        return doc.Root!
            .Elements("KhachHang")
            .Select(MapFromElement)
            .OrderBy(c => c.Id, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public Customer? GetById(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return null;
        var doc = LoadOrCreate(_paths.CustomersFile, "DanhSachKhachHang");
        var el = doc.Root!
            .Elements("KhachHang")
            .FirstOrDefault(x => string.Equals(Attr(x, "maKhachHang"), id.Trim(), StringComparison.OrdinalIgnoreCase));
        return el == null ? null : MapFromElement(el);
    }

    public List<Customer> Search(string? keyword, string? tierFilter = null)
    {
        string kw = (keyword ?? string.Empty).Trim();
        var doc = LoadOrCreate(_paths.CustomersFile, "DanhSachKhachHang");
        IEnumerable<Customer> query = doc.Root!.Elements("KhachHang").Select(MapFromElement);

        if (!string.IsNullOrWhiteSpace(kw))
        {
            query = query.Where(c =>
                c.Id.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                c.FullName.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                c.Phone.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                c.Email.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                c.Address.Contains(kw, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(tierFilter) && tierFilter != "ALL")
        {
            query = query.Where(c => string.Equals(c.MembershipTier, tierFilter, StringComparison.OrdinalIgnoreCase));
        }

        return query.OrderBy(c => c.Id, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public string GenerateNewId()
    {
        var ids = GetAll().Select(c => c.Id);
        return GenerateNextId(ids, "KH", 3);
    }

    public Customer Add(Customer customer)
    {
        Validate(customer);
        var doc = LoadOrCreate(_paths.CustomersFile, "DanhSachKhachHang");
        var elements = doc.Root!.Elements("KhachHang").ToList();

        if (string.IsNullOrWhiteSpace(customer.Id))
        {
            customer.Id = GenerateNextId(elements.Select(x => Attr(x, "maKhachHang")), "KH", 3);
        }
        else
        {
            customer.Id = customer.Id.Trim().ToUpperInvariant();
        }

        if (elements.Any(x => string.Equals(Attr(x, "maKhachHang"), customer.Id, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException($"Mã khách hàng '{customer.Id}' đã tồn tại trong KhachHang.xml.");

        string normalizedPhone = NormalizePhone(customer.Phone);
        if (elements.Any(x => string.Equals(NormalizePhone(Elem(x, "DienThoai")), normalizedPhone, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException($"Số điện thoại '{customer.Phone}' đã đăng ký cho khách hàng khác.");

        customer.Phone = normalizedPhone;
        customer.MembershipTier = Customer.CalculateTier(customer.TotalSpent);
        if (customer.CreatedDate == default) customer.CreatedDate = DateTime.Now;

        doc.Root!.Add(MapToElement(customer));
        SaveDocument(doc, _paths.CustomersFile);
        return customer;
    }

    public void Update(Customer customer)
    {
        Validate(customer);
        var doc = LoadOrCreate(_paths.CustomersFile, "DanhSachKhachHang");
        var elements = doc.Root!.Elements("KhachHang").ToList();

        var existing = elements.FirstOrDefault(x => string.Equals(Attr(x, "maKhachHang"), customer.Id.Trim(), StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"Không tìm thấy khách hàng '{customer.Id}'.");

        string normalizedPhone = NormalizePhone(customer.Phone);
        if (elements.Any(x => !ReferenceEquals(x, existing) &&
                              string.Equals(NormalizePhone(Elem(x, "DienThoai")), normalizedPhone, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException($"Số điện thoại '{customer.Phone}' đã thuộc về khách hàng khác.");

        existing.SetElementValue("HoTen", customer.FullName.Trim());
        existing.SetElementValue("DienThoai", normalizedPhone);
        existing.SetElementValue("Email", customer.Email.Trim());
        existing.SetElementValue("DiaChi", customer.Address.Trim());

        SaveDocument(doc, _paths.CustomersFile);
    }

    public void Delete(string id, InvoiceService invoiceService)
    {
        int invoicesCount = invoiceService.GetAll().Count(inv => string.Equals(inv.CustomerId, id, StringComparison.OrdinalIgnoreCase));
        if (invoicesCount > 0)
            throw new InvalidOperationException($"Không thể xóa khách hàng vì đã có {invoicesCount} hóa đơn trong HoaDon.xml.");

        var doc = LoadOrCreate(_paths.CustomersFile, "DanhSachKhachHang");
        var existing = doc.Root!.Elements("KhachHang")
            .FirstOrDefault(x => string.Equals(Attr(x, "maKhachHang"), id, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"Không tìm thấy khách hàng '{id}'.");

        existing.Remove();
        SaveDocument(doc, _paths.CustomersFile);
    }

    public void RecordPurchase(string customerId, decimal amountSpent)
    {
        if (string.IsNullOrWhiteSpace(customerId) || amountSpent <= 0) return;

        var doc = LoadOrCreate(_paths.CustomersFile, "DanhSachKhachHang");
        var existing = doc.Root!.Elements("KhachHang")
            .FirstOrDefault(x => string.Equals(Attr(x, "maKhachHang"), customerId, StringComparison.OrdinalIgnoreCase));
        if (existing == null) return;

        decimal totalSpent = ElemDecimal(existing, "TongChiTieu") + amountSpent;
        int pointsEarned = (int)(amountSpent / 10_000m);
        int loyaltyPoints = ElemInt(existing, "DiemTichLuy") + pointsEarned;
        string newTier = Customer.CalculateTier(totalSpent);

        existing.SetAttributeValue("hangThanhVien", newTier);
        existing.SetElementValue("TongChiTieu", FormatDecimal(totalSpent));
        existing.SetElementValue("DiemTichLuy", loyaltyPoints);

        SaveDocument(doc, _paths.CustomersFile);
    }

    public void RevertPurchase(string customerId, decimal amountSpent)
    {
        if (string.IsNullOrWhiteSpace(customerId) || amountSpent <= 0) return;

        var doc = LoadOrCreate(_paths.CustomersFile, "DanhSachKhachHang");
        var existing = doc.Root!.Elements("KhachHang")
            .FirstOrDefault(x => string.Equals(Attr(x, "maKhachHang"), customerId, StringComparison.OrdinalIgnoreCase));
        if (existing == null) return;

        decimal totalSpent = Math.Max(0m, ElemDecimal(existing, "TongChiTieu") - amountSpent);
        int pointsToRevert = (int)(amountSpent / 10_000m);
        int loyaltyPoints = Math.Max(0, ElemInt(existing, "DiemTichLuy") - pointsToRevert);
        string newTier = Customer.CalculateTier(totalSpent);

        existing.SetAttributeValue("hangThanhVien", newTier);
        existing.SetElementValue("TongChiTieu", FormatDecimal(totalSpent));
        existing.SetElementValue("DiemTichLuy", loyaltyPoints);

        SaveDocument(doc, _paths.CustomersFile);
    }

    private static string NormalizePhone(string phone)
        => (phone ?? string.Empty).Trim().Replace(" ", "").Replace("-", "").Replace(".", "");

    private static void Validate(Customer customer)
    {
        if (string.IsNullOrWhiteSpace(customer.FullName))
            throw new ArgumentException("Họ tên khách hàng không được để trống.");

        string phone = NormalizePhone(customer.Phone);
        if (string.IsNullOrWhiteSpace(phone))
            throw new ArgumentException("Số điện thoại khách hàng không được để trống.");
        if (!PhoneRegex.IsMatch(phone))
            throw new ArgumentException("Số điện thoại không đúng định dạng (cần 10-11 chữ số, bắt đầu bằng 0 hoặc +84).");

        if (!string.IsNullOrWhiteSpace(customer.Email) && !EmailRegex.IsMatch(customer.Email.Trim()))
            throw new ArgumentException("Địa chỉ Email không đúng định dạng (VD: ten@domain.com).");
    }

    private static Customer MapFromElement(XElement el) => new()
    {
        Id = Attr(el, "maKhachHang"),
        MembershipTier = Attr(el, "hangThanhVien", "Thuong"),
        CreatedDate = AttrDateTime(el, "ngayTao"),
        FullName = Elem(el, "HoTen"),
        Phone = Elem(el, "DienThoai"),
        Email = Elem(el, "Email"),
        Address = Elem(el, "DiaChi"),
        LoyaltyPoints = ElemInt(el, "DiemTichLuy"),
        TotalSpent = ElemDecimal(el, "TongChiTieu")
    };

    private static XElement MapToElement(Customer c) => new("KhachHang",
        new XAttribute("maKhachHang", c.Id.Trim()),
        new XAttribute("hangThanhVien", c.MembershipTier),
        new XAttribute("ngayTao", FormatDateTime(c.CreatedDate)),
        new XElement("HoTen", c.FullName.Trim()),
        new XElement("DienThoai", c.Phone.Trim()),
        new XElement("Email", c.Email.Trim()),
        new XElement("DiaChi", c.Address.Trim()),
        new XElement("DiemTichLuy", c.LoyaltyPoints),
        new XElement("TongChiTieu", FormatDecimal(c.TotalSpent))
    );
}
