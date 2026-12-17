using System.Text;
using System.Xml.Linq;
using HaeginBookstore.Models;
using HaeginBookstore.Utils;

namespace HaeginBookstore.Services;

public class BookService : XmlRepositoryBase
{
    private readonly XmlDataPaths _paths;

    public BookService(XmlDataPaths paths)
    {
        _paths = paths;
    }

    public List<Book> GetAll()
    {
        var doc = LoadOrCreate(_paths.BooksFile, "DanhSachSach");
        var authorNames = LoadAuthorNameMap();
        return doc.Root!
            .Elements("Sach")
            .Select(el => MapFromElement(el, authorNames))
            .OrderBy(b => b.Id, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public Book? GetById(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return null;
        var doc = LoadOrCreate(_paths.BooksFile, "DanhSachSach");
        var el = doc.Root!
            .Elements("Sach")
            .FirstOrDefault(x => string.Equals(Attr(x, "maSach"), id.Trim(), StringComparison.OrdinalIgnoreCase));
        if (el == null) return null;
        return MapFromElement(el, LoadAuthorNameMap());
    }

    public List<Book> GetLowStockBooks()
    {
        return GetAll()
            .Where(b => b.NeedsRestock)
            .OrderBy(b => b.StockQuantity)
            .ThenBy(b => b.Title, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    public List<Book> Search(
        string? keyword,
        string? categoryId = null,
        string? publisherId = null,
        string? stockFilter = null,
        bool onlyActive = false,
        string sortBy = "ID_ASC")
    {
        string kw = (keyword ?? string.Empty).Trim();
        IEnumerable<Book> query = GetAll();

        if (onlyActive)
            query = query.Where(b => b.Status == "DangBan");

        if (!string.IsNullOrWhiteSpace(kw))
        {
            query = query.Where(b =>
                b.Id.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                b.Title.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                b.Author.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                b.AuthorId.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                b.ISBN.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                b.ShelfLocation.Contains(kw, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(categoryId) && categoryId != "ALL")
            query = query.Where(b => string.Equals(b.CategoryId, categoryId, StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrWhiteSpace(publisherId) && publisherId != "ALL")
            query = query.Where(b => string.Equals(b.PublisherId, publisherId, StringComparison.OrdinalIgnoreCase));

        query = stockFilter switch
        {
            "IN_STOCK" => query.Where(b => b.StockQuantity > b.MinStockLevel),
            "LOW_STOCK" => query.Where(b => b.StockQuantity > 0 && b.StockQuantity <= b.MinStockLevel),
            "OUT_OF_STOCK" => query.Where(b => b.StockQuantity <= 0),
            "NEEDS_RESTOCK" => query.Where(b => b.StockQuantity <= b.MinStockLevel),
            _ => query
        };

        query = sortBy switch
        {
            "TITLE_ASC" => query.OrderBy(b => b.Title, StringComparer.CurrentCultureIgnoreCase),
            "TITLE_DESC" => query.OrderByDescending(b => b.Title, StringComparer.CurrentCultureIgnoreCase),
            "PRICE_ASC" => query.OrderBy(b => b.SalePrice).ThenBy(b => b.Title, StringComparer.CurrentCultureIgnoreCase),
            "PRICE_DESC" => query.OrderByDescending(b => b.SalePrice).ThenBy(b => b.Title, StringComparer.CurrentCultureIgnoreCase),
            "STOCK_ASC" => query.OrderBy(b => b.StockQuantity).ThenBy(b => b.Title, StringComparer.CurrentCultureIgnoreCase),
            _ => query.OrderBy(b => b.Id, StringComparer.OrdinalIgnoreCase)
        };

        return query.ToList();
    }

    public string GenerateNewId()
    {
        var ids = GetAll().Select(b => b.Id);
        return GenerateNextId(ids, "SH", 3);
    }

    public Book Add(Book book)
    {
        Validate(book);
        var doc = LoadOrCreate(_paths.BooksFile, "DanhSachSach");
        var elements = doc.Root!.Elements("Sach").ToList();

        if (string.IsNullOrWhiteSpace(book.Id))
        {
            book.Id = GenerateNextId(elements.Select(x => Attr(x, "maSach")), "SH", 3);
        }
        else
        {
            book.Id = book.Id.Trim().ToUpperInvariant();
        }

        if (elements.Any(x => string.Equals(Attr(x, "maSach"), book.Id, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException($"Mã sách '{book.Id}' đã tồn tại trong Sach.xml. Vui lòng nhập mã sách khác.");

        if (!string.IsNullOrWhiteSpace(book.ISBN) &&
            elements.Any(x => string.Equals(Attr(x, "isbn"), book.ISBN.Trim(), StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException($"Mã ISBN '{book.ISBN}' đã tồn tại trong kho.");

        if (string.IsNullOrWhiteSpace(book.Author) && !string.IsNullOrWhiteSpace(book.AuthorId))
        {
            var authors = LoadAuthorNameMap();
            if (authors.TryGetValue(book.AuthorId, out string? name))
                book.Author = name;
        }

        doc.Root!.Add(MapToElement(book));
        SaveDocument(doc, _paths.BooksFile);
        return book;
    }

    public void Update(Book book)
    {
        Validate(book);
        var doc = LoadOrCreate(_paths.BooksFile, "DanhSachSach");
        var elements = doc.Root!.Elements("Sach").ToList();

        var existing = elements.FirstOrDefault(x => string.Equals(Attr(x, "maSach"), book.Id.Trim(), StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"Không tìm thấy sách mã '{book.Id}'.");

        if (!string.IsNullOrWhiteSpace(book.ISBN) &&
            elements.Any(x => !ReferenceEquals(x, existing) &&
                              string.Equals(Attr(x, "isbn"), book.ISBN.Trim(), StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException($"Mã ISBN '{book.ISBN}' đã thuộc về một đầu sách khác.");

        existing.SetAttributeValue("isbn", book.ISBN.Trim());
        existing.SetAttributeValue("maTacGia", book.AuthorId.Trim());
        existing.SetAttributeValue("maTheLoai", book.CategoryId.Trim());
        existing.SetAttributeValue("maNXB", book.PublisherId.Trim());
        existing.SetAttributeValue("trangThai", book.Status);

        existing.SetElementValue("TenSach", book.Title.Trim());
        existing.SetElementValue("NamXuatBan", book.PublishYear);
        existing.SetElementValue("GiaNhap", FormatDecimal(book.ImportPrice));
        existing.SetElementValue("GiaBan", FormatDecimal(book.SalePrice));
        existing.SetElementValue("SoLuongTon", book.StockQuantity);
        existing.SetElementValue("TonToiThieu", book.MinStockLevel);
        existing.SetElementValue("KeSach", book.ShelfLocation.Trim());
        existing.SetElementValue("MoTa", book.Description.Trim());

        SaveDocument(doc, _paths.BooksFile);
    }

    public void Delete(string id, InvoiceService invoiceService, ImportService importService)
    {
        bool usedInInvoice = invoiceService.GetAll().Any(inv => inv.Items.Any(it => string.Equals(it.BookId, id, StringComparison.OrdinalIgnoreCase)));
        bool usedInImport = importService.GetAll().Any(imp => imp.Items.Any(it => string.Equals(it.BookId, id, StringComparison.OrdinalIgnoreCase)));

        if (usedInInvoice || usedInImport)
        {
            throw new InvalidOperationException(
                "Không thể xóa sách này vì đã có lịch sử trong HoaDon.xml hoặc PhieuNhap.xml. Bạn có thể chuyển trạng thái sang 'Ngừng bán'.");
        }

        var doc = LoadOrCreate(_paths.BooksFile, "DanhSachSach");
        var existing = doc.Root!.Elements("Sach")
            .FirstOrDefault(x => string.Equals(Attr(x, "maSach"), id, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"Không tìm thấy sách mã '{id}'.");

        existing.Remove();
        SaveDocument(doc, _paths.BooksFile);
    }

    public void AdjustStock(string bookId, int delta, decimal? updatedImportPrice = null)
    {
        var doc = LoadOrCreate(_paths.BooksFile, "DanhSachSach");
        var existing = doc.Root!.Elements("Sach")
            .FirstOrDefault(x => string.Equals(Attr(x, "maSach"), bookId, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"Không tìm thấy sách mã '{bookId}'.");

        int currentQty = ElemInt(existing, "SoLuongTon");
        int newQty = currentQty + delta;
        if (newQty < 0)
            throw new InvalidOperationException($"Sách '{Elem(existing, "TenSach")}' không đủ tồn kho (còn {currentQty}, cần trừ {-delta}).");

        existing.SetElementValue("SoLuongTon", newQty);
        if (updatedImportPrice.HasValue && updatedImportPrice.Value > 0)
        {
            existing.SetElementValue("GiaNhap", FormatDecimal(updatedImportPrice.Value));
        }

        SaveDocument(doc, _paths.BooksFile);
    }

    public void ExportBooksToXml(string targetFilePath, IEnumerable<Book> books, Dictionary<string, string> categoryNames, Dictionary<string, string> publisherNames)
    {
        var doc = new XDocument(
            new XDeclaration("1.0", "utf-8", "yes"),
            new XElement("XuatDanhMucSachHAEGIN",
                new XAttribute("ngayXuat", FormatDateTime(DateTime.Now)),
                new XAttribute("tongDauSach", books.Count()),
                books.Select(b =>
                {
                    var el = MapToElement(b);
                    el.Add(new XElement("TenTacGia", b.Author));
                    el.Add(new XElement("TenTheLoai", categoryNames.GetValueOrDefault(b.CategoryId, "")));
                    el.Add(new XElement("TenNXB", publisherNames.GetValueOrDefault(b.PublisherId, "")));
                    return el;
                })
            )
        );
        SaveDocument(doc, targetFilePath);
    }

    public void ExportBooksToCsv(string targetFilePath, IEnumerable<Book> books, Dictionary<string, string> categoryNames, Dictionary<string, string> publisherNames)
    {
        var sb = new StringBuilder();
        sb.AppendLine("MaSach,ISBN,TenSach,MaTacGia,TacGia,TheLoai,NhaXuatBan,NamXB,GiaNhap,GiaBan,TonKho,KeSach,TrangThai");
        foreach (var b in books)
        {
            sb.AppendLine(string.Join(",",
                FormatHelper.EscapeCsv(b.Id),
                FormatHelper.EscapeCsv(b.ISBN),
                FormatHelper.EscapeCsv(b.Title),
                FormatHelper.EscapeCsv(b.AuthorId),
                FormatHelper.EscapeCsv(b.Author),
                FormatHelper.EscapeCsv(categoryNames.GetValueOrDefault(b.CategoryId, b.CategoryId)),
                FormatHelper.EscapeCsv(publisherNames.GetValueOrDefault(b.PublisherId, b.PublisherId)),
                b.PublishYear,
                FormatDecimal(b.ImportPrice),
                FormatDecimal(b.SalePrice),
                b.StockQuantity,
                FormatHelper.EscapeCsv(b.ShelfLocation),
                FormatHelper.EscapeCsv(b.StatusDisplay)
            ));
        }
        File.WriteAllText(targetFilePath, sb.ToString(), new UTF8Encoding(true));
    }

    private Dictionary<string, string> LoadAuthorNameMap()
    {
        var doc = LoadOrCreate(_paths.AuthorsFile, "DanhSachTacGia");
        return doc.Root!
            .Elements("TacGia")
            .ToDictionary(
                x => Attr(x, "maTacGia"),
                x => Elem(x, "TenTacGia"),
                StringComparer.OrdinalIgnoreCase);
    }

    private static void Validate(Book book)
    {
        if (string.IsNullOrWhiteSpace(book.Title))
            throw new ArgumentException("Tên sách không được để trống.");
        if (string.IsNullOrWhiteSpace(book.AuthorId))
            throw new ArgumentException("Vui lòng chọn tác giả (liên kết từ TacGia.xml).");
        if (string.IsNullOrWhiteSpace(book.CategoryId))
            throw new ArgumentException("Vui lòng chọn thể loại sách (liên kết từ TheLoai.xml).");
        if (string.IsNullOrWhiteSpace(book.PublisherId))
            throw new ArgumentException("Vui lòng chọn nhà xuất bản.");
        if (book.PublishYear < 1900 || book.PublishYear > DateTime.Now.Year + 1)
            throw new ArgumentException("Năm xuất bản không hợp lệ.");
        if (book.ImportPrice < 0)
            throw new ArgumentException("Giá nhập không được âm.");
        if (book.SalePrice < 0)
            throw new ArgumentException("Giá bán không được âm.");
        if (book.StockQuantity < 0)
            throw new ArgumentException("Số lượng tồn kho không được âm.");
        if (book.MinStockLevel < 0)
            throw new ArgumentException("Ngưỡng cảnh báo tồn kho không được âm.");
    }

    private static Book MapFromElement(XElement el, Dictionary<string, string> authorNames)
    {
        string authorId = Attr(el, "maTacGia");
        return new Book
        {
            Id = Attr(el, "maSach"),
            ISBN = Attr(el, "isbn"),
            AuthorId = authorId,
            Author = authorNames.TryGetValue(authorId, out var name) ? name : authorId,
            CategoryId = Attr(el, "maTheLoai"),
            PublisherId = Attr(el, "maNXB"),
            Status = Attr(el, "trangThai", "DangBan"),
            Title = Elem(el, "TenSach"),
            PublishYear = ElemInt(el, "NamXuatBan", DateTime.Now.Year),
            ImportPrice = ElemDecimal(el, "GiaNhap"),
            SalePrice = ElemDecimal(el, "GiaBan"),
            StockQuantity = ElemInt(el, "SoLuongTon"),
            MinStockLevel = ElemInt(el, "TonToiThieu", 5),
            ShelfLocation = Elem(el, "KeSach"),
            Description = Elem(el, "MoTa")
        };
    }

    private static XElement MapToElement(Book b) => new("Sach",
        new XAttribute("maSach", b.Id.Trim()),
        new XAttribute("isbn", b.ISBN.Trim()),
        new XAttribute("maTacGia", b.AuthorId.Trim()),
        new XAttribute("maTheLoai", b.CategoryId.Trim()),
        new XAttribute("maNXB", b.PublisherId.Trim()),
        new XAttribute("trangThai", string.IsNullOrWhiteSpace(b.Status) ? "DangBan" : b.Status),
        new XElement("TenSach", b.Title.Trim()),
        new XElement("NamXuatBan", b.PublishYear),
        new XElement("GiaNhap", FormatDecimal(b.ImportPrice)),
        new XElement("GiaBan", FormatDecimal(b.SalePrice)),
        new XElement("SoLuongTon", b.StockQuantity),
        new XElement("TonToiThieu", b.MinStockLevel),
        new XElement("KeSach", b.ShelfLocation.Trim()),
        new XElement("MoTa", b.Description.Trim())
    );
}
