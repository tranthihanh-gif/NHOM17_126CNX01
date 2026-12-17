namespace HaeginBookstore.Utils;

public class XmlDataPaths
{
    public string DataDirectory { get; }

    public string BooksFile => Path.Combine(DataDirectory, "Sach.xml");
    public string AuthorsFile => Path.Combine(DataDirectory, "TacGia.xml");
    public string CategoriesFile => Path.Combine(DataDirectory, "TheLoai.xml");
    public string CustomersFile => Path.Combine(DataDirectory, "KhachHang.xml");
    public string ImportReceiptsFile => Path.Combine(DataDirectory, "PhieuNhap.xml");
    public string InvoicesFile => Path.Combine(DataDirectory, "HoaDon.xml");
    public string PublishersFile => Path.Combine(DataDirectory, "NhaXuatBan.xml");
    public string UsersFile => Path.Combine(DataDirectory, "TaiKhoan.xml");

    public IReadOnlyList<string> AllFiles => new[]
    {
        BooksFile,
        AuthorsFile,
        CategoriesFile,
        CustomersFile,
        ImportReceiptsFile,
        InvoicesFile,
        PublishersFile,
        UsersFile
    };

    public XmlDataPaths(string? customDirectory = null)
    {
        DataDirectory = !string.IsNullOrWhiteSpace(customDirectory)
            ? customDirectory
            : ResolveDefaultDataDirectory();

        Directory.CreateDirectory(DataDirectory);
    }

    private static string ResolveDefaultDataDirectory()
    {
        // Khi chạy từ Visual Studio / dotnet run (bin/Debug/net10.0-windows), ưu tiên thư mục Data trong project gốc
        // để dữ liệu thay đổi luôn lưu bền vững vào tệp XML của dự án và đồng bộ khi build.
        var current = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
        for (int i = 0; i < 6 && current != null; i++)
        {
            string csprojPath = Path.Combine(current.FullName, "HaeginBookstore.csproj");
            if (File.Exists(csprojPath))
            {
                return Path.Combine(current.FullName, "Data");
            }
            current = current.Parent;
        }

        // Khi chạy bản build đóng gói độc lập
        return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data");
    }
}
