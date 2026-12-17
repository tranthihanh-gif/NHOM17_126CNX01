using System.Globalization;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace HaeginBookstore.Services;

public abstract class XmlRepositoryBase
{
    private static readonly object FileLock = new();

    /// <summary>
    /// Ghi nhận các tệp XML lỗi cú pháp đã được tự động sao lưu và khôi phục khi khởi động/đọc.
    /// </summary>
    public static List<string> RecoveryLogs { get; } = new();

    protected XDocument LoadOrCreate(string filePath, string rootName)
    {
        lock (FileLock)
        {
            string? dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            if (!File.Exists(filePath))
            {
                return CreateEmptyDocument(filePath, rootName);
            }

            try
            {
                var doc = XDocument.Load(filePath);
                if (doc.Root == null || !string.Equals(doc.Root.Name.LocalName, rootName, StringComparison.Ordinal))
                {
                    throw new XmlException($"Phần tử gốc không hợp lệ (kỳ vọng <{rootName}>).");
                }
                return doc;
            }
            catch (Exception ex) when (ex is XmlException || ex is IOException)
            {
                // Sao lưu tệp XML bị lỗi để không mất dữ liệu gốc, sau đó tái tạo tệp XML hợp lệ
                try
                {
                    string backupPath = $"{filePath}.corrupt_{DateTime.Now:yyyyMMdd_HHmmss}.bak";
                    File.Copy(filePath, backupPath, overwrite: true);
                    RecoveryLogs.Add($"Tệp '{Path.GetFileName(filePath)}' không hợp lệ ({ex.Message}). Đã sao lưu vào '{Path.GetFileName(backupPath)}' và tái tạo tệp mới.");
                }
                catch
                {
                    RecoveryLogs.Add($"Tệp '{Path.GetFileName(filePath)}' không hợp lệ ({ex.Message}). Đã tái tạo tệp XML chuẩn.");
                }

                return CreateEmptyDocument(filePath, rootName);
            }
        }
    }

    private XDocument CreateEmptyDocument(string filePath, string rootName)
    {
        var doc = new XDocument(
            new XDeclaration("1.0", "utf-8", "yes"),
            new XElement(rootName,
                new XAttribute("nhaSach", "HAEGIN"),
                new XAttribute("capNhatLuc", DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss"))
            )
        );
        SaveDocument(doc, filePath);
        return doc;
    }

    protected void SaveDocument(XDocument doc, string filePath)
    {
        lock (FileLock)
        {
            string? dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            doc.Declaration ??= new XDeclaration("1.0", "utf-8", "yes");
            doc.Root?.SetAttributeValue("nhaSach", "HAEGIN");
            doc.Root?.SetAttributeValue("capNhatLuc", DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss"));

            string tempPath = filePath + ".tmp";
            using (var writer = new StreamWriter(tempPath, false, new UTF8Encoding(false)))
            {
                doc.Save(writer, SaveOptions.None);
            }
            File.Move(tempPath, filePath, overwrite: true);
        }
    }

    protected static string Attr(XElement el, string name, string defaultValue = "")
        => (string?)el.Attribute(name) ?? defaultValue;

    protected static string Elem(XElement el, string name, string defaultValue = "")
        => (string?)el.Element(name) ?? defaultValue;

    protected static int ElemInt(XElement el, string name, int defaultValue = 0)
        => int.TryParse((string?)el.Element(name), NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) ? v : defaultValue;

    protected static int AttrInt(XElement el, string name, int defaultValue = 0)
        => int.TryParse((string?)el.Attribute(name), NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) ? v : defaultValue;

    protected static decimal ElemDecimal(XElement el, string name, decimal defaultValue = 0m)
        => decimal.TryParse((string?)el.Element(name), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal v) ? v : defaultValue;

    protected static decimal AttrDecimal(XElement el, string name, decimal defaultValue = 0m)
        => decimal.TryParse((string?)el.Attribute(name), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal v) ? v : defaultValue;

    protected static bool AttrBool(XElement el, string name, bool defaultValue = true)
        => bool.TryParse((string?)el.Attribute(name), out bool v) ? v : defaultValue;

    protected static DateTime AttrDateTime(XElement el, string name)
        => DateTime.TryParse((string?)el.Attribute(name), CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dt)
            ? dt
            : DateTime.Now;

    protected static string FormatDecimal(decimal value)
        => value.ToString("0.##", CultureInfo.InvariantCulture);

    protected static string FormatDateTime(DateTime dt)
        => dt.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);

    protected static string GenerateNextId(IEnumerable<string> existingIds, string prefix, int padLength = 3)
    {
        int maxNum = 0;
        foreach (string id in existingIds)
        {
            if (id.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                string suffix = id[prefix.Length..];
                if (int.TryParse(suffix, out int n) && n > maxNum)
                {
                    maxNum = n;
                }
            }
        }
        return $"{prefix}{(maxNum + 1).ToString().PadLeft(padLength, '0')}";
    }
}
