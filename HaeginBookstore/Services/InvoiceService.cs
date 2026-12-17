using System.Xml.Linq;
using HaeginBookstore.Models;
using HaeginBookstore.Utils;

namespace HaeginBookstore.Services;

public class InvoiceService : XmlRepositoryBase
{
    private readonly XmlDataPaths _paths;

    public InvoiceService(XmlDataPaths paths)
    {
        _paths = paths;
    }

    public List<Invoice> GetAll()
    {
        var doc = LoadOrCreate(_paths.InvoicesFile, "DanhSachHoaDon");
        return doc.Root!
            .Elements("HoaDon")
            .Select(MapFromElement)
            .OrderByDescending(i => i.InvoiceDate)
            .ThenByDescending(i => i.Id, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public Invoice? GetById(string id)
    {
        var doc = LoadOrCreate(_paths.InvoicesFile, "DanhSachHoaDon");
        var el = doc.Root!
            .Elements("HoaDon")
            .FirstOrDefault(x => string.Equals(Attr(x, "maHoaDon"), id, StringComparison.OrdinalIgnoreCase));
        return el == null ? null : MapFromElement(el);
    }

    public List<Invoice> Search(DateTime? fromDate = null, DateTime? toDate = null, string? keyword = null, string? status = null, string? customerId = null)
    {
        string kw = (keyword ?? string.Empty).Trim();
        IEnumerable<Invoice> query = GetAll();

        if (fromDate.HasValue)
            query = query.Where(i => i.InvoiceDate.Date >= fromDate.Value.Date);

        if (toDate.HasValue)
            query = query.Where(i => i.InvoiceDate.Date <= toDate.Value.Date);

        if (!string.IsNullOrWhiteSpace(status) && status != "ALL")
            query = query.Where(i => string.Equals(i.Status, status, StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrWhiteSpace(customerId))
            query = query.Where(i => string.Equals(i.CustomerId, customerId, StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrWhiteSpace(kw))
        {
            query = query.Where(i =>
                i.Id.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                i.CustomerName.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                i.StaffName.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                i.PaymentMethod.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                i.Items.Any(it => it.BookTitle.Contains(kw, StringComparison.OrdinalIgnoreCase)));
        }

        return query.ToList();
    }

    public string GenerateNewId(DateTime? date = null)
    {
        DateTime d = date ?? DateTime.Now;
        string prefix = $"HD{d:yyyyMMdd}-";
        var ids = GetAll().Select(i => i.Id);
        return GenerateNextId(ids, prefix, 3);
    }

    public Invoice CreateInvoice(Invoice invoice, BookService bookService, CustomerService customerService, bool adjustStockAndCustomer = true)
    {
        if (invoice.Items == null || invoice.Items.Count == 0)
            throw new ArgumentException("Hóa đơn phải có ít nhất một sản phẩm.");

        if (invoice.DiscountPercent < 0 || invoice.DiscountPercent > 100)
            throw new ArgumentException("Phần trăm giảm giá phải nằm trong khoảng 0% - 100%.");

        if (invoice.Items.Any(i => i.Quantity <= 0))
            throw new ArgumentException("Số lượng bán của mỗi đầu sách phải lớn hơn 0 (không được bằng 0 hoặc âm).");

        var aggregatedQty = invoice.Items
            .GroupBy(i => i.BookId, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity), StringComparer.OrdinalIgnoreCase);

        var booksMap = new Dictionary<string, Book>(StringComparer.OrdinalIgnoreCase);
        foreach (var kv in aggregatedQty)
        {
            if (kv.Value <= 0)
                throw new ArgumentException("Số lượng bán của mỗi sách phải lớn hơn 0.");

            var book = bookService.GetById(kv.Key)
                ?? throw new InvalidOperationException($"Không tìm thấy sách mã '{kv.Key}' trong Sach.xml.");

            if (adjustStockAndCustomer && book.Status != "DangBan")
                throw new InvalidOperationException($"Sách '{book.Title}' hiện đã ngừng bán.");

            if (adjustStockAndCustomer && book.StockQuantity < kv.Value)
                throw new InvalidOperationException($"Sách '{book.Title}' chỉ còn {book.StockQuantity} cuốn, không đủ để bán {kv.Value} cuốn.");

            booksMap[kv.Key] = book;
        }

        foreach (var item in invoice.Items)
        {
            var b = booksMap[item.BookId];
            if (string.IsNullOrWhiteSpace(item.BookTitle)) item.BookTitle = b.Title;
            if (item.UnitPrice <= 0) item.UnitPrice = b.SalePrice;
            if (item.ImportPriceSnapshot <= 0) item.ImportPriceSnapshot = b.ImportPrice;
        }

        if (invoice.InvoiceDate == default) invoice.InvoiceDate = DateTime.Now;
        if (string.IsNullOrWhiteSpace(invoice.Id)) invoice.Id = GenerateNewId(invoice.InvoiceDate);

        invoice.Subtotal = invoice.Items.Sum(i => i.LineTotal);
        invoice.DiscountAmount = Math.Round(invoice.Subtotal * invoice.DiscountPercent / 100m, 0, MidpointRounding.AwayFromZero);
        invoice.TotalAmount = Math.Max(0m, invoice.Subtotal - invoice.DiscountAmount);
        invoice.Status = "Completed";

        if (string.IsNullOrWhiteSpace(invoice.CustomerName))
            invoice.CustomerName = "Khách vãng lai";

        // Đảm bảo tính nhất quán tuyệt đối giữa Sach.xml và HoaDon.xml (tự hoàn tác nếu ghi XML lỗi)
        var deductedBooks = new List<(string BookId, int Qty)>();
        try
        {
            // 1. Trừ tồn kho trong Sach.xml
            if (adjustStockAndCustomer)
            {
                foreach (var kv in aggregatedQty)
                {
                    bookService.AdjustStock(kv.Key, -kv.Value);
                    deductedBooks.Add((kv.Key, kv.Value));
                }
            }

            // 2. Lưu hóa đơn vào HoaDon.xml
            var doc = LoadOrCreate(_paths.InvoicesFile, "DanhSachHoaDon");
            if (doc.Root!.Elements("HoaDon").Any(x => string.Equals(Attr(x, "maHoaDon"), invoice.Id, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException($"Mã hóa đơn '{invoice.Id}' đã tồn tại trong HoaDon.xml.");

            doc.Root!.Add(MapToElement(invoice));
            SaveDocument(doc, _paths.InvoicesFile);

            // 3. Cập nhật chi tiêu, điểm tích lũy và hạng thành viên trong KhachHang.xml
            if (adjustStockAndCustomer && !string.IsNullOrWhiteSpace(invoice.CustomerId))
            {
                customerService.RecordPurchase(invoice.CustomerId, invoice.TotalAmount);
            }
        }
        catch
        {
            // Hoàn trả tồn kho nếu quá trình lưu HoaDon.xml gặp sự cố
            foreach (var (bookId, qty) in deductedBooks)
            {
                try { bookService.AdjustStock(bookId, qty); } catch { /* ignore rollback error */ }
            }
            throw;
        }

        return invoice;
    }

    public void CancelInvoice(string invoiceId, string reason, BookService bookService, CustomerService customerService)
    {
        var doc = LoadOrCreate(_paths.InvoicesFile, "DanhSachHoaDon");
        var existing = doc.Root!.Elements("HoaDon")
            .FirstOrDefault(x => string.Equals(Attr(x, "maHoaDon"), invoiceId, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"Không tìm thấy hóa đơn '{invoiceId}'.");

        if (string.Equals(Attr(existing, "trangThai"), "Cancelled", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Hóa đơn này đã được hủy trước đó.");

        var invoice = MapFromElement(existing);

        // 1. Hoàn trả tồn kho sách trong Sach.xml
        foreach (var item in invoice.Items)
        {
            bookService.AdjustStock(item.BookId, item.Quantity);
        }

        // 2. Hoàn trừ chi tiêu & điểm tích lũy trong KhachHang.xml
        if (!string.IsNullOrWhiteSpace(invoice.CustomerId))
        {
            customerService.RevertPurchase(invoice.CustomerId, invoice.TotalAmount);
        }

        // 3. Đánh dấu hủy trong HoaDon.xml
        existing.SetAttributeValue("trangThai", "Cancelled");
        string existingNote = Elem(existing, "GhiChu");
        string cancelNote = $"[Hủy {DateTime.Now:dd/MM/yyyy HH:mm}] {reason.Trim()}";
        existing.SetElementValue("GhiChu", string.IsNullOrWhiteSpace(existingNote) ? cancelNote : $"{existingNote} | {cancelNote}");

        SaveDocument(doc, _paths.InvoicesFile);
    }

    private static Invoice MapFromElement(XElement el)
    {
        var invoice = new Invoice
        {
            Id = Attr(el, "maHoaDon"),
            InvoiceDate = AttrDateTime(el, "ngayLap"),
            CustomerId = Attr(el, "maKhachHang"),
            StaffId = Attr(el, "maNhanVien"),
            Status = Attr(el, "trangThai", "Completed"),
            PaymentMethod = Attr(el, "phuongThucTT", "Tiền mặt"),
            CustomerName = Elem(el, "TenKhachHang", "Khách vãng lai"),
            StaffName = Elem(el, "TenNhanVien"),
            Subtotal = ElemDecimal(el, "TamTinh"),
            DiscountPercent = ElemDecimal(el, "PhanTramGiam"),
            DiscountAmount = ElemDecimal(el, "TienGiam"),
            TotalAmount = ElemDecimal(el, "TongThanhToan"),
            Note = Elem(el, "GhiChu")
        };

        var itemsEl = el.Element("ChiTietHoaDon");
        if (itemsEl != null)
        {
            invoice.Items = itemsEl.Elements("MucBan").Select(it => new InvoiceItem
            {
                BookId = Attr(it, "maSach"),
                Quantity = AttrInt(it, "soLuong"),
                UnitPrice = AttrDecimal(it, "donGiaBan"),
                ImportPriceSnapshot = AttrDecimal(it, "giaNhapGoc"),
                BookTitle = Elem(it, "TenSach")
            }).ToList();
        }

        return invoice;
    }

    private static XElement MapToElement(Invoice inv) => new("HoaDon",
        new XAttribute("maHoaDon", inv.Id.Trim()),
        new XAttribute("ngayLap", FormatDateTime(inv.InvoiceDate)),
        new XAttribute("maKhachHang", inv.CustomerId.Trim()),
        new XAttribute("maNhanVien", inv.StaffId.Trim()),
        new XAttribute("trangThai", inv.Status),
        new XAttribute("phuongThucTT", inv.PaymentMethod),
        new XElement("TenKhachHang", inv.CustomerName.Trim()),
        new XElement("TenNhanVien", inv.StaffName.Trim()),
        new XElement("TamTinh", FormatDecimal(inv.Subtotal)),
        new XElement("PhanTramGiam", FormatDecimal(inv.DiscountPercent)),
        new XElement("TienGiam", FormatDecimal(inv.DiscountAmount)),
        new XElement("TongThanhToan", FormatDecimal(inv.TotalAmount)),
        new XElement("GhiChu", inv.Note.Trim()),
        new XElement("ChiTietHoaDon",
            inv.Items.Select(it => new XElement("MucBan",
                new XAttribute("maSach", it.BookId),
                new XAttribute("soLuong", it.Quantity),
                new XAttribute("donGiaBan", FormatDecimal(it.UnitPrice)),
                new XAttribute("giaNhapGoc", FormatDecimal(it.ImportPriceSnapshot)),
                new XAttribute("thanhTien", FormatDecimal(it.LineTotal)),
                new XElement("TenSach", it.BookTitle)
            ))
        )
    );
}
