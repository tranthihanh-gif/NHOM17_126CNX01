using System.Xml.Linq;
using HaeginBookstore.Models;
using HaeginBookstore.Utils;

namespace HaeginBookstore.Services;

public class ImportService : XmlRepositoryBase
{
    private readonly XmlDataPaths _paths;

    public ImportService(XmlDataPaths paths)
    {
        _paths = paths;
    }

    public List<ImportReceipt> GetAll()
    {
        var doc = LoadOrCreate(_paths.ImportReceiptsFile, "DanhSachPhieuNhap");
        return doc.Root!
            .Elements("PhieuNhap")
            .Select(MapFromElement)
            .OrderByDescending(r => r.ImportDate)
            .ThenByDescending(r => r.Id, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public List<ImportReceipt> Search(DateTime? fromDate = null, DateTime? toDate = null, string? publisherId = null, string? keyword = null)
    {
        string kw = (keyword ?? string.Empty).Trim();
        IEnumerable<ImportReceipt> query = GetAll();

        if (fromDate.HasValue)
            query = query.Where(r => r.ImportDate.Date >= fromDate.Value.Date);

        if (toDate.HasValue)
            query = query.Where(r => r.ImportDate.Date <= toDate.Value.Date);

        if (!string.IsNullOrWhiteSpace(publisherId) && publisherId != "ALL")
            query = query.Where(r => string.Equals(r.PublisherId, publisherId, StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrWhiteSpace(kw))
        {
            query = query.Where(r =>
                r.Id.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                r.PublisherName.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                r.StaffName.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                r.Items.Any(it => it.BookTitle.Contains(kw, StringComparison.OrdinalIgnoreCase)));
        }

        return query.ToList();
    }

    public string GenerateNewId(DateTime? date = null)
    {
        DateTime d = date ?? DateTime.Now;
        string prefix = $"PN{d:yyyyMMdd}-";
        var ids = GetAll().Select(r => r.Id);
        return GenerateNextId(ids, prefix, 3);
    }

    public ImportReceipt CreateImportReceipt(ImportReceipt receipt, BookService bookService, bool updateBookStock = true)
    {
        if (string.IsNullOrWhiteSpace(receipt.PublisherId))
            throw new ArgumentException("Vui lòng chọn nhà xuất bản / nhà cung cấp.");
        if (receipt.Items == null || receipt.Items.Count == 0)
            throw new ArgumentException("Phiếu nhập phải có ít nhất một đầu sách.");

        foreach (var item in receipt.Items)
        {
            if (item.Quantity <= 0)
                throw new ArgumentException("Số lượng nhập của mỗi sách phải lớn hơn 0.");
            if (item.ImportPrice <= 0)
                throw new ArgumentException("Đơn giá nhập phải lớn hơn 0.");

            var book = bookService.GetById(item.BookId)
                ?? throw new InvalidOperationException($"Không tìm thấy sách mã '{item.BookId}' trong Sach.xml.");
            if (string.IsNullOrWhiteSpace(item.BookTitle))
                item.BookTitle = book.Title;
        }

        if (receipt.ImportDate == default) receipt.ImportDate = DateTime.Now;
        if (string.IsNullOrWhiteSpace(receipt.Id))
            receipt.Id = GenerateNewId(receipt.ImportDate);
        else
            receipt.Id = receipt.Id.Trim().ToUpperInvariant();

        receipt.TotalAmount = receipt.Items.Sum(i => i.LineTotal);

        var updatedBooks = new List<(string BookId, int Qty)>();
        try
        {
            // Kiểm tra trùng mã phiếu nhập trước khi cập nhật kho
            var doc = LoadOrCreate(_paths.ImportReceiptsFile, "DanhSachPhieuNhap");
            if (doc.Root!.Elements("PhieuNhap").Any(x => string.Equals(Attr(x, "maPhieuNhap"), receipt.Id, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException($"Mã phiếu nhập '{receipt.Id}' đã tồn tại trong PhieuNhap.xml.");

            // 1. Cộng tồn kho và cập nhật giá nhập mới trong Sach.xml
            if (updateBookStock)
            {
                foreach (var item in receipt.Items)
                {
                    bookService.AdjustStock(item.BookId, item.Quantity, item.ImportPrice);
                    updatedBooks.Add((item.BookId, item.Quantity));
                }
            }

            // 2. Lưu phiếu nhập vào PhieuNhap.xml
            doc.Root!.Add(MapToElement(receipt));
            SaveDocument(doc, _paths.ImportReceiptsFile);
        }
        catch
        {
            // Hoàn tác tồn kho nếu quá trình lưu PhieuNhap.xml thất bại
            foreach (var (bookId, qty) in updatedBooks)
            {
                try { bookService.AdjustStock(bookId, -qty); } catch { /* ignore rollback error */ }
            }
            throw;
        }

        return receipt;
    }

    private static ImportReceipt MapFromElement(XElement el)
    {
        var receipt = new ImportReceipt
        {
            Id = Attr(el, "maPhieuNhap"),
            ImportDate = AttrDateTime(el, "ngayNhap"),
            PublisherId = Attr(el, "maNXB"),
            StaffId = Attr(el, "maNhanVien"),
            PublisherName = Elem(el, "TenNXB"),
            StaffName = Elem(el, "TenNhanVien"),
            TotalAmount = ElemDecimal(el, "TongTienNhap"),
            Note = Elem(el, "GhiChu")
        };

        var itemsEl = el.Element("ChiTietPhieuNhap");
        if (itemsEl != null)
        {
            receipt.Items = itemsEl.Elements("MucNhap").Select(it => new ImportReceiptItem
            {
                BookId = Attr(it, "maSach"),
                Quantity = AttrInt(it, "soLuong"),
                ImportPrice = AttrDecimal(it, "donGiaNhap"),
                BookTitle = Elem(it, "TenSach")
            }).ToList();
        }

        return receipt;
    }

    private static XElement MapToElement(ImportReceipt r) => new("PhieuNhap",
        new XAttribute("maPhieuNhap", r.Id.Trim()),
        new XAttribute("ngayNhap", FormatDateTime(r.ImportDate)),
        new XAttribute("maNXB", r.PublisherId.Trim()),
        new XAttribute("maNhanVien", r.StaffId.Trim()),
        new XElement("TenNXB", r.PublisherName.Trim()),
        new XElement("TenNhanVien", r.StaffName.Trim()),
        new XElement("TongTienNhap", FormatDecimal(r.TotalAmount)),
        new XElement("GhiChu", r.Note.Trim()),
        new XElement("ChiTietPhieuNhap",
            r.Items.Select(it => new XElement("MucNhap",
                new XAttribute("maSach", it.BookId),
                new XAttribute("soLuong", it.Quantity),
                new XAttribute("donGiaNhap", FormatDecimal(it.ImportPrice)),
                new XAttribute("thanhTien", FormatDecimal(it.LineTotal)),
                new XElement("TenSach", it.BookTitle)
            ))
        )
    );
}
