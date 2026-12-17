using HaeginBookstore.Models;

namespace HaeginBookstore.Services;

public static class SampleDataSeeder
{
    public static void EnsureSampleData(ServiceContainer services)
    {
        if (!File.Exists(services.Paths.UsersFile) || services.Users.GetAll().Count == 0)
            SeedUsers(services);

        if (!File.Exists(services.Paths.AuthorsFile) || services.Authors.GetAll().Count == 0)
            SeedAuthors(services);

        if (!File.Exists(services.Paths.CategoriesFile) || services.Categories.GetAll().Count == 0)
            SeedCategories(services);

        if (!File.Exists(services.Paths.PublishersFile) || services.Publishers.GetAll().Count == 0)
            SeedPublishers(services);

        if (!File.Exists(services.Paths.BooksFile) || services.Books.GetAll().Count == 0)
            SeedBooks(services);

        if (!File.Exists(services.Paths.CustomersFile) || services.Customers.GetAll().Count == 0)
            SeedCustomers(services);

        if (!File.Exists(services.Paths.ImportReceiptsFile) || services.Imports.GetAll().Count == 0)
            SeedImportReceipts(services);

        if (!File.Exists(services.Paths.InvoicesFile) || services.Invoices.GetAll().Count == 0)
            SeedInvoices(services);
    }

    private static void SeedUsers(ServiceContainer s)
    {
        s.Users.Add(new User
        {
            Id = "NV01",
            Username = "admin",
            FullName = "Nguyễn Minh Quân",
            Role = "Admin",
            Phone = "0909123456",
            Email = "admin@haeginbooks.vn",
            IsActive = true,
            CreatedDate = DateTime.Now.AddMonths(-6)
        }, "admin123");

        s.Users.Add(new User
        {
            Id = "NV02",
            Username = "nv01",
            FullName = "Trần Thảo Vy",
            Role = "NhanVien",
            Phone = "0912345678",
            Email = "vy.tran@haeginbooks.vn",
            IsActive = true,
            CreatedDate = DateTime.Now.AddMonths(-4)
        }, "123456");

        s.Users.Add(new User
        {
            Id = "NV03",
            Username = "nv02",
            FullName = "Lê Hoàng Nam",
            Role = "NhanVien",
            Phone = "0987654321",
            Email = "nam.le@haeginbooks.vn",
            IsActive = true,
            CreatedDate = DateTime.Now.AddMonths(-2)
        }, "123456");
    }

    private static void SeedAuthors(ServiceContainer s)
    {
        var items = new[]
        {
            new Author { Id = "TG01", FullName = "Nguyễn Nhật Ánh", Nationality = "Việt Nam", BirthYear = 1955, Biography = "Nhà văn Việt Nam nổi tiếng với nhiều tác phẩm viết cho tuổi mới lớn." },
            new Author { Id = "TG02", FullName = "Tô Hoài", Nationality = "Việt Nam", BirthYear = 1920, Biography = "Nhà văn lớn của văn học hiện đại Việt Nam, tác giả Dế Mèn Phiêu Lưu Ký." },
            new Author { Id = "TG03", FullName = "Paulo Coelho", Nationality = "Brazil", BirthYear = 1947, Biography = "Tiểu thuyết gia người Brazil nổi tiếng toàn cầu với tác phẩm Nhà Giả Kim." },
            new Author { Id = "TG04", FullName = "Haruki Murakami", Nationality = "Nhật Bản", BirthYear = 1949, Biography = "Nhà văn đương đại hàng đầu Nhật Bản với phong cách hiện thực huyền ảo." },
            new Author { Id = "TG05", FullName = "José Mauro de Vasconcelos", Nationality = "Brazil", BirthYear = 1920, Biography = "Tác giả tiểu thuyết kinh điển Cây Cam Ngọt Của Tôi." },
            new Author { Id = "TG06", FullName = "Dale Carnegie", Nationality = "Hoa Kỳ", BirthYear = 1888, Biography = "Nhà văn và diễn giả nổi tiếng về nghệ thuật giao tiếp và phát triển bản thân." },
            new Author { Id = "TG07", FullName = "James Clear", Nationality = "Hoa Kỳ", BirthYear = 1986, Biography = "Chuyên gia về xây dựng thói quen và cải thiện hiệu suất cá nhân." },
            new Author { Id = "TG08", FullName = "Morgan Housel", Nationality = "Hoa Kỳ", BirthYear = 1984, Biography = "Tác giả chuyên về tài chính hành vi và quản trị tài sản cá nhân." },
            new Author { Id = "TG09", FullName = "Benjamin Graham", Nationality = "Hoa Kỳ", BirthYear = 1894, Biography = "Cha đẻ của trường phái đầu tư giá trị hiện đại." },
            new Author { Id = "TG10", FullName = "Jim Collins", Nationality = "Hoa Kỳ", BirthYear = 1958, Biography = "Nhà nghiên cứu quản trị doanh nghiệp và tác giả Từ Tốt Đến Vĩ Đại." },
            new Author { Id = "TG11", FullName = "Robert C. Martin", Nationality = "Hoa Kỳ", BirthYear = 1952, Biography = "Kỹ sư phần mềm nổi tiếng với bộ sách Clean Code và nguyên lý SOLID." },
            new Author { Id = "TG12", FullName = "TS. Phạm Văn Khoa", Nationality = "Việt Nam", BirthYear = 1978, Biography = "Giảng viên chuyên ngành Công nghệ phần mềm, C# và Công nghệ XML." },
            new Author { Id = "TG13", FullName = "Martin Kleppmann", Nationality = "Anh", BirthYear = 1983, Biography = "Nhà nghiên cứu hệ thống phân tán và kiến trúc dữ liệu quy mô lớn." },
            new Author { Id = "TG14", FullName = "Fujiko F. Fujio", Nationality = "Nhật Bản", BirthYear = 1933, Biography = "Họa sĩ manga huyền thoại, cha đẻ của bộ truyện tranh Doraemon." },
            new Author { Id = "TG15", FullName = "Gosho Aoyama", Nationality = "Nhật Bản", BirthYear = 1963, Biography = "Tác giả bộ truyện tranh trinh thám nổi tiếng Thám Tử Lừng Danh Conan." },
            new Author { Id = "TG16", FullName = "Yuval Noah Harari", Nationality = "Israel", BirthYear = 1976, Biography = "Sử gia và tác giả bộ sách bán chạy về lịch sử nhân loại Sapiens." },
            new Author { Id = "TG17", FullName = "Stephen Hawking", Nationality = "Anh", BirthYear = 1942, Biography = "Nhà vật lý lý thuyết và vũ trụ học kiệt xuất thế kỷ 20-21." }
        };
        foreach (var a in items) s.Authors.Add(a);
    }

    private static void SeedCategories(ServiceContainer s)
    {
        var items = new[]
        {
            new Category { Id = "TL01", Name = "Văn học Việt Nam", Description = "Tiểu thuyết, truyện ngắn, tản văn của các tác giả Việt Nam." },
            new Category { Id = "TL02", Name = "Văn học nước ngoài", Description = "Tác phẩm kinh điển và đương đại thế giới." },
            new Category { Id = "TL03", Name = "Kinh tế - Quản trị", Description = "Sách kinh doanh, đầu tư, marketing và quản trị doanh nghiệp." },
            new Category { Id = "TL04", Name = "Kỹ năng sống", Description = "Phát triển bản thân, tư duy và tâm lý ứng dụng." },
            new Category { Id = "TL05", Name = "Công nghệ thông tin", Description = "Lập trình, khoa học dữ liệu, kiến trúc phần mềm và XML." },
            new Category { Id = "TL06", Name = "Thiếu nhi", Description = "Truyện tranh, sách kiến thức và truyện cổ tích cho trẻ em." },
            new Category { Id = "TL07", Name = "Khoa học - Lịch sử", Description = "Khám phá vũ trụ, lịch sử văn minh và khoa học thường thức." }
        };
        foreach (var c in items) s.Categories.Add(c);
    }

    private static void SeedPublishers(ServiceContainer s)
    {
        var items = new[]
        {
            new Publisher { Id = "NXB01", Name = "NXB Trẻ", Phone = "02839316289", Email = "hopthubandoc@nxbtre.com.vn", Address = "161B Lý Chính Thắng, Quận 3, TP.HCM" },
            new Publisher { Id = "NXB02", Name = "NXB Kim Đồng", Phone = "02439434730", Email = "info@nxbkimdong.com.vn", Address = "55 Quang Trung, Hai Bà Trưng, Hà Nội" },
            new Publisher { Id = "NXB03", Name = "Nhã Nam", Phone = "02435146876", Email = "info@nhanam.vn", Address = "59 Đỗ Quang, Cầu Giấy, Hà Nội" },
            new Publisher { Id = "NXB04", Name = "NXB Tổng hợp TP.HCM", Phone = "02838225340", Email = "tonghop@nxbhcm.com.vn", Address = "62 Nguyễn Thị Minh Khai, Quận 1, TP.HCM" },
            new Publisher { Id = "NXB05", Name = "NXB Lao Động", Phone = "02438515380", Email = "nxblaodong@yahoo.com", Address = "175 Giảng Võ, Đống Đa, Hà Nội" },
            new Publisher { Id = "NXB06", Name = "NXB Thế Giới", Phone = "02438253841", Email = "thegioi@hn.vnn.vn", Address = "46 Trần Hưng Đạo, Hoàn Kiếm, Hà Nội" }
        };
        foreach (var p in items) s.Publishers.Add(p);
    }

    private static void SeedBooks(ServiceContainer s)
    {
        var items = new[]
        {
            new Book { Id = "SH001", ISBN = "978-604-1-19001-2", Title = "Cho Tôi Xin Một Vé Đi Tuổi Thơ", AuthorId = "TG01", CategoryId = "TL01", PublisherId = "NXB01", PublishYear = 2022, ImportPrice = 55000, SalePrice = 85000, StockQuantity = 42, MinStockLevel = 8, ShelfLocation = "Kệ A1", Description = "Tác phẩm nổi tiếng gợi nhớ ký ức tuổi thơ trong trẻo." },
            new Book { Id = "SH002", ISBN = "978-604-1-19002-9", Title = "Mắt Biếc", AuthorId = "TG01", CategoryId = "TL01", PublisherId = "NXB01", PublishYear = 2023, ImportPrice = 72000, SalePrice = 110000, StockQuantity = 28, MinStockLevel = 6, ShelfLocation = "Kệ A1", Description = "Câu chuyện tình đơn phương sâu lắng giữa Ngạn và Hà Lan." },
            new Book { Id = "SH003", ISBN = "978-604-1-19003-6", Title = "Dế Mèn Phiêu Lưu Ký", AuthorId = "TG02", CategoryId = "TL06", PublisherId = "NXB02", PublishYear = 2021, ImportPrice = 42000, SalePrice = 68000, StockQuantity = 35, MinStockLevel = 10, ShelfLocation = "Kệ F1", Description = "Tác phẩm thiếu nhi kinh điển của văn học Việt Nam." },
            new Book { Id = "SH004", ISBN = "978-604-3-22011-4", Title = "Nhà Giả Kim", AuthorId = "TG03", CategoryId = "TL02", PublisherId = "NXB03", PublishYear = 2023, ImportPrice = 52000, SalePrice = 79000, StockQuantity = 50, MinStockLevel = 10, ShelfLocation = "Kệ B1", Description = "Hành trình theo đuổi vận mệnh của chàng chăn cừu Santiago." },
            new Book { Id = "SH005", ISBN = "978-604-3-22012-1", Title = "Rừng Na Uy", AuthorId = "TG04", CategoryId = "TL02", PublisherId = "NXB03", PublishYear = 2022, ImportPrice = 95000, SalePrice = 148000, StockQuantity = 16, MinStockLevel = 5, ShelfLocation = "Kệ B2", Description = "Tiểu thuyết nổi tiếng khắc họa tuổi trẻ và nỗi cô đơn." },
            new Book { Id = "SH006", ISBN = "978-604-3-22013-8", Title = "Cây Cam Ngọt Của Tôi", AuthorId = "TG05", CategoryId = "TL02", PublisherId = "NXB03", PublishYear = 2023, ImportPrice = 68000, SalePrice = 108000, StockQuantity = 4, MinStockLevel = 8, ShelfLocation = "Kệ B1", Description = "Câu chuyện xúc động về cậu bé Zezé giàu trí tưởng tượng." },
            new Book { Id = "SH007", ISBN = "978-604-5-88001-1", Title = "Đắc Nhân Tâm", AuthorId = "TG06", CategoryId = "TL04", PublisherId = "NXB04", PublishYear = 2024, ImportPrice = 54000, SalePrice = 86000, StockQuantity = 60, MinStockLevel = 12, ShelfLocation = "Kệ D1", Description = "Nghệ thuật giao tiếp và thu phục lòng người." },
            new Book { Id = "SH008", ISBN = "978-604-5-88002-8", Title = "Thói Quen Nguyên Tử (Atomic Habits)", AuthorId = "TG07", CategoryId = "TL04", PublisherId = "NXB06", PublishYear = 2024, ImportPrice = 115000, SalePrice = 189000, StockQuantity = 24, MinStockLevel = 6, ShelfLocation = "Kệ D2", Description = "Phương pháp xây dựng thói quen tốt từ những thay đổi nhỏ." },
            new Book { Id = "SH009", ISBN = "978-604-7-51001-5", Title = "Tâm Lý Học Về Tiền", AuthorId = "TG08", CategoryId = "TL03", PublisherId = "NXB05", PublishYear = 2023, ImportPrice = 110000, SalePrice = 185000, StockQuantity = 19, MinStockLevel = 5, ShelfLocation = "Kệ C1", Description = "Những bài học vượt thời gian về tài chính cá nhân và đầu tư." },
            new Book { Id = "SH010", ISBN = "978-604-7-51002-2", Title = "Nhà Đầu Tư Thông Minh", AuthorId = "TG09", CategoryId = "TL03", PublisherId = "NXB06", PublishYear = 2022, ImportPrice = 165000, SalePrice = 245000, StockQuantity = 3, MinStockLevel = 5, ShelfLocation = "Kệ C2", Description = "Cẩm nang kinh điển về đầu tư giá trị." },
            new Book { Id = "SH011", ISBN = "978-604-7-51003-9", Title = "Từ Tốt Đến Vĩ Đại", AuthorId = "TG10", CategoryId = "TL03", PublisherId = "NXB01", PublishYear = 2022, ImportPrice = 125000, SalePrice = 195000, StockQuantity = 15, MinStockLevel = 5, ShelfLocation = "Kệ C1", Description = "Nghiên cứu về các doanh nghiệp bứt phá bền vững." },
            new Book { Id = "SH012", ISBN = "978-604-9-11001-7", Title = "Clean Code - Mã Sạch", AuthorId = "TG11", CategoryId = "TL05", PublisherId = "NXB05", PublishYear = 2023, ImportPrice = 210000, SalePrice = 320000, StockQuantity = 14, MinStockLevel = 5, ShelfLocation = "Kệ E1", Description = "Cẩm nang viết mã nguồn sạch, dễ bảo trì cho lập trình viên." },
            new Book { Id = "SH013", ISBN = "978-604-9-11002-4", Title = "Lập Trình C# và Công Nghệ XML Thực Chiến", AuthorId = "TG12", CategoryId = "TL05", PublisherId = "NXB04", PublishYear = 2025, ImportPrice = 130000, SalePrice = 215000, StockQuantity = 22, MinStockLevel = 5, ShelfLocation = "Kệ E1", Description = "Hướng dẫn chi tiết LINQ to XML, XDocument, XPath và WinForms." },
            new Book { Id = "SH014", ISBN = "978-604-9-11003-1", Title = "Thiết Kế Hệ Thống Dữ Liệu Quy Mô Lớn", AuthorId = "TG13", CategoryId = "TL05", PublisherId = "NXB06", PublishYear = 2024, ImportPrice = 260000, SalePrice = 385000, StockQuantity = 5, MinStockLevel = 6, ShelfLocation = "Kệ E2", Description = "Kiến trúc dữ liệu đáng tin cậy và khả năng mở rộng." },
            new Book { Id = "SH015", ISBN = "978-604-2-33001-8", Title = "Doraemon - Tuyển Tập Truyện Ngắn Tập 1", AuthorId = "TG14", CategoryId = "TL06", PublisherId = "NXB02", PublishYear = 2024, ImportPrice = 16000, SalePrice = 25000, StockQuantity = 75, MinStockLevel = 15, ShelfLocation = "Kệ F2", Description = "Những câu chuyện hài hước và giàu tình bạn của chú mèo máy." },
            new Book { Id = "SH016", ISBN = "978-604-2-33002-5", Title = "Thám Tử Lừng Danh Conan Tập 100", AuthorId = "TG15", CategoryId = "TL06", PublisherId = "NXB02", PublishYear = 2023, ImportPrice = 18000, SalePrice = 28000, StockQuantity = 48, MinStockLevel = 12, ShelfLocation = "Kệ F2", Description = "Tập đặc biệt đánh dấu cột mốc 100 tập truyện trinh thám." },
            new Book { Id = "SH017", ISBN = "978-604-6-44001-3", Title = "Sapiens - Lược Sử Loài Người", AuthorId = "TG16", CategoryId = "TL07", PublisherId = "NXB06", PublishYear = 2023, ImportPrice = 140000, SalePrice = 219000, StockQuantity = 18, MinStockLevel = 5, ShelfLocation = "Kệ G1", Description = "Hành trình tiến hóa và hình thành nền văn minh nhân loại." },
            new Book { Id = "SH018", ISBN = "978-604-6-44002-0", Title = "Vũ Trụ Trong Vỏ Hạt Dẻ", AuthorId = "TG17", CategoryId = "TL07", PublisherId = "NXB01", PublishYear = 2022, ImportPrice = 105000, SalePrice = 165000, StockQuantity = 0, MinStockLevel = 4, ShelfLocation = "Kệ G1", Description = "Khám phá vật lý lý thuyết hiện đại bằng ngôn ngữ gần gũi." }
        };
        foreach (var b in items) s.Books.Add(b);
    }

    private static void SeedCustomers(ServiceContainer s)
    {
        var items = new[]
        {
            new Customer { Id = "KH001", FullName = "Nguyễn Ngọc Hân", Phone = "0903112233", Email = "han.nguyen@gmail.com", Address = "45 Lê Lợi, Quận 1, TP.HCM", TotalSpent = 2450000, LoyaltyPoints = 245, CreatedDate = DateTime.Now.AddMonths(-5) },
            new Customer { Id = "KH002", FullName = "Trần Quốc Bảo", Phone = "0908445566", Email = "bao.tran@gmail.com", Address = "120 Nguyễn Trãi, Quận 5, TP.HCM", TotalSpent = 5320000, LoyaltyPoints = 532, CreatedDate = DateTime.Now.AddMonths(-8) },
            new Customer { Id = "KH003", FullName = "Lê Minh Thư", Phone = "0919778899", Email = "thu.le@outlook.com", Address = "88 Cách Mạng Tháng 8, Quận 3, TP.HCM", TotalSpent = 860000, LoyaltyPoints = 86, CreatedDate = DateTime.Now.AddMonths(-3) },
            new Customer { Id = "KH004", FullName = "Phạm Gia Huy", Phone = "0932114477", Email = "huy.pham@gmail.com", Address = "215 Phan Xích Long, Phú Nhuận, TP.HCM", TotalSpent = 1280000, LoyaltyPoints = 128, CreatedDate = DateTime.Now.AddMonths(-2) },
            new Customer { Id = "KH005", FullName = "Võ Thị Thanh Trúc", Phone = "0975336699", Email = "truc.vo@gmail.com", Address = "19 Võ Văn Ngân, Thủ Đức, TP.HCM", TotalSpent = 340000, LoyaltyPoints = 34, CreatedDate = DateTime.Now.AddDays(-25) },
            new Customer { Id = "KH006", FullName = "Đặng Anh Tuấn", Phone = "0964228811", Email = "tuan.dang@company.vn", Address = "302 Điện Biên Phủ, Bình Thạnh, TP.HCM", TotalSpent = 2150000, LoyaltyPoints = 215, CreatedDate = DateTime.Now.AddMonths(-4) },
            new Customer { Id = "KH007", FullName = "Hoàng Yến Nhi", Phone = "0945667788", Email = "nhi.hoang@gmail.com", Address = "77 Sư Vạn Hạnh, Quận 10, TP.HCM", TotalSpent = 620000, LoyaltyPoints = 62, CreatedDate = DateTime.Now.AddDays(-18) },
            new Customer { Id = "KH008", FullName = "Bùi Đức Thịnh", Phone = "0981990022", Email = "thinh.bui@gmail.com", Address = "54 Nguyễn Hữu Thọ, Quận 7, TP.HCM", TotalSpent = 180000, LoyaltyPoints = 18, CreatedDate = DateTime.Now.AddDays(-10) }
        };
        foreach (var c in items) s.Customers.Add(c);
    }

    private static void SeedImportReceipts(ServiceContainer s)
    {
        var today = DateTime.Today;

        var receipts = new[]
        {
            new ImportReceipt
            {
                Id = $"PN{today.AddDays(-12):yyyyMMdd}-001",
                ImportDate = today.AddDays(-12).AddHours(9).AddMinutes(30),
                PublisherId = "NXB01",
                PublisherName = "NXB Trẻ",
                StaffId = "NV03",
                StaffName = "Lê Hoàng Nam",
                Note = "Nhập bổ sung sách Nguyễn Nhật Ánh và sách quản trị",
                Items = new List<ImportReceiptItem>
                {
                    new() { BookId = "SH001", BookTitle = "Cho Tôi Xin Một Vé Đi Tuổi Thơ", Quantity = 30, ImportPrice = 55000 },
                    new() { BookId = "SH002", BookTitle = "Mắt Biếc", Quantity = 20, ImportPrice = 72000 },
                    new() { BookId = "SH011", BookTitle = "Từ Tốt Đến Vĩ Đại", Quantity = 10, ImportPrice = 125000 }
                }
            },
            new ImportReceipt
            {
                Id = $"PN{today.AddDays(-7):yyyyMMdd}-001",
                ImportDate = today.AddDays(-7).AddHours(14).AddMinutes(15),
                PublisherId = "NXB03",
                PublisherName = "Nhã Nam",
                StaffId = "NV03",
                StaffName = "Lê Hoàng Nam",
                Note = "Nhập lô văn học nước ngoài bán chạy",
                Items = new List<ImportReceiptItem>
                {
                    new() { BookId = "SH004", BookTitle = "Nhà Giả Kim", Quantity = 40, ImportPrice = 52000 },
                    new() { BookId = "SH005", BookTitle = "Rừng Na Uy", Quantity = 15, ImportPrice = 95000 }
                }
            },
            new ImportReceipt
            {
                Id = $"PN{today.AddDays(-3):yyyyMMdd}-001",
                ImportDate = today.AddDays(-3).AddHours(10).AddMinutes(0),
                PublisherId = "NXB05",
                PublisherName = "NXB Lao Động",
                StaffId = "NV01",
                StaffName = "Nguyễn Minh Quân",
                Note = "Nhập sách lập trình và tài chính",
                Items = new List<ImportReceiptItem>
                {
                    new() { BookId = "SH009", BookTitle = "Tâm Lý Học Về Tiền", Quantity = 15, ImportPrice = 110000 },
                    new() { BookId = "SH012", BookTitle = "Clean Code - Mã Sạch", Quantity = 12, ImportPrice = 210000 }
                }
            }
        };

        foreach (var r in receipts)
        {
            s.Imports.CreateImportReceipt(r, s.Books, updateBookStock: false);
        }
    }

    private static void SeedInvoices(ServiceContainer s)
    {
        var today = DateTime.Today;

        var invoices = new[]
        {
            new Invoice
            {
                Id = $"HD{today.AddDays(-6):yyyyMMdd}-001",
                InvoiceDate = today.AddDays(-6).AddHours(10).AddMinutes(15),
                CustomerId = "KH001",
                CustomerName = "Nguyễn Ngọc Hân",
                StaffId = "NV02",
                StaffName = "Trần Thảo Vy",
                DiscountPercent = 5,
                PaymentMethod = "Chuyển khoản",
                Note = "Khách thành viên Vàng",
                Items = new List<InvoiceItem>
                {
                    new() { BookId = "SH004", Quantity = 2, UnitPrice = 79000 },
                    new() { BookId = "SH008", Quantity = 1, UnitPrice = 189000 }
                }
            },
            new Invoice
            {
                Id = $"HD{today.AddDays(-5):yyyyMMdd}-001",
                InvoiceDate = today.AddDays(-5).AddHours(15).AddMinutes(40),
                CustomerId = "KH002",
                CustomerName = "Trần Quốc Bảo",
                StaffId = "NV02",
                StaffName = "Trần Thảo Vy",
                DiscountPercent = 10,
                PaymentMethod = "Thẻ ngân hàng",
                Note = "Mua sách lập trình cho công ty",
                Items = new List<InvoiceItem>
                {
                    new() { BookId = "SH012", Quantity = 2, UnitPrice = 320000 },
                    new() { BookId = "SH013", Quantity = 2, UnitPrice = 215000 }
                }
            },
            new Invoice
            {
                Id = $"HD{today.AddDays(-4):yyyyMMdd}-001",
                InvoiceDate = today.AddDays(-4).AddHours(11).AddMinutes(20),
                CustomerId = "KH003",
                CustomerName = "Lê Minh Thư",
                StaffId = "NV03",
                StaffName = "Lê Hoàng Nam",
                DiscountPercent = 3,
                PaymentMethod = "Tiền mặt",
                Items = new List<InvoiceItem>
                {
                    new() { BookId = "SH001", Quantity = 2, UnitPrice = 85000 },
                    new() { BookId = "SH006", Quantity = 1, UnitPrice = 108000 }
                }
            },
            new Invoice
            {
                Id = $"HD{today.AddDays(-3):yyyyMMdd}-001",
                InvoiceDate = today.AddDays(-3).AddHours(16).AddMinutes(5),
                CustomerId = "KH004",
                CustomerName = "Phạm Gia Huy",
                StaffId = "NV02",
                StaffName = "Trần Thảo Vy",
                DiscountPercent = 3,
                PaymentMethod = "Chuyển khoản",
                Items = new List<InvoiceItem>
                {
                    new() { BookId = "SH009", Quantity = 2, UnitPrice = 185000 },
                    new() { BookId = "SH017", Quantity = 1, UnitPrice = 219000 }
                }
            },
            new Invoice
            {
                Id = $"HD{today.AddDays(-2):yyyyMMdd}-001",
                InvoiceDate = today.AddDays(-2).AddHours(13).AddMinutes(50),
                CustomerId = "",
                CustomerName = "Khách vãng lai",
                StaffId = "NV02",
                StaffName = "Trần Thảo Vy",
                DiscountPercent = 0,
                PaymentMethod = "Tiền mặt",
                Items = new List<InvoiceItem>
                {
                    new() { BookId = "SH015", Quantity = 5, UnitPrice = 25000 },
                    new() { BookId = "SH016", Quantity = 4, UnitPrice = 28000 },
                    new() { BookId = "SH003", Quantity = 2, UnitPrice = 68000 }
                }
            },
            new Invoice
            {
                Id = $"HD{today.AddDays(-1):yyyyMMdd}-001",
                InvoiceDate = today.AddDays(-1).AddHours(10).AddMinutes(30),
                CustomerId = "KH006",
                CustomerName = "Đặng Anh Tuấn",
                StaffId = "NV01",
                StaffName = "Nguyễn Minh Quân",
                DiscountPercent = 5,
                PaymentMethod = "Thẻ ngân hàng",
                Items = new List<InvoiceItem>
                {
                    new() { BookId = "SH014", Quantity = 1, UnitPrice = 385000 },
                    new() { BookId = "SH010", Quantity = 1, UnitPrice = 245000 }
                }
            },
            new Invoice
            {
                Id = $"HD{today.AddDays(-1):yyyyMMdd}-002",
                InvoiceDate = today.AddDays(-1).AddHours(18).AddMinutes(10),
                CustomerId = "KH007",
                CustomerName = "Hoàng Yến Nhi",
                StaffId = "NV02",
                StaffName = "Trần Thảo Vy",
                DiscountPercent = 3,
                PaymentMethod = "Chuyển khoản",
                Items = new List<InvoiceItem>
                {
                    new() { BookId = "SH002", Quantity = 2, UnitPrice = 110000 },
                    new() { BookId = "SH007", Quantity = 2, UnitPrice = 86000 }
                }
            },
            new Invoice
            {
                Id = $"HD{today:yyyyMMdd}-001",
                InvoiceDate = today.AddHours(9).AddMinutes(25),
                CustomerId = "KH001",
                CustomerName = "Nguyễn Ngọc Hân",
                StaffId = "NV02",
                StaffName = "Trần Thảo Vy",
                DiscountPercent = 5,
                PaymentMethod = "Chuyển khoản",
                Note = "Giao tận nơi nội thành",
                Items = new List<InvoiceItem>
                {
                    new() { BookId = "SH008", Quantity = 2, UnitPrice = 189000 },
                    new() { BookId = "SH004", Quantity = 1, UnitPrice = 79000 }
                }
            },
            new Invoice
            {
                Id = $"HD{today:yyyyMMdd}-002",
                InvoiceDate = today.AddHours(14).AddMinutes(10),
                CustomerId = "KH005",
                CustomerName = "Võ Thị Thanh Trúc",
                StaffId = "NV03",
                StaffName = "Lê Hoàng Nam",
                DiscountPercent = 0,
                PaymentMethod = "Tiền mặt",
                Items = new List<InvoiceItem>
                {
                    new() { BookId = "SH013", Quantity = 1, UnitPrice = 215000 },
                    new() { BookId = "SH007", Quantity = 1, UnitPrice = 86000 }
                }
            }
        };

        foreach (var inv in invoices)
        {
            s.Invoices.CreateInvoice(inv, s.Books, s.Customers, adjustStockAndCustomer: false);
        }
    }
}
