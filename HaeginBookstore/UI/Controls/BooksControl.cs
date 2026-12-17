using HaeginBookstore.Models;
using HaeginBookstore.Services;
using HaeginBookstore.Utils;

namespace HaeginBookstore.UI.Controls;

public class BooksControl : UserControl
{
    private readonly ServiceContainer _services;

    public event Action? BooksChanged;

    // Banner cảnh báo tồn kho thấp
    private readonly RoundedCardPanel _alertBanner;
    private readonly Label _lblAlertText;
    private readonly Button _btnFilterLowStock;

    // Thanh tìm kiếm, lọc, sắp xếp & bảng danh sách
    private readonly TextBox _txtSearch;
    private readonly ComboBox _cboFilterCategory;
    private readonly ComboBox _cboFilterStock;
    private readonly ComboBox _cboSort;
    private readonly DataGridView _dgvBooks;
    private readonly Label _lblCount;

    // Form nhập chi tiết sách
    private readonly TextBox _txtId;
    private readonly TextBox _txtIsbn;
    private readonly TextBox _txtTitle;
    private readonly ComboBox _cboAuthor;
    private readonly ComboBox _cboCategory;
    private readonly ComboBox _cboPublisher;
    private readonly NumericUpDown _numYear;
    private readonly NumericUpDown _numImportPrice;
    private readonly NumericUpDown _numSalePrice;
    private readonly NumericUpDown _numStock;
    private readonly NumericUpDown _numMinStock;
    private readonly TextBox _txtShelf;
    private readonly ComboBox _cboStatus;
    private readonly TextBox _txtDesc;
    private readonly Label _lblFormMode;

    private List<Book> _displayed = new();
    private Dictionary<string, string> _catMap = new();
    private Dictionary<string, string> _pubMap = new();
    private bool _isEditing;
    private bool _suppressSelection;

    public BooksControl(ServiceContainer services)
    {
        _services = services;
        Dock = DockStyle.Fill;
        BackColor = Theme.PageBg;
        Padding = new Padding(14);

        var split = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65));
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35));

        // ===== BÊN TRÁI: CẢNH BÁO + BỘ LỌC/SẮP XẾP + BẢNG SÁCH =====
        var leftCard = Theme.CreateCardPanel(new Padding(14));
        leftCard.Dock = DockStyle.Fill;
        leftCard.Margin = new Padding(0, 0, 8, 0);

        var headerPanel = new Panel { Dock = DockStyle.Top, Height = 34 };
        var lblTitle = Theme.CreateSectionHeader("Danh mục kho sách (Sach.xml)");
        lblTitle.Location = new Point(0, 4);
        _lblCount = new Label
        {
            Text = "0 đầu sách",
            Font = Theme.FontSmallBold,
            ForeColor = Theme.AccentDark,
            AutoSize = true,
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        _lblCount.Location = new Point(headerPanel.Width - 120, 8);
        headerPanel.Controls.AddRange(new Control[] { lblTitle, _lblCount });

        // Banner cảnh báo sách sắp hết / hết hàng
        _alertBanner = new RoundedCardPanel
        {
            Dock = DockStyle.Top,
            Height = 46,
            CornerRadius = 10,
            FillColor = ColorTranslator.FromHtml("#FEF2F2"),
            BorderColor = ColorTranslator.FromHtml("#FECACA"),
            Padding = new Padding(12, 6, 10, 6),
            Margin = new Padding(0, 4, 0, 6)
        };
        _lblAlertText = new Label
        {
            Dock = DockStyle.Fill,
            Font = Theme.FontSmallBold,
            ForeColor = Theme.Danger,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true
        };
        _btnFilterLowStock = Theme.CreateButton("Xem sách sắp hết", Theme.Danger, 152, 30, Theme.Icons.Search);
        _btnFilterLowStock.Dock = DockStyle.Right;
        _alertBanner.Controls.Add(_lblAlertText);
        _alertBanner.Controls.Add(_btnFilterLowStock);

        // Thanh tìm kiếm, lọc thể loại, sắp xếp và nút Làm mới / Xuất
        var filterBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 82,
            WrapContents = true,
            Padding = new Padding(0, 8, 0, 4)
        };

        _txtSearch = Theme.CreateTextBox("Tìm theo mã sách, tên sách, tác giả...", 235);
        _txtSearch.TextChanged += (_, _) => LoadGrid();

        _cboFilterCategory = Theme.CreateComboBox(160);
        _cboFilterCategory.SelectedIndexChanged += (_, _) => LoadGrid();

        _cboFilterStock = Theme.CreateComboBox(152);
        _cboFilterStock.Items.AddRange(new object[]
        {
            "Tất cả tồn kho",
            "Còn nhiều",
            "Sắp hết hàng",
            "Hết hàng",
            "Cần nhập thêm"
        });
        _cboFilterStock.SelectedIndex = 0;
        _cboFilterStock.SelectedIndexChanged += (_, _) => LoadGrid();
        _btnFilterLowStock.Click += (_, _) => _cboFilterStock.SelectedIndex = 4;

        _cboSort = Theme.CreateComboBox(165);
        _cboSort.Items.AddRange(new object[]
        {
            "Sắp xếp: Mã sách",
            "Tên sách (A → Z)",
            "Tên sách (Z → A)",
            "Giá bán (Thấp → Cao)",
            "Giá bán (Cao → Thấp)",
            "Tồn kho (Ít → Nhiều)"
        });
        _cboSort.SelectedIndex = 0;
        _cboSort.SelectedIndexChanged += (_, _) => LoadGrid();

        var btnRefreshList = Theme.CreateOutlineButton("Làm mới DS", 122, 32, Theme.Icons.Refresh);
        btnRefreshList.Click += (_, _) => ResetFiltersAndReload();

        var btnExportXml = Theme.CreateOutlineButton("Xuất XML", 108, 32, Theme.Icons.Export);
        btnExportXml.Click += (_, _) => ExportXml();

        var btnExportCsv = Theme.CreateOutlineButton("Xuất CSV", 106, 32, Theme.Icons.Export);
        btnExportCsv.Click += (_, _) => ExportCsv();

        filterBar.Controls.AddRange(new Control[]
        {
            _txtSearch, _cboFilterCategory, _cboFilterStock, _cboSort, btnRefreshList, btnExportXml, btnExportCsv
        });

        _dgvBooks = new DataGridView { Dock = DockStyle.Fill };
        Theme.StyleDataGridView(_dgvBooks);
        _dgvBooks.SelectionChanged += (_, _) => OnRowSelected();
        _dgvBooks.CellFormatting += DgvBooks_CellFormatting;

        leftCard.Controls.Add(_dgvBooks);
        leftCard.Controls.Add(filterBar);
        leftCard.Controls.Add(_alertBanner);
        leftCard.Controls.Add(headerPanel);

        // ===== BÊN PHẢI: FORM NHẬP THÔNG TIN SÁCH =====
        var rightCard = Theme.CreateCardPanel(new Padding(14));
        rightCard.Dock = DockStyle.Fill;
        rightCard.Margin = new Padding(8, 0, 0, 0);

        var formHeader = new Panel { Dock = DockStyle.Top, Height = 32 };
        var lblFormTitle = Theme.CreateSectionHeader("Thông tin sách");
        lblFormTitle.Location = new Point(0, 2);
        _lblFormMode = new Label
        {
            Text = "Chế độ: Thêm mới",
            Font = Theme.FontSmallBold,
            ForeColor = Theme.Accent,
            AutoSize = true,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(formHeader.Width - 135, 6)
        };
        formHeader.Controls.AddRange(new Control[] { lblFormTitle, _lblFormMode });

        var scrollForm = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        var formTable = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 2,
            Padding = new Padding(0, 4, 8, 8)
        };
        formTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        formTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        _txtId = Theme.CreateTextBox("VD: SH019", 140);
        _txtIsbn = Theme.CreateTextBox("978-604-...", 140);
        _txtTitle = Theme.CreateTextBox("Nhập tên sách...", 280);
        _cboAuthor = Theme.CreateComboBox(280);
        _cboCategory = Theme.CreateComboBox(140);
        _cboPublisher = Theme.CreateComboBox(140);
        _numYear = new NumericUpDown { Minimum = 1900, Maximum = DateTime.Now.Year + 1, Value = DateTime.Now.Year, Font = Theme.FontBase, Dock = DockStyle.Fill };
        _txtShelf = Theme.CreateTextBox("VD: Kệ A1", 140);
        _numImportPrice = new NumericUpDown { Minimum = 0, Maximum = 50_000_000, Increment = 5000, ThousandsSeparator = true, Font = Theme.FontBase, Dock = DockStyle.Fill };
        _numSalePrice = new NumericUpDown { Minimum = 0, Maximum = 50_000_000, Increment = 5000, ThousandsSeparator = true, Font = Theme.FontBase, Dock = DockStyle.Fill };
        _numStock = new NumericUpDown { Minimum = 0, Maximum = 100_000, Font = Theme.FontBase, Dock = DockStyle.Fill };
        _numMinStock = new NumericUpDown { Minimum = 0, Maximum = 10_000, Value = 5, Font = Theme.FontBase, Dock = DockStyle.Fill };
        _cboStatus = Theme.CreateComboBox(140);
        _cboStatus.Items.AddRange(new object[] { "Đang bán", "Ngừng bán" });
        _cboStatus.SelectedIndex = 0;

        _txtDesc = new TextBox
        {
            Font = Theme.FontBase,
            Multiline = true,
            Height = 68,
            ScrollBars = ScrollBars.Vertical,
            BorderStyle = BorderStyle.FixedSingle,
            Dock = DockStyle.Fill
        };

        void AddFieldPair(int row, string l1, Control c1, string l2, Control c2)
        {
            c1.Dock = DockStyle.Fill;
            c2.Dock = DockStyle.Fill;
            formTable.Controls.Add(WrapField(l1, c1), 0, row);
            formTable.Controls.Add(WrapField(l2, c2), 1, row);
        }

        void AddFieldFull(int row, string label, Control c)
        {
            c.Dock = DockStyle.Fill;
            var w = WrapField(label, c);
            formTable.Controls.Add(w, 0, row);
            formTable.SetColumnSpan(w, 2);
        }

        AddFieldPair(0, "Mã sách (*)", _txtId, "Mã ISBN", _txtIsbn);
        AddFieldFull(1, "Tên sách (*)", _txtTitle);
        AddFieldFull(2, "Tác giả - TacGia.xml (*)", _cboAuthor);
        AddFieldPair(3, "Thể loại (*)", _cboCategory, "Nhà xuất bản (*)", _cboPublisher);
        AddFieldPair(4, "Năm xuất bản", _numYear, "Vị trí kệ sách", _txtShelf);
        AddFieldPair(5, "Giá nhập (đ)", _numImportPrice, "Giá bán (đ) (*)", _numSalePrice);
        AddFieldPair(6, "Số lượng tồn (*)", _numStock, "Ngưỡng cảnh báo", _numMinStock);
        AddFieldFull(7, "Trạng thái kinh doanh", _cboStatus);
        AddFieldFull(8, "Mô tả sách", _txtDesc);

        scrollForm.Controls.Add(formTable);

        var actionBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 50,
            Padding = new Padding(0, 8, 0, 0)
        };
        var btnNew = Theme.CreateOutlineButton("Nhập mới", 106, 36, Theme.Icons.Refresh);
        btnNew.Click += (_, _) => ClearForm();
        var btnAdd = Theme.CreateButton("Thêm", Theme.Accent, 90, 36, Theme.Icons.Add);
        btnAdd.Click += (_, _) => AddBook();
        var btnUpdate = Theme.CreateButton("Sửa", Theme.Success, 86, 36, Theme.Icons.Edit);
        btnUpdate.Click += (_, _) => UpdateBook();
        var btnDelete = Theme.CreateButton("Xóa", Theme.Danger, 86, 36, Theme.Icons.Delete);
        btnDelete.Click += (_, _) => DeleteBook();

        actionBar.Controls.AddRange(new Control[] { btnNew, btnAdd, btnUpdate, btnDelete });

        rightCard.Controls.Add(scrollForm);
        rightCard.Controls.Add(actionBar);
        rightCard.Controls.Add(formHeader);

        split.Controls.Add(leftCard, 0, 0);
        split.Controls.Add(rightCard, 1, 0);
        Controls.Add(split);

        ReloadAll();
    }

    private static Panel WrapField(string label, Control input)
    {
        var p = new Panel { Dock = DockStyle.Fill, AutoSize = true, Margin = new Padding(0, 2, 8, 4) };
        var lbl = Theme.CreateFieldLabel(label);
        lbl.Dock = DockStyle.Top;
        input.Dock = DockStyle.Top;
        p.Controls.Add(input);
        p.Controls.Add(lbl);
        return p;
    }

    public void ReloadAll()
    {
        var authors = _services.Authors.GetAll();
        var categories = _services.Categories.GetAll();
        var publishers = _services.Publishers.GetAll();
        _catMap = categories.ToDictionary(c => c.Id, c => c.Name, StringComparer.OrdinalIgnoreCase);
        _pubMap = publishers.ToDictionary(p => p.Id, p => p.Name, StringComparer.OrdinalIgnoreCase);

        string? prevCat = (_cboFilterCategory.SelectedItem as Category)?.Id;

        _cboFilterCategory.Items.Clear();
        _cboFilterCategory.Items.Add(new Category { Id = "ALL", Name = "Tất cả thể loại" });
        foreach (var c in categories) _cboFilterCategory.Items.Add(c);
        _cboFilterCategory.SelectedIndex = 0;
        if (!string.IsNullOrEmpty(prevCat)) SelectComboById(_cboFilterCategory, prevCat);

        _cboAuthor.Items.Clear();
        foreach (var a in authors) _cboAuthor.Items.Add(a);
        if (_cboAuthor.Items.Count > 0) _cboAuthor.SelectedIndex = 0;

        _cboCategory.Items.Clear();
        foreach (var c in categories) _cboCategory.Items.Add(c);
        if (_cboCategory.Items.Count > 0) _cboCategory.SelectedIndex = 0;

        _cboPublisher.Items.Clear();
        foreach (var p in publishers) _cboPublisher.Items.Add(p);
        if (_cboPublisher.Items.Count > 0) _cboPublisher.SelectedIndex = 0;

        LoadGrid();
        ClearForm();
    }

    private void ResetFiltersAndReload()
    {
        _txtSearch.Clear();
        if (_cboFilterCategory.Items.Count > 0) _cboFilterCategory.SelectedIndex = 0;
        _cboFilterStock.SelectedIndex = 0;
        _cboSort.SelectedIndex = 0;
        ReloadAll();
    }

    private void UpdateLowStockBanner()
    {
        var lowBooks = _services.Books.GetLowStockBooks();
        if (lowBooks.Count == 0)
        {
            _alertBanner.FillColor = ColorTranslator.FromHtml("#F0FDF4");
            _alertBanner.BorderColor = ColorTranslator.FromHtml("#BBF7D0");
            _lblAlertText.ForeColor = Theme.Success;
            _lblAlertText.Text = "Kho sách ổn định: Không có đầu sách nào sắp hết hàng.";
            _btnFilterLowStock.Visible = false;
        }
        else
        {
            int outCount = lowBooks.Count(b => b.IsOutOfStock);
            int lowCount = lowBooks.Count - outCount;
            string sampleNames = string.Join(", ", lowBooks.Take(3).Select(b => $"{b.Title} (còn {b.StockQuantity})"));
            if (lowBooks.Count > 3) sampleNames += $" và {lowBooks.Count - 3} sách khác";

            _alertBanner.FillColor = ColorTranslator.FromHtml("#FEF2F2");
            _alertBanner.BorderColor = ColorTranslator.FromHtml("#FECACA");
            _lblAlertText.ForeColor = Theme.Danger;
            _lblAlertText.Text = $"Cảnh báo tồn kho ({outCount} hết hàng, {lowCount} sắp hết): {sampleNames}";
            _btnFilterLowStock.Visible = true;
        }
        _alertBanner.Invalidate();
    }

    private void LoadGrid()
    {
        string? catId = (_cboFilterCategory.SelectedItem as Category)?.Id;
        string stockFilter = _cboFilterStock.SelectedIndex switch
        {
            1 => "IN_STOCK",
            2 => "LOW_STOCK",
            3 => "OUT_OF_STOCK",
            4 => "NEEDS_RESTOCK",
            _ => "ALL"
        };
        string sortBy = _cboSort.SelectedIndex switch
        {
            1 => "TITLE_ASC",
            2 => "TITLE_DESC",
            3 => "PRICE_ASC",
            4 => "PRICE_DESC",
            5 => "STOCK_ASC",
            _ => "ID_ASC"
        };

        _displayed = _services.Books.Search(_txtSearch.Text, catId, null, stockFilter, sortBy: sortBy);
        _lblCount.Text = $"{_displayed.Count} đầu sách";

        _suppressSelection = true;
        _dgvBooks.DataSource = _displayed.Select(b => new
        {
            Ma = b.Id,
            TenSach = b.Title,
            TacGia = b.Author,
            TheLoai = _catMap.GetValueOrDefault(b.CategoryId, b.CategoryId),
            NXB = _pubMap.GetValueOrDefault(b.PublisherId, b.PublisherId),
            NamXB = b.PublishYear,
            GiaBan = FormatHelper.Currency(b.SalePrice),
            TonKho = b.StockQuantity,
            TinhTrang = b.Status == "NgungBan" ? "Ngừng bán" : b.StockAlertDisplay
        }).ToList();

        if (_dgvBooks.Columns.Count >= 9)
        {
            _dgvBooks.Columns[0].HeaderText = "Mã";
            _dgvBooks.Columns[0].FillWeight = 9;
            _dgvBooks.Columns[1].HeaderText = "Tên sách";
            _dgvBooks.Columns[1].FillWeight = 26;
            _dgvBooks.Columns[2].HeaderText = "Tác giả";
            _dgvBooks.Columns[2].FillWeight = 15;
            _dgvBooks.Columns[3].HeaderText = "Thể loại";
            _dgvBooks.Columns[3].FillWeight = 13;
            _dgvBooks.Columns[4].HeaderText = "NXB";
            _dgvBooks.Columns[4].FillWeight = 12;
            _dgvBooks.Columns[5].HeaderText = "Năm";
            _dgvBooks.Columns[5].FillWeight = 7;
            _dgvBooks.Columns[6].HeaderText = "Giá bán";
            _dgvBooks.Columns[6].FillWeight = 12;
            _dgvBooks.Columns[7].HeaderText = "Tồn";
            _dgvBooks.Columns[7].FillWeight = 7;
            _dgvBooks.Columns[8].HeaderText = "Cảnh báo";
            _dgvBooks.Columns[8].FillWeight = 11;
        }
        _dgvBooks.ClearSelection();
        _suppressSelection = false;

        UpdateLowStockBanner();
    }

    private void DgvBooks_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _displayed.Count) return;
        var book = _displayed[e.RowIndex];

        if (e.ColumnIndex == 7 || e.ColumnIndex == 8)
        {
            if (book.Status == "NgungBan")
            {
                e.CellStyle!.ForeColor = Theme.TextMuted;
            }
            else if (book.IsOutOfStock)
            {
                e.CellStyle!.ForeColor = Theme.Danger;
                e.CellStyle.Font = Theme.FontSmallBold;
                e.CellStyle.BackColor = ColorTranslator.FromHtml("#FEF2F2");
            }
            else if (book.IsLowStock)
            {
                e.CellStyle!.ForeColor = ColorTranslator.FromHtml("#D97706");
                e.CellStyle.Font = Theme.FontSmallBold;
                e.CellStyle.BackColor = ColorTranslator.FromHtml("#FFFBEB");
            }
            else if (e.ColumnIndex == 8)
            {
                e.CellStyle!.ForeColor = Theme.Success;
                e.CellStyle.Font = Theme.FontSmallBold;
            }
        }
    }

    private void OnRowSelected()
    {
        if (_suppressSelection) return;
        if (_dgvBooks.CurrentRow == null || _dgvBooks.CurrentRow.Index < 0 || _dgvBooks.CurrentRow.Index >= _displayed.Count)
            return;

        var b = _displayed[_dgvBooks.CurrentRow.Index];
        _isEditing = true;
        _lblFormMode.Text = $"Đang sửa: {b.Id}";
        _lblFormMode.ForeColor = Theme.Success;

        _txtId.Text = b.Id;
        _txtId.ReadOnly = true;
        _txtId.BackColor = Theme.PageBg;

        _txtIsbn.Text = b.ISBN;
        _txtTitle.Text = b.Title;
        SelectComboById(_cboAuthor, b.AuthorId);
        SelectComboById(_cboCategory, b.CategoryId);
        SelectComboById(_cboPublisher, b.PublisherId);
        _numYear.Value = Math.Clamp(b.PublishYear, (int)_numYear.Minimum, (int)_numYear.Maximum);
        _txtShelf.Text = b.ShelfLocation;
        _numImportPrice.Value = Math.Clamp(b.ImportPrice, _numImportPrice.Minimum, _numImportPrice.Maximum);
        _numSalePrice.Value = Math.Clamp(b.SalePrice, _numSalePrice.Minimum, _numSalePrice.Maximum);
        _numStock.Value = Math.Clamp(b.StockQuantity, _numStock.Minimum, _numStock.Maximum);
        _numMinStock.Value = Math.Clamp(b.MinStockLevel, _numMinStock.Minimum, _numMinStock.Maximum);
        _cboStatus.SelectedIndex = b.Status == "DangBan" ? 0 : 1;
        _txtDesc.Text = b.Description;
    }

    private static void SelectComboById(ComboBox cbo, string id)
    {
        for (int i = 0; i < cbo.Items.Count; i++)
        {
            if (cbo.Items[i] is Author a && string.Equals(a.Id, id, StringComparison.OrdinalIgnoreCase))
            {
                cbo.SelectedIndex = i;
                return;
            }
            if (cbo.Items[i] is Category c && string.Equals(c.Id, id, StringComparison.OrdinalIgnoreCase))
            {
                cbo.SelectedIndex = i;
                return;
            }
            if (cbo.Items[i] is Publisher p && string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase))
            {
                cbo.SelectedIndex = i;
                return;
            }
        }
    }

    private void ClearForm()
    {
        _isEditing = false;
        _lblFormMode.Text = "Chế độ: Thêm mới";
        _lblFormMode.ForeColor = Theme.Accent;

        _txtId.ReadOnly = false;
        _txtId.BackColor = Color.White;
        _txtId.Text = _services.Books.GenerateNewId();

        _txtIsbn.Clear();
        _txtTitle.Clear();
        _txtShelf.Clear();
        _txtDesc.Clear();
        _numYear.Value = DateTime.Now.Year;
        _numImportPrice.Value = 50000;
        _numSalePrice.Value = 80000;
        _numStock.Value = 10;
        _numMinStock.Value = 5;
        _cboStatus.SelectedIndex = 0;
        if (_cboAuthor.Items.Count > 0) _cboAuthor.SelectedIndex = 0;
        if (_cboCategory.Items.Count > 0) _cboCategory.SelectedIndex = 0;
        if (_cboPublisher.Items.Count > 0) _cboPublisher.SelectedIndex = 0;
    }

    private Book ReadFromForm()
    {
        var selectedAuthor = _cboAuthor.SelectedItem as Author;
        return new Book
        {
            Id = _txtId.Text.Trim(),
            ISBN = _txtIsbn.Text.Trim(),
            Title = _txtTitle.Text.Trim(),
            AuthorId = selectedAuthor?.Id ?? "",
            Author = selectedAuthor?.FullName ?? "",
            CategoryId = (_cboCategory.SelectedItem as Category)?.Id ?? "",
            PublisherId = (_cboPublisher.SelectedItem as Publisher)?.Id ?? "",
            PublishYear = (int)_numYear.Value,
            ShelfLocation = _txtShelf.Text.Trim(),
            ImportPrice = _numImportPrice.Value,
            SalePrice = _numSalePrice.Value,
            StockQuantity = (int)_numStock.Value,
            MinStockLevel = (int)_numMinStock.Value,
            Status = _cboStatus.SelectedIndex == 0 ? "DangBan" : "NgungBan",
            Description = _txtDesc.Text.Trim()
        };
    }

    private void AddBook()
    {
        try
        {
            if (_isEditing)
            {
                Theme.ShowWarning("Bạn đang chọn một sách có sẵn. Hãy bấm 'Nhập mới' trước khi thêm đầu sách mới (hoặc bấm 'Sửa' để cập nhật).");
                return;
            }

            var book = ReadFromForm();
            var created = _services.Books.Add(book);
            LoadGrid();
            ClearForm();
            BooksChanged?.Invoke();
            Theme.ShowInfo($"Đã thêm sách '{created.Title}' (Mã: {created.Id}) vào Sach.xml.");
        }
        catch (Exception ex)
        {
            Theme.ShowError(ex.Message);
        }
    }

    private void UpdateBook()
    {
        if (!_isEditing)
        {
            Theme.ShowWarning("Vui lòng chọn một đầu sách trong bảng để sửa thông tin.");
            return;
        }

        try
        {
            var book = ReadFromForm();
            _services.Books.Update(book);
            LoadGrid();
            BooksChanged?.Invoke();
            Theme.ShowInfo($"Đã cập nhật thông tin sách '{book.Title}' vào Sach.xml.");
        }
        catch (Exception ex)
        {
            Theme.ShowError(ex.Message);
        }
    }

    private void DeleteBook()
    {
        if (!_isEditing || string.IsNullOrWhiteSpace(_txtId.Text))
        {
            Theme.ShowWarning("Vui lòng chọn sách cần xóa.");
            return;
        }

        if (!Theme.Confirm($"Bạn có chắc chắn muốn xóa sách '{_txtTitle.Text}' ({_txtId.Text}) khỏi Sach.xml?"))
            return;

        try
        {
            _services.Books.Delete(_txtId.Text.Trim(), _services.Invoices, _services.Imports);
            LoadGrid();
            ClearForm();
            BooksChanged?.Invoke();
            Theme.ShowInfo("Đã xóa sách khỏi tệp Sach.xml.");
        }
        catch (Exception ex)
        {
            Theme.ShowError(ex.Message);
        }
    }

    private void ExportXml()
    {
        using var sfd = new SaveFileDialog
        {
            Filter = "XML files (*.xml)|*.xml",
            FileName = $"DanhMucSach_HAEGIN_{DateTime.Now:yyyyMMdd}.xml"
        };
        if (sfd.ShowDialog() != DialogResult.OK) return;

        try
        {
            _services.Books.ExportBooksToXml(sfd.FileName, _displayed, _catMap, _pubMap);
            Theme.ShowInfo($"Đã xuất {_displayed.Count} đầu sách ra tệp XML:\n{sfd.FileName}");
        }
        catch (Exception ex)
        {
            Theme.ShowError(ex.Message);
        }
    }

    private void ExportCsv()
    {
        using var sfd = new SaveFileDialog
        {
            Filter = "CSV files (*.csv)|*.csv",
            FileName = $"DanhMucSach_HAEGIN_{DateTime.Now:yyyyMMdd}.csv"
        };
        if (sfd.ShowDialog() != DialogResult.OK) return;

        try
        {
            _services.Books.ExportBooksToCsv(sfd.FileName, _displayed, _catMap, _pubMap);
            Theme.ShowInfo($"Đã xuất {_displayed.Count} đầu sách ra tệp CSV:\n{sfd.FileName}");
        }
        catch (Exception ex)
        {
            Theme.ShowError(ex.Message);
        }
    }
}
