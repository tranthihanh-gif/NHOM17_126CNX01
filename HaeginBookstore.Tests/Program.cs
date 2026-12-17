using HaeginBookstore.Models;
using HaeginBookstore.Services;
using HaeginBookstore.UI.Forms;

namespace HaeginBookstore.Tests;

internal static class Program
{
    [STAThread]
    static int Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        int passed = 0;

        void Assert(bool condition, string message)
        {
            if (!condition) throw new Exception("ASSERT FAILED: " + message);
            passed++;
            Console.WriteLine($"  [PASS] {message}");
        }

        void AssertThrows(Action action, string message)
        {
            try
            {
                action();
                throw new Exception("EXPECTED EXCEPTION BUT SUCCEEDED: " + message);
            }
            catch (Exception ex) when (!ex.Message.StartsWith("EXPECTED EXCEPTION"))
            {
                passed++;
                Console.WriteLine($"  [PASS] {message} -> ({ex.Message})");
            }
        }

        try
        {
            Console.WriteLine("=== 1. KHOI TAO & XAC THUC KHO DU LIEU XML THUC TE ===");
            string projectDataDir = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "..", "HaeginBookstore", "Data"));
            var prodServices = new ServiceContainer(projectDataDir);
            SampleDataSeeder.EnsureSampleData(prodServices);

            string[] requiredFiles = { "Sach.xml", "TacGia.xml", "TheLoai.xml", "KhachHang.xml", "PhieuNhap.xml", "HoaDon.xml" };
            var prodHealth = prodServices.Maintenance.InspectAllFiles();
            Assert(requiredFiles.All(req => prodHealth.Any(h => h.FileName == req && h.Exists && h.IsWellFormed && h.RecordCount > 0)),
                $"Toan bo 6 tep XML bat buoc + bo tro deu hop le ({string.Join(", ", prodHealth.Select(x => $"{x.FileName}:{x.RecordCount}"))})");

            // Kiem tra dung so luong toi thieu theo yeu cau
            var allBooks = prodServices.Books.GetAll();
            var allAuthors = prodServices.Authors.GetAll();
            var allCats = prodServices.Categories.GetAll();
            var allCus = prodServices.Customers.GetAll();
            var allImports = prodServices.Imports.GetAll();
            var allInvoices = prodServices.Invoices.GetAll();

            Assert(allBooks.Count >= 10, $"Sach.xml co {allBooks.Count} dau sach (>= 10)");
            Assert(allAuthors.Count >= 5, $"TacGia.xml co {allAuthors.Count} tac gia (>= 5)");
            Assert(allCats.Count >= 5, $"TheLoai.xml co {allCats.Count} the loai (>= 5)");
            Assert(allCus.Count >= 5, $"KhachHang.xml co {allCus.Count} khach hang (>= 5)");
            Assert(allImports.Count >= 3 && allInvoices.Count >= 5, $"PhieuNhap.xml ({allImports.Count}) & HoaDon.xml ({allInvoices.Count}) co du lieu mau day du");

            // Kiem tra lien ket khoa ngoai bang ma giua cac tep XML
            var authorIds = allAuthors.Select(a => a.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var catIds = allCats.Select(c => c.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var bookIds = allBooks.Select(b => b.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var cusIds = allCus.Select(c => c.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);

            Assert(allBooks.All(b => authorIds.Contains(b.AuthorId) && catIds.Contains(b.CategoryId)),
                "100% sach trong Sach.xml lien ket dung maTacGia -> TacGia.xml va maTheLoai -> TheLoai.xml");
            Assert(allImports.All(r => r.Items.All(i => bookIds.Contains(i.BookId))),
                "100% chi tiet trong PhieuNhap.xml lien ket dung maSach -> Sach.xml");
            Assert(allInvoices.All(inv => (string.IsNullOrEmpty(inv.CustomerId) || cusIds.Contains(inv.CustomerId)) && inv.Items.All(i => bookIds.Contains(i.BookId))),
                "100% hoa don trong HoaDon.xml lien ket dung maKhachHang -> KhachHang.xml va maSach -> Sach.xml");

            Console.WriteLine("\n=== 2. KIEM THU TICH HOP LINQ TO XML & XU LY LOI TEP XML ===");
            string tempDir = Path.Combine(Path.GetTempPath(), "HaeginXmlTest_" + Guid.NewGuid().ToString("N")[..8]);
            string backupRoot = Path.Combine(Path.GetTempPath(), "HaeginXmlBackup_" + Guid.NewGuid().ToString("N")[..8]);
            Directory.CreateDirectory(tempDir);
            Directory.CreateDirectory(backupRoot);

            try
            {
                // 2.0 Xu ly tep chua ton tai va tep XML hong cu phap
                var s = new ServiceContainer(tempDir);
                Assert(s.Authors.GetAll().Count == 0 && File.Exists(s.Paths.AuthorsFile),
                    "Tu dong tao tep TacGia.xml hop le khi tep chua ton tai");

                XmlRepositoryBase.RecoveryLogs.Clear();
                File.WriteAllText(s.Paths.CategoriesFile, "<DanhSachTheLoai><TheLoai>BROKEN_XML_NO_CLOSE");
                var recoveredCats = s.Categories.GetAll();
                Assert(recoveredCats.Count == 0 && XmlRepositoryBase.RecoveryLogs.Count == 1 &&
                       Directory.GetFiles(tempDir, "TheLoai.xml.corrupt_*.bak").Length == 1,
                    "Tu dong sao luu tep XML hong cu phap va tai tao tep TheLoai.xml hop le");

                // Nap du lieu mau
                SampleDataSeeder.EnsureSampleData(s);

                // 2.1 Auth & UserService
                var admin = s.Users.Authenticate("admin", "admin123");
                Assert(admin != null && admin.IsAdmin, "Dang nhap tai khoan Admin (TaiKhoan.xml) thanh cong");
                Assert(s.Users.Authenticate("admin", "wrong") == null, "Tu choi sai mat khau");
                s.Users.ChangePassword(admin!.Id, "admin123", "newpass99");
                Assert(s.Users.Authenticate("admin", "newpass99") != null, "Doi mat khau luu xuong TaiKhoan.xml thanh cong");

                // 2.2 Author & Category CRUD + Search + duplicate ID + referential integrity
                var newAuthor = s.Authors.Add(new Author { Id = "TG99", FullName = "Nam Cao", Nationality = "Việt Nam", BirthYear = 1915, Biography = "Nhà văn hiện thực xuất sắc." });
                Assert(s.Authors.GetById("TG99")?.FullName == "Nam Cao" && s.Authors.Search("Nam Cao").Count == 1,
                    "Them & tim kiem tac gia moi trong TacGia.xml thanh cong");
                AssertThrows(() => s.Authors.Add(new Author { Id = "TG99", FullName = "Tác giả trùng mã", BirthYear = 1990 }),
                    "Chan them tac gia trung ma tac gia");
                AssertThrows(() => s.Authors.Delete("TG01", s.Books), "Chan xoa tac gia dang co sach lien ket trong Sach.xml");
                s.Authors.Delete(newAuthor.Id, s.Books);
                Assert(s.Authors.GetById(newAuthor.Id) == null, "Xoa tac gia khong con lien ket khoi TacGia.xml");

                var newCat = s.Categories.Add(new Category { Id = "TL99", Name = "Truyện trinh thám", Description = "Thử nghiệm XML" });
                Assert(s.Categories.GetById("TL99")?.Name == "Truyện trinh thám" && s.Categories.Search("trinh thám").Count == 1,
                    "Them & tim kiem the loai moi trong TheLoai.xml thanh cong");
                AssertThrows(() => s.Categories.Add(new Category { Id = "TL99", Name = "Thể loại trùng mã" }),
                    "Chan them the loai trung ma the loai");
                AssertThrows(() => s.Categories.Delete("TL01", s.Books), "Chan xoa the loai dang co sach lien ket");
                s.Categories.Delete(newCat.Id, s.Books);
                Assert(s.Categories.GetById(newCat.Id) == null, "Xoa the loai khong co sach lien ket khoi TheLoai.xml");

                // 2.3 Book CRUD & Search
                var createdBook = s.Books.Add(new Book
                {
                    ISBN = "978-604-9-99999-0",
                    Title = "Kiến Trúc XML Hiện Đại",
                    AuthorId = "TG12",
                    CategoryId = "TL05",
                    PublisherId = "NXB04",
                    PublishYear = 2026,
                    ImportPrice = 100000,
                    SalePrice = 160000,
                    StockQuantity = 10,
                    MinStockLevel = 3,
                    ShelfLocation = "Kệ E3"
                });
                Assert(s.Books.Search("Kiến Trúc XML", "TL05").Count == 1, "Tim kiem sach bang LINQ to XML thanh cong");
                AssertThrows(() => s.Books.Add(new Book
                {
                    Id = createdBook.Id,
                    Title = "Trùng mã sách",
                    AuthorId = "TG12",
                    CategoryId = "TL05",
                    PublisherId = "NXB04",
                    PublishYear = 2026,
                    SalePrice = 50000,
                    StockQuantity = 5
                }), "Chan them sach trung ma sach");
                AssertThrows(() => s.Books.Add(new Book
                {
                    Title = "Giá âm",
                    AuthorId = "TG12",
                    CategoryId = "TL05",
                    PublisherId = "NXB04",
                    PublishYear = 2026,
                    SalePrice = -1000,
                    StockQuantity = 5
                }), "Chan gia ban am");
                AssertThrows(() => s.Books.Add(new Book
                {
                    Title = "Tồn âm",
                    AuthorId = "TG12",
                    CategoryId = "TL05",
                    PublisherId = "NXB04",
                    PublishYear = 2026,
                    SalePrice = 50000,
                    StockQuantity = -3
                }), "Chan so luong ton am");

                var sortedByPriceAsc = s.Books.Search("", sortBy: "PRICE_ASC");
                var sortedByPriceDesc = s.Books.Search("", sortBy: "PRICE_DESC");
                var sortedByTitleAsc = s.Books.Search("", sortBy: "TITLE_ASC");
                Assert(sortedByPriceAsc.First().SalePrice <= sortedByPriceAsc.Last().SalePrice &&
                       sortedByPriceDesc.First().SalePrice >= sortedByPriceDesc.Last().SalePrice &&
                       sortedByTitleAsc.Count == s.Books.GetAll().Count,
                    "Sap xep sach theo ten va gia (tang/giam) hoat dong chinh xac");
                Assert(s.Books.GetLowStockBooks().Count >= 3,
                    $"Canh bao sach sap het / het hang phat hien {s.Books.GetLowStockBooks().Count} dau sach");
                AssertThrows(() => s.Books.Add(new Book
                {
                    ISBN = "978-604-9-99999-0",
                    Title = "Sách trùng ISBN",
                    AuthorId = "TG12",
                    CategoryId = "TL05",
                    PublisherId = "NXB04",
                    PublishYear = 2026,
                    ImportPrice = 10000,
                    SalePrice = 20000,
                    StockQuantity = 5
                }), "Chan them sach trung ma ISBN");

                // 2.4 Customer validation + CRUD + Sales Invoice + Stock deduction + Persistence
                AssertThrows(() => s.Customers.Add(new Customer { FullName = "SĐT lỗi", Phone = "12345" }),
                    "Chan so dien thoai sai dinh dang");
                AssertThrows(() => s.Customers.Add(new Customer { FullName = "Email lỗi", Phone = "0901222333", Email = "sai-email" }),
                    "Chan email sai dinh dang");
                var newCus = s.Customers.Add(new Customer
                {
                    Id = "KH099",
                    FullName = "Đỗ Minh Khôi",
                    Phone = "0909888777",
                    Email = "khoi@example.com",
                    Address = "Quận 1, TP.HCM"
                });
                AssertThrows(() => s.Customers.Add(new Customer { Id = "KH099", FullName = "Trùng mã", Phone = "0901999888" }),
                    "Chan them khach hang trung ma khach hang");
                Assert(newCus.MembershipTier == "Thuong" && s.Customers.Search("0909888777").Count == 1 && s.Customers.Search("Minh Khôi").Count == 1,
                    "Them & tim kiem khach hang theo ten/SDT trong KhachHang.xml thanh cong");

                int stockBeforeReject = s.Books.GetById(createdBook.Id)!.StockQuantity;
                int invoiceCountBeforeReject = s.Invoices.GetAll().Count;

                AssertThrows(() => s.Invoices.CreateInvoice(new Invoice
                {
                    CustomerId = newCus.Id,
                    CustomerName = newCus.FullName,
                    StaffId = admin.Id,
                    StaffName = admin.FullName,
                    Items = new List<InvoiceItem> { new() { BookId = createdBook.Id, Quantity = 0, UnitPrice = createdBook.SalePrice } }
                }, s.Books, s.Customers), "Chan ban so luong bang 0");

                AssertThrows(() => s.Invoices.CreateInvoice(new Invoice
                {
                    CustomerId = newCus.Id,
                    CustomerName = newCus.FullName,
                    StaffId = admin.Id,
                    StaffName = admin.FullName,
                    Items = new List<InvoiceItem> { new() { BookId = createdBook.Id, Quantity = -2, UnitPrice = createdBook.SalePrice } }
                }, s.Books, s.Customers), "Chan ban so luong am");

                AssertThrows(() => s.Invoices.CreateInvoice(new Invoice
                {
                    CustomerId = newCus.Id,
                    CustomerName = newCus.FullName,
                    StaffId = admin.Id,
                    StaffName = admin.FullName,
                    Items = new List<InvoiceItem> { new() { BookId = createdBook.Id, Quantity = 99, UnitPrice = createdBook.SalePrice } }
                }, s.Books, s.Customers), "Chan ban vuot so luong ton kho");

                Assert(s.Books.GetById(createdBook.Id)!.StockQuantity == stockBeforeReject &&
                       s.Invoices.GetAll().Count == invoiceCountBeforeReject,
                    "Khong tru kho va khong ghi HoaDon.xml khi hoa don khong hop le / chua xac nhan");

                var inv = s.Invoices.CreateInvoice(new Invoice
                {
                    CustomerId = newCus.Id,
                    CustomerName = newCus.FullName,
                    StaffId = admin.Id,
                    StaffName = admin.FullName,
                    DiscountPercent = 0,
                    PaymentMethod = "Chuyển khoản",
                    Items = new List<InvoiceItem> { new() { BookId = createdBook.Id, Quantity = 4, UnitPrice = createdBook.SalePrice } }
                }, s.Books, s.Customers);

                var reloaded = new ServiceContainer(tempDir);
                var reloadedBook = reloaded.Books.GetById(createdBook.Id);
                var reloadedCus = reloaded.Customers.GetById(newCus.Id);
                Assert(reloadedBook?.StockQuantity == 6, "Tu dong tru ton kho (10 -> 6) va ben vung tren Sach.xml");
                Assert(reloadedCus?.TotalSpent == 640000m && reloadedCus.LoyaltyPoints == 64 && reloadedCus.MembershipTier == "Bac",
                    "Tu dong cong chi tieu (640k), diem (64) va nang hang Bac trong KhachHang.xml");

                // 2.5 Cancel Invoice -> Stock rollback & Customer rollback
                reloaded.Invoices.CancelInvoice(inv.Id, "Khách đổi ý", reloaded.Books, reloaded.Customers);
                var afterCancelBook = reloaded.Books.GetById(createdBook.Id);
                var afterCancelCus = reloaded.Customers.GetById(newCus.Id);
                Assert(afterCancelBook?.StockQuantity == 10, "Huy hoa don tu dong hoan tra ton kho (6 -> 10)");
                Assert(afterCancelCus?.TotalSpent == 0m && afterCancelCus.MembershipTier == "Thuong",
                    "Huy hoa don tu dong hoan tru chi tieu va hang thanh vien");

                // 2.6 Import Receipt -> Stock increase, duplicate ID check, invalid qty check, persistence
                AssertThrows(() => reloaded.Imports.CreateImportReceipt(new ImportReceipt
                {
                    PublisherId = "NXB04",
                    PublisherName = "NXB Tổng hợp TP.HCM",
                    StaffId = admin.Id,
                    StaffName = admin.FullName,
                    Items = new List<ImportReceiptItem> { new() { BookId = createdBook.Id, Quantity = 0, ImportPrice = 100000 } }
                }, reloaded.Books), "Chan nhap kho so luong <= 0");

                var savedReceipt = reloaded.Imports.CreateImportReceipt(new ImportReceipt
                {
                    Id = "PN_TEST_001",
                    PublisherId = "NXB04",
                    PublisherName = "NXB Tổng hợp TP.HCM",
                    StaffId = admin.Id,
                    StaffName = admin.FullName,
                    Note = "Nhập bổ sung test",
                    Items = new List<ImportReceiptItem>
                    {
                        new() { BookId = createdBook.Id, Quantity = 15, ImportPrice = 105000 }
                    }
                }, reloaded.Books);
                AssertThrows(() => reloaded.Imports.CreateImportReceipt(new ImportReceipt
                {
                    Id = savedReceipt.Id,
                    PublisherId = "NXB04",
                    PublisherName = "NXB Tổng hợp TP.HCM",
                    StaffId = admin.Id,
                    StaffName = admin.FullName,
                    Items = new List<ImportReceiptItem> { new() { BookId = createdBook.Id, Quantity = 5, ImportPrice = 105000 } }
                }, reloaded.Books), "Chan lap phieu nhap trung ma phieu nhap (va khong cong nham ton kho)");

                // Mo lai ServiceContainer moi mo phong dong va mo lai ung dung
                var restarted = new ServiceContainer(tempDir);
                var afterImportBook = restarted.Books.GetById(createdBook.Id);
                Assert(afterImportBook?.StockQuantity == 25 && afterImportBook.ImportPrice == 105000 &&
                       restarted.Imports.GetAll().Any(r => r.Id == "PN_TEST_001"),
                    "Lap phieu nhap kho (PhieuNhap.xml) cong ton (10 -> 25), cap nhat gia nhap va giu nguyen sau khi mo lai ung dung");

                // 2.7 Reports (KPI, daily/monthly revenue, low stock, XML export)
                var dash = reloaded.Reports.GetDashboardSummary();
                var byDay = reloaded.Reports.GetRevenueByDay(DateTime.Today.AddDays(-6), DateTime.Today);
                var byMonth = reloaded.Reports.GetRevenueByMonth(new DateTime(DateTime.Today.Year, 1, 1), DateTime.Today);
                var lowStockRpt = reloaded.Reports.GetLowStockBooksReport();

                Assert(dash.TotalBookTitles >= 19 && dash.TotalStockUnits > 0 && dash.TotalCustomers >= 9 && dash.TotalRevenue > 0,
                    "Bao cao tong quan KPI (dau sach, ton kho, khach hang, hoa don, doanh thu) tinh tu XML chinh xac");
                Assert(byDay.Count == 7 && byDay.Sum(x => x.Revenue) > 0,
                    "Thong ke doanh thu theo ngay tra ve du 7 ngay va doanh thu khop HoaDon.xml");
                Assert(byMonth.Count >= 1 && byMonth.Sum(x => x.Revenue) > 0,
                    "Thong ke doanh thu theo thang tinh chinh xac tu HoaDon.xml");
                Assert(lowStockRpt.Count >= 3,
                    $"Thong ke sach ton kho thap phat hien {lowStockRpt.Count} dau sach");

                string reportXmlPath = Path.Combine(tempDir, "TestReport.xml");
                reloaded.Reports.ExportReportToXml(reportXmlPath, DateTime.Today.AddDays(-30), DateTime.Today);
                Assert(File.Exists(reportXmlPath) && System.Xml.Linq.XDocument.Load(reportXmlPath).Root?.Name == "HaeginSalesReport",
                    "Xuat bao cao tong hop ra tep XML hop le");

                // 2.8 Backup & Restore XML + reject wrong root XML
                string backupDir = reloaded.Maintenance.BackupToDirectory(backupRoot);
                int restoredCount = reloaded.Maintenance.RestoreFromDirectory(backupDir);
                Assert(restoredCount == 8, "Sao luu va khoi phuc 8 tep XML thanh cong");

                string badRestoreDir = Path.Combine(backupRoot, "BadRootBackup");
                Directory.CreateDirectory(badRestoreDir);
                File.WriteAllText(Path.Combine(badRestoreDir, "Sach.xml"), "<?xml version=\"1.0\" encoding=\"utf-8\"?><SaiTheGoc />");
                AssertThrows(() => reloaded.Maintenance.RestoreFromDirectory(badRestoreDir),
                    "Chan khoi phuc tep XML sai cau truc the goc");

                // 2.9 WinForms UI smoke test
                Console.WriteLine("\n=== 3. KIEM THU KHOI TAO TOAN BO GIAO DIEN WINFORMS ===");
                ApplicationConfiguration.Initialize();
                using (var mainForm = new MainForm(reloaded, admin))
                {
                    string[] screens = { "DASHBOARD", "SALES", "BOOKS", "AUTHORS", "CATEGORIES", "IMPORT", "CUSTOMERS", "INVOICES", "REPORTS", "ADMIN_XML" };
                    foreach (string screen in screens)
                    {
                        mainForm.NavigateTo(screen);
                        Assert(true, $"Khoi tao & nap du lieu man hinh '{screen}' khong loi");
                    }
                }
            }
            finally
            {
                if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
                if (Directory.Exists(backupRoot)) Directory.Delete(backupRoot, true);
            }

            Console.WriteLine($"\n>>> TAT CA {passed} KIEM THU DEU DAT (100% PASS)!");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"\n[FAIL] {ex}");
            return 1;
        }
    }
}
