using System.Xml.Linq;
using HaeginBookstore.Models;
using HaeginBookstore.Utils;

namespace HaeginBookstore.Services;

public class AuthorService : XmlRepositoryBase
{
    private readonly XmlDataPaths _paths;

    public AuthorService(XmlDataPaths paths)
    {
        _paths = paths;
    }

    public List<Author> GetAll()
    {
        var doc = LoadOrCreate(_paths.AuthorsFile, "DanhSachTacGia");
        return doc.Root!
            .Elements("TacGia")
            .Select(MapFromElement)
            .OrderBy(a => a.Id, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public Author? GetById(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return null;
        var doc = LoadOrCreate(_paths.AuthorsFile, "DanhSachTacGia");
        var el = doc.Root!
            .Elements("TacGia")
            .FirstOrDefault(x => string.Equals(Attr(x, "maTacGia"), id.Trim(), StringComparison.OrdinalIgnoreCase));
        return el == null ? null : MapFromElement(el);
    }

    public List<Author> Search(string? keyword)
    {
        string kw = (keyword ?? string.Empty).Trim();
        var doc = LoadOrCreate(_paths.AuthorsFile, "DanhSachTacGia");
        IEnumerable<Author> query = doc.Root!.Elements("TacGia").Select(MapFromElement);

        if (!string.IsNullOrWhiteSpace(kw))
        {
            query = query.Where(a =>
                a.Id.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                a.FullName.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                a.Nationality.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                a.Biography.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                a.BirthYear.ToString().Contains(kw, StringComparison.OrdinalIgnoreCase));
        }

        return query.OrderBy(a => a.Id, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public string GenerateNewId()
    {
        var ids = GetAll().Select(a => a.Id);
        return GenerateNextId(ids, "TG", 2);
    }

    public Author Add(Author author)
    {
        Validate(author);
        var doc = LoadOrCreate(_paths.AuthorsFile, "DanhSachTacGia");
        var elements = doc.Root!.Elements("TacGia").ToList();

        if (string.IsNullOrWhiteSpace(author.Id))
        {
            author.Id = GenerateNextId(elements.Select(x => Attr(x, "maTacGia")), "TG", 2);
        }
        else
        {
            author.Id = author.Id.Trim().ToUpperInvariant();
        }

        if (elements.Any(x => string.Equals(Attr(x, "maTacGia"), author.Id, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException($"Mã tác giả '{author.Id}' đã tồn tại trong TacGia.xml.");

        if (elements.Any(x => string.Equals(Elem(x, "TenTacGia").Trim(), author.FullName.Trim(), StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException($"Tác giả '{author.FullName}' đã tồn tại.");

        doc.Root!.Add(MapToElement(author));
        SaveDocument(doc, _paths.AuthorsFile);
        return author;
    }

    public void Update(Author author)
    {
        Validate(author);
        var doc = LoadOrCreate(_paths.AuthorsFile, "DanhSachTacGia");
        var elements = doc.Root!.Elements("TacGia").ToList();

        var existing = elements.FirstOrDefault(x => string.Equals(Attr(x, "maTacGia"), author.Id, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"Không tìm thấy tác giả mã '{author.Id}'.");

        if (elements.Any(x => !ReferenceEquals(x, existing) &&
                              string.Equals(Elem(x, "TenTacGia").Trim(), author.FullName.Trim(), StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException($"Tên tác giả '{author.FullName}' đã tồn tại.");

        existing.SetElementValue("TenTacGia", author.FullName.Trim());
        existing.SetElementValue("QuocTich", author.Nationality.Trim());
        existing.SetElementValue("NamSinh", author.BirthYear);
        existing.SetElementValue("TieuSu", author.Biography.Trim());

        SaveDocument(doc, _paths.AuthorsFile);
    }

    public void Delete(string id, BookService bookService)
    {
        int linkedBooks = bookService.GetAll().Count(b => string.Equals(b.AuthorId, id, StringComparison.OrdinalIgnoreCase));
        if (linkedBooks > 0)
            throw new InvalidOperationException($"Không thể xóa tác giả vì đang có {linkedBooks} đầu sách liên kết trong Sach.xml.");

        var doc = LoadOrCreate(_paths.AuthorsFile, "DanhSachTacGia");
        var existing = doc.Root!.Elements("TacGia")
            .FirstOrDefault(x => string.Equals(Attr(x, "maTacGia"), id, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"Không tìm thấy tác giả '{id}'.");

        existing.Remove();
        SaveDocument(doc, _paths.AuthorsFile);
    }

    private static void Validate(Author author)
    {
        if (string.IsNullOrWhiteSpace(author.FullName))
            throw new ArgumentException("Tên tác giả không được để trống.");
        if (author.BirthYear < 1000 || author.BirthYear > DateTime.Now.Year)
            throw new ArgumentException("Năm sinh tác giả không hợp lệ.");
    }

    private static Author MapFromElement(XElement el) => new()
    {
        Id = Attr(el, "maTacGia"),
        FullName = Elem(el, "TenTacGia"),
        Nationality = Elem(el, "QuocTich"),
        BirthYear = ElemInt(el, "NamSinh", 1980),
        Biography = Elem(el, "TieuSu")
    };

    private static XElement MapToElement(Author a) => new("TacGia",
        new XAttribute("maTacGia", a.Id.Trim()),
        new XElement("TenTacGia", a.FullName.Trim()),
        new XElement("QuocTich", a.Nationality.Trim()),
        new XElement("NamSinh", a.BirthYear),
        new XElement("TieuSu", a.Biography.Trim())
    );
}
