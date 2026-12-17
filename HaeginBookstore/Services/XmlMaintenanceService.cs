using System.Xml.Linq;
using HaeginBookstore.Models;
using HaeginBookstore.Utils;

namespace HaeginBookstore.Services;

public class XmlMaintenanceService
{
    private static readonly Dictionary<string, string> ExpectedRoots = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Sach.xml"] = "DanhSachSach",
        ["TacGia.xml"] = "DanhSachTacGia",
        ["TheLoai.xml"] = "DanhSachTheLoai",
        ["KhachHang.xml"] = "DanhSachKhachHang",
        ["PhieuNhap.xml"] = "DanhSachPhieuNhap",
        ["HoaDon.xml"] = "DanhSachHoaDon",
        ["NhaXuatBan.xml"] = "DanhSachNXB",
        ["TaiKhoan.xml"] = "DanhSachTaiKhoan"
    };

    private readonly XmlDataPaths _paths;

    public XmlMaintenanceService(XmlDataPaths paths)
    {
        _paths = paths;
    }

    public List<XmlFileHealthInfo> InspectAllFiles()
    {
        var results = new List<XmlFileHealthInfo>();

        foreach (string path in _paths.AllFiles)
        {
            var info = new XmlFileHealthInfo
            {
                FileName = Path.GetFileName(path),
                FullPath = path,
                Exists = File.Exists(path)
            };

            if (!info.Exists)
            {
                info.IsWellFormed = false;
                info.Message = "Tệp chưa tồn tại";
                results.Add(info);
                continue;
            }

            try
            {
                var fi = new FileInfo(path);
                info.SizeBytes = fi.Length;
                info.LastModified = fi.LastWriteTime;

                var doc = XDocument.Load(path);
                string actualRoot = doc.Root?.Name.LocalName ?? "";
                bool rootMatches = !ExpectedRoots.TryGetValue(info.FileName, out var expectedRoot) ||
                                   string.Equals(actualRoot, expectedRoot, StringComparison.Ordinal);

                info.IsWellFormed = doc.Root != null && rootMatches;
                info.RecordCount = doc.Root?.Elements().Count() ?? 0;
                info.Message = info.IsWellFormed
                    ? $"Hợp lệ (Root: <{actualRoot}>)"
                    : $"Sai phần tử gốc: <{actualRoot}> (kỳ vọng <{expectedRoot}>)";
            }
            catch (Exception ex)
            {
                info.IsWellFormed = false;
                info.Message = $"Lỗi XML: {ex.Message}";
            }

            results.Add(info);
        }

        return results;
    }

    public string ReadRawXml(string filePath)
    {
        if (!File.Exists(filePath))
            return "<!-- Tệp XML chưa tồn tại -->";

        var doc = XDocument.Load(filePath);
        return (doc.Declaration != null ? doc.Declaration + Environment.NewLine : "") + doc.ToString();
    }

    public string BackupToDirectory(string parentDirectory)
    {
        if (string.IsNullOrWhiteSpace(parentDirectory))
            throw new ArgumentException("Vui lòng chọn thư mục sao lưu.");

        string backupFolder = Path.Combine(parentDirectory, $"HaeginBackup_{DateTime.Now:yyyyMMdd_HHmmss}");
        Directory.CreateDirectory(backupFolder);

        int count = 0;
        foreach (string file in _paths.AllFiles)
        {
            if (File.Exists(file))
            {
                File.Copy(file, Path.Combine(backupFolder, Path.GetFileName(file)), overwrite: true);
                count++;
            }
        }

        var manifest = new XDocument(
            new XDeclaration("1.0", "utf-8", "yes"),
            new XElement("BackupManifest",
                new XAttribute("store", "HAEGIN"),
                new XAttribute("createdAt", DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss")),
                new XAttribute("fileCount", count)
            )
        );
        manifest.Save(Path.Combine(backupFolder, "BackupManifest.xml"));

        return backupFolder;
    }

    public int RestoreFromDirectory(string backupFolder)
    {
        if (string.IsNullOrWhiteSpace(backupFolder) || !Directory.Exists(backupFolder))
            throw new DirectoryNotFoundException("Thư mục sao lưu không tồn tại.");

        var validFiles = new List<(string source, string target)>();

        foreach (string targetFile in _paths.AllFiles)
        {
            string sourceFile = Path.Combine(backupFolder, Path.GetFileName(targetFile));
            if (File.Exists(sourceFile))
            {
                // Kiểm tra tính hợp lệ XML và đúng phần tử gốc trước khi ghi đè
                var doc = XDocument.Load(sourceFile);
                string fileName = Path.GetFileName(sourceFile);
                if (doc.Root == null)
                    throw new InvalidOperationException($"Tệp sao lưu '{fileName}' không có phần tử gốc hợp lệ.");
                if (ExpectedRoots.TryGetValue(fileName, out var expectedRoot) &&
                    !string.Equals(doc.Root.Name.LocalName, expectedRoot, StringComparison.Ordinal))
                    throw new InvalidOperationException($"Tệp sao lưu '{fileName}' sai cấu trúc gốc (kỳ vọng <{expectedRoot}>).");

                validFiles.Add((sourceFile, targetFile));
            }
        }

        if (validFiles.Count == 0)
            throw new InvalidOperationException("Không tìm thấy tệp dữ liệu XML nào của Nhà sách HAEGIN trong thư mục đã chọn.");

        foreach (var (source, target) in validFiles)
        {
            File.Copy(source, target, overwrite: true);
        }

        return validFiles.Count;
    }
}
