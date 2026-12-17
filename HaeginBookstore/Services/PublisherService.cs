using System.Xml.Linq;
using HaeginBookstore.Models;
using HaeginBookstore.Utils;

namespace HaeginBookstore.Services;

public class PublisherService : XmlRepositoryBase
{
    private readonly XmlDataPaths _paths;

    public PublisherService(XmlDataPaths paths)
    {
        _paths = paths;
    }

    public List<Publisher> GetAll()
    {
        var doc = LoadOrCreate(_paths.PublishersFile, "DanhSachNXB");
        return doc.Root!
            .Elements("NhaXuatBan")
            .Select(MapFromElement)
            .OrderBy(p => p.Id, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public Publisher? GetById(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return null;
        var doc = LoadOrCreate(_paths.PublishersFile, "DanhSachNXB");
        var el = doc.Root!
            .Elements("NhaXuatBan")
            .FirstOrDefault(x => string.Equals(Attr(x, "maNXB"), id.Trim(), StringComparison.OrdinalIgnoreCase));
        return el == null ? null : MapFromElement(el);
    }

    public string GenerateNewId()
    {
        var ids = GetAll().Select(p => p.Id);
        return GenerateNextId(ids, "NXB", 2);
    }

    public Publisher Add(Publisher publisher)
    {
        Validate(publisher);
        var doc = LoadOrCreate(_paths.PublishersFile, "DanhSachNXB");
        var elements = doc.Root!.Elements("NhaXuatBan").ToList();

        if (string.IsNullOrWhiteSpace(publisher.Id))
        {
            publisher.Id = GenerateNextId(elements.Select(x => Attr(x, "maNXB")), "NXB", 2);
        }
        else
        {
            publisher.Id = publisher.Id.Trim().ToUpperInvariant();
        }

        if (elements.Any(x => string.Equals(Attr(x, "maNXB"), publisher.Id, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException($"Mã nhà xuất bản '{publisher.Id}' đã tồn tại.");

        if (elements.Any(x => string.Equals(Elem(x, "TenNXB").Trim(), publisher.Name.Trim(), StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException($"Tên nhà xuất bản '{publisher.Name}' đã tồn tại.");

        doc.Root!.Add(MapToElement(publisher));
        SaveDocument(doc, _paths.PublishersFile);
        return publisher;
    }

    public void Update(Publisher publisher)
    {
        Validate(publisher);
        var doc = LoadOrCreate(_paths.PublishersFile, "DanhSachNXB");
        var elements = doc.Root!.Elements("NhaXuatBan").ToList();

        var existing = elements.FirstOrDefault(x => string.Equals(Attr(x, "maNXB"), publisher.Id, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"Không tìm thấy nhà xuất bản '{publisher.Id}'.");

        if (elements.Any(x => !ReferenceEquals(x, existing) &&
                              string.Equals(Elem(x, "TenNXB").Trim(), publisher.Name.Trim(), StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException($"Tên nhà xuất bản '{publisher.Name}' đã được sử dụng.");

        existing.SetElementValue("TenNXB", publisher.Name.Trim());
        existing.SetElementValue("DienThoai", publisher.Phone.Trim());
        existing.SetElementValue("Email", publisher.Email.Trim());
        existing.SetElementValue("DiaChi", publisher.Address.Trim());

        SaveDocument(doc, _paths.PublishersFile);
    }

    public void Delete(string id, BookService bookService, ImportService importService)
    {
        int linkedBooks = bookService.GetAll().Count(b => string.Equals(b.PublisherId, id, StringComparison.OrdinalIgnoreCase));
        if (linkedBooks > 0)
            throw new InvalidOperationException($"Không thể xóa nhà xuất bản vì đang có {linkedBooks} đầu sách liên kết.");

        int linkedImports = importService.GetAll().Count(i => string.Equals(i.PublisherId, id, StringComparison.OrdinalIgnoreCase));
        if (linkedImports > 0)
            throw new InvalidOperationException($"Không thể xóa nhà xuất bản vì đã phát sinh {linkedImports} phiếu nhập kho.");

        var doc = LoadOrCreate(_paths.PublishersFile, "DanhSachNXB");
        var existing = doc.Root!.Elements("NhaXuatBan")
            .FirstOrDefault(x => string.Equals(Attr(x, "maNXB"), id, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"Không tìm thấy nhà xuất bản '{id}'.");

        existing.Remove();
        SaveDocument(doc, _paths.PublishersFile);
    }

    private static void Validate(Publisher publisher)
    {
        if (string.IsNullOrWhiteSpace(publisher.Name))
            throw new ArgumentException("Tên nhà xuất bản không được để trống.");
    }

    private static Publisher MapFromElement(XElement el) => new()
    {
        Id = Attr(el, "maNXB"),
        Name = Elem(el, "TenNXB"),
        Phone = Elem(el, "DienThoai"),
        Email = Elem(el, "Email"),
        Address = Elem(el, "DiaChi")
    };

    private static XElement MapToElement(Publisher p) => new("NhaXuatBan",
        new XAttribute("maNXB", p.Id.Trim()),
        new XElement("TenNXB", p.Name.Trim()),
        new XElement("DienThoai", p.Phone.Trim()),
        new XElement("Email", p.Email.Trim()),
        new XElement("DiaChi", p.Address.Trim())
    );
}
