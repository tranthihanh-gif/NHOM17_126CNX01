using System.Xml.Linq;
using HaeginBookstore.Models;
using HaeginBookstore.Utils;

namespace HaeginBookstore.Services;

public class CategoryService : XmlRepositoryBase
{
    private readonly XmlDataPaths _paths;

    public CategoryService(XmlDataPaths paths)
    {
        _paths = paths;
    }

    public List<Category> GetAll()
    {
        var doc = LoadOrCreate(_paths.CategoriesFile, "DanhSachTheLoai");
        return doc.Root!
            .Elements("TheLoai")
            .Select(MapFromElement)
            .OrderBy(c => c.Id, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public Category? GetById(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return null;
        var doc = LoadOrCreate(_paths.CategoriesFile, "DanhSachTheLoai");
        var el = doc.Root!
            .Elements("TheLoai")
            .FirstOrDefault(x => string.Equals(Attr(x, "maTheLoai"), id.Trim(), StringComparison.OrdinalIgnoreCase));
        return el == null ? null : MapFromElement(el);
    }

    public List<Category> Search(string? keyword)
    {
        string kw = (keyword ?? string.Empty).Trim();
        var doc = LoadOrCreate(_paths.CategoriesFile, "DanhSachTheLoai");
        IEnumerable<Category> query = doc.Root!.Elements("TheLoai").Select(MapFromElement);

        if (!string.IsNullOrWhiteSpace(kw))
        {
            query = query.Where(c =>
                c.Id.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                c.Name.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                c.Description.Contains(kw, StringComparison.OrdinalIgnoreCase));
        }

        return query.OrderBy(c => c.Id, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public string GenerateNewId()
    {
        var ids = GetAll().Select(c => c.Id);
        return GenerateNextId(ids, "TL", 2);
    }

    public Category Add(Category category)
    {
        Validate(category);
        var doc = LoadOrCreate(_paths.CategoriesFile, "DanhSachTheLoai");
        var elements = doc.Root!.Elements("TheLoai").ToList();

        if (string.IsNullOrWhiteSpace(category.Id))
        {
            category.Id = GenerateNextId(elements.Select(x => Attr(x, "maTheLoai")), "TL", 2);
        }
        else
        {
            category.Id = category.Id.Trim().ToUpperInvariant();
        }

        if (elements.Any(x => string.Equals(Attr(x, "maTheLoai"), category.Id, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException($"Mã thể loại '{category.Id}' đã tồn tại trong TheLoai.xml.");

        if (elements.Any(x => string.Equals(Elem(x, "TenTheLoai").Trim(), category.Name.Trim(), StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException($"Tên thể loại '{category.Name}' đã tồn tại.");

        doc.Root!.Add(MapToElement(category));
        SaveDocument(doc, _paths.CategoriesFile);
        return category;
    }

    public void Update(Category category)
    {
        Validate(category);
        var doc = LoadOrCreate(_paths.CategoriesFile, "DanhSachTheLoai");
        var elements = doc.Root!.Elements("TheLoai").ToList();

        var existing = elements.FirstOrDefault(x => string.Equals(Attr(x, "maTheLoai"), category.Id, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"Không tìm thấy thể loại '{category.Id}'.");

        if (elements.Any(x => !ReferenceEquals(x, existing) &&
                              string.Equals(Elem(x, "TenTheLoai").Trim(), category.Name.Trim(), StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException($"Tên thể loại '{category.Name}' đã được sử dụng.");

        existing.SetAttributeValue("hoatDong", category.IsActive.ToString().ToLowerInvariant());
        existing.SetElementValue("TenTheLoai", category.Name.Trim());
        existing.SetElementValue("MoTa", category.Description.Trim());

        SaveDocument(doc, _paths.CategoriesFile);
    }

    public void Delete(string id, BookService bookService)
    {
        int linkedBooks = bookService.GetAll().Count(b => string.Equals(b.CategoryId, id, StringComparison.OrdinalIgnoreCase));
        if (linkedBooks > 0)
            throw new InvalidOperationException($"Không thể xóa thể loại này vì đang có {linkedBooks} đầu sách thuộc thể loại trong Sach.xml.");

        var doc = LoadOrCreate(_paths.CategoriesFile, "DanhSachTheLoai");
        var existing = doc.Root!.Elements("TheLoai")
            .FirstOrDefault(x => string.Equals(Attr(x, "maTheLoai"), id, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"Không tìm thấy thể loại '{id}'.");

        existing.Remove();
        SaveDocument(doc, _paths.CategoriesFile);
    }

    private static void Validate(Category category)
    {
        if (string.IsNullOrWhiteSpace(category.Name))
            throw new ArgumentException("Tên thể loại không được để trống.");
    }

    private static Category MapFromElement(XElement el) => new()
    {
        Id = Attr(el, "maTheLoai"),
        IsActive = AttrBool(el, "hoatDong", true),
        Name = Elem(el, "TenTheLoai"),
        Description = Elem(el, "MoTa")
    };

    private static XElement MapToElement(Category c) => new("TheLoai",
        new XAttribute("maTheLoai", c.Id.Trim()),
        new XAttribute("hoatDong", c.IsActive.ToString().ToLowerInvariant()),
        new XElement("TenTheLoai", c.Name.Trim()),
        new XElement("MoTa", c.Description.Trim())
    );
}
