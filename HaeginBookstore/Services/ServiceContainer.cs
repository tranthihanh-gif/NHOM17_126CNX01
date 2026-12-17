using HaeginBookstore.Utils;

namespace HaeginBookstore.Services;

public class ServiceContainer
{
    public XmlDataPaths Paths { get; }
    public AuthorService Authors { get; }
    public CategoryService Categories { get; }
    public PublisherService Publishers { get; }
    public BookService Books { get; }
    public CustomerService Customers { get; }
    public UserService Users { get; }
    public InvoiceService Invoices { get; }
    public ImportService Imports { get; }
    public ReportService Reports { get; }
    public XmlMaintenanceService Maintenance { get; }

    public ServiceContainer(string? customDataDirectory = null)
    {
        Paths = new XmlDataPaths(customDataDirectory);
        Authors = new AuthorService(Paths);
        Categories = new CategoryService(Paths);
        Publishers = new PublisherService(Paths);
        Books = new BookService(Paths);
        Customers = new CustomerService(Paths);
        Users = new UserService(Paths);
        Invoices = new InvoiceService(Paths);
        Imports = new ImportService(Paths);
        Reports = new ReportService(Books, Categories, Customers, Invoices, Imports);
        Maintenance = new XmlMaintenanceService(Paths);
    }
}
