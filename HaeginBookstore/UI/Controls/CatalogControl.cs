using HaeginBookstore.Models;
using HaeginBookstore.Services;

namespace HaeginBookstore.UI.Controls;

public class CatalogControl : UserControl
{
    private readonly ServiceContainer _services;
    private readonly TabControl _tabs;

    public event Action? CatalogChanged;

    // Tab 1: Quản lý Tác giả (TacGia.xml)
    private readonly TextBox _txtAuthorSearch;
    private readonly Label _lblAuthorCount;
    private readonly Label _lblAuthorMode;
    private readonly DataGridView _dgvAuthor;
    private readonly TextBox _txtAuthorId;
    private readonly TextBox _txtAuthorName;
    private readonly NumericUpDown _numAuthorYear;
    private readonly TextBox _txtAuthorNation;
    private readonly TextBox _txtAuthorBio;
    private List<Author> _authors = new();
    private bool _editingAuthor;
    private bool _suppressAuthorSelect;

    // Tab 2: Quản lý Thể loại (TheLoai.xml)
    private readonly TextBox _txtCatSearch;
    private readonly Label _lblCatCount;
    private readonly Label _lblCatMode;
    private readonly DataGridView _dgvCat;
    private readonly TextBox _txtCatId;
    private readonly TextBox _txtCatName;
    private readonly TextBox _txtCatDesc;
    private readonly CheckBox _chkCatActive;
    private List<Category> _categories = new();
    private bool _editingCat;
    private bool _suppressCatSelect;

    // Tab 3: Nhà xuất bản (NhaXuatBan.xml)
    private readonly TextBox _txtPubSearch;
    private readonly Label _lblPubCount;
    private readonly Label _lblPubMode;
    private readonly DataGridView _dgvPub;
    private readonly TextBox _txtPubId;
    private readonly TextBox _txtPubName;
    private readonly TextBox _txtPubPhone;
    private readonly TextBox _txtPubEmail;
    private readonly TextBox _txtPubAddress;
    private List<Publisher> _publishers = new();
    private bool _editingPub;
    private bool _suppressPubSelect;

    public CatalogControl(ServiceContainer services)
    {
        _services = services;
        Dock = DockStyle.Fill;
        BackColor = Theme.PageBg;
        Padding = new Padding(14);

        _tabs = new TabControl { Dock = DockStyle.Fill, Font = Theme.FontBold };
        var tabAuthor = new TabPage("Quản lý Tác giả (TacGia.xml)") { BackColor = Theme.PageBg, Padding = new Padding(10) };
        var tabCat = new TabPage("Quản lý Thể loại (TheLoai.xml)") { BackColor = Theme.PageBg, Padding = new Padding(10) };
        var tabPub = new TabPage("Nhà xuất bản (NhaXuatBan.xml)") { BackColor = Theme.PageBg, Padding = new Padding(10) };

        // ===== TAB 1: QUẢN LÝ TÁC GIẢ (TacGia.xml) =====
        var authSplit = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        authSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 64));
        authSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36));

        var authLeft = Theme.CreateCardPanel(new Padding(14));
        authLeft.Dock = DockStyle.Fill;
        authLeft.Margin = new Padding(0, 0, 8, 0);

        var authHeader = new Panel { Dock = DockStyle.Top, Height = 32 };
        var lblAuthList = Theme.CreateSectionHeader("Danh sách tác giả (TacGia.xml)");
        lblAuthList.Location = new Point(0, 2);
        _lblAuthorCount = new Label { Text = "0 tác giả", Font = Theme.FontSmallBold, ForeColor = Theme.AccentDark, AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(authHeader.Width - 100, 6) };
        authHeader.Controls.AddRange(new Control[] { lblAuthList, _lblAuthorCount });

        var authSearchBar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(0, 4, 0, 4), WrapContents = false };
        _txtAuthorSearch = Theme.CreateTextBox("Tìm theo mã, tên tác giả, quốc tịch, năm sinh...", 310);
        _txtAuthorSearch.TextChanged += (_, _) => LoadAuthors();
        var btnAuthRefresh = Theme.CreateOutlineButton("Làm mới DS", 122, 32, Theme.Icons.Refresh);
        btnAuthRefresh.Click += (_, _) => { _txtAuthorSearch.Clear(); LoadAuthors(); ClearAuthorForm(); };
        authSearchBar.Controls.AddRange(new Control[] { _txtAuthorSearch, btnAuthRefresh });

        _dgvAuthor = new DataGridView { Dock = DockStyle.Fill };
        Theme.StyleDataGridView(_dgvAuthor);
        _dgvAuthor.SelectionChanged += (_, _) => OnAuthorSelected();

        authLeft.Controls.Add(_dgvAuthor);
        authLeft.Controls.Add(authSearchBar);
        authLeft.Controls.Add(authHeader);

        var authRight = Theme.CreateCardPanel(new Padding(16));
        authRight.Dock = DockStyle.Fill;
        authRight.Margin = new Padding(8, 0, 0, 0);

        var authFormHeader = new Panel { Dock = DockStyle.Top, Height = 32 };
        var lblAuthForm = Theme.CreateSectionHeader("Thông tin tác giả");
        lblAuthForm.Location = new Point(0, 2);
        _lblAuthorMode = new Label { Text = "Chế độ: Thêm mới", Font = Theme.FontSmallBold, ForeColor = Theme.Accent, AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(authFormHeader.Width - 135, 6) };
        authFormHeader.Controls.AddRange(new Control[] { lblAuthForm, _lblAuthorMode });

        _txtAuthorId = Theme.CreateTextBox("VD: TG18");
        _txtAuthorName = Theme.CreateTextBox("Nhập tên tác giả...");
        _numAuthorYear = new NumericUpDown { Minimum = 1000, Maximum = DateTime.Now.Year, Value = 1980, Font = Theme.FontBase, Height = 28 };
        _txtAuthorNation = Theme.CreateTextBox("VD: Việt Nam");
        _txtAuthorBio = new TextBox { Font = Theme.FontBase, Multiline = true, Height = 96, ScrollBars = ScrollBars.Vertical, BorderStyle = BorderStyle.FixedSingle };

        var authFormStack = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true };
        authFormStack.SizeChanged += (_, _) =>
        {
            int w = Math.Max(180, authFormStack.ClientSize.Width - 16);
            _txtAuthorId.Width = w;
            _txtAuthorName.Width = w;
            _numAuthorYear.Width = w;
            _txtAuthorNation.Width = w;
            _txtAuthorBio.Width = w;
        };
        authFormStack.Controls.AddRange(new Control[]
        {
            Theme.CreateFieldLabel("Mã tác giả (*)"), _txtAuthorId,
            Theme.CreateFieldLabel("Tên tác giả (*)"), _txtAuthorName,
            Theme.CreateFieldLabel("Năm sinh"), _numAuthorYear,
            Theme.CreateFieldLabel("Quốc tịch"), _txtAuthorNation,
            Theme.CreateFieldLabel("Ghi chú / Tiểu sử"), _txtAuthorBio
        });

        var authActions = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 50, Padding = new Padding(0, 8, 0, 0) };
        var btnAuthNew = Theme.CreateOutlineButton("Nhập mới", 106, 36, Theme.Icons.Refresh);
        btnAuthNew.Click += (_, _) => ClearAuthorForm();
        var btnAuthAdd = Theme.CreateButton("Thêm", Theme.Accent, 90, 36, Theme.Icons.Add);
        btnAuthAdd.Click += (_, _) => AddAuthor();
        var btnAuthUpd = Theme.CreateButton("Sửa", Theme.Success, 86, 36, Theme.Icons.Edit);
        btnAuthUpd.Click += (_, _) => UpdateAuthor();
        var btnAuthDel = Theme.CreateButton("Xóa", Theme.Danger, 86, 36, Theme.Icons.Delete);
        btnAuthDel.Click += (_, _) => DeleteAuthor();
        authActions.Controls.AddRange(new Control[] { btnAuthNew, btnAuthAdd, btnAuthUpd, btnAuthDel });

        authRight.Controls.Add(authFormStack);
        authRight.Controls.Add(authActions);
        authRight.Controls.Add(authFormHeader);

        authSplit.Controls.Add(authLeft, 0, 0);
        authSplit.Controls.Add(authRight, 1, 0);
        tabAuthor.Controls.Add(authSplit);

        // ===== TAB 2: QUẢN LÝ THỂ LOẠI (TheLoai.xml) =====
        var catSplit = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        catSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 64));
        catSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36));

        var catLeft = Theme.CreateCardPanel(new Padding(14));
        catLeft.Dock = DockStyle.Fill;
        catLeft.Margin = new Padding(0, 0, 8, 0);

        var catHeader = new Panel { Dock = DockStyle.Top, Height = 32 };
        var lblCatList = Theme.CreateSectionHeader("Danh sách thể loại (TheLoai.xml)");
        lblCatList.Location = new Point(0, 2);
        _lblCatCount = new Label { Text = "0 thể loại", Font = Theme.FontSmallBold, ForeColor = Theme.AccentDark, AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(catHeader.Width - 100, 6) };
        catHeader.Controls.AddRange(new Control[] { lblCatList, _lblCatCount });

        var catSearchBar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(0, 4, 0, 4), WrapContents = false };
        _txtCatSearch = Theme.CreateTextBox("Tìm theo mã thể loại, tên thể loại, mô tả...", 310);
        _txtCatSearch.TextChanged += (_, _) => LoadCategories();
        var btnCatRefresh = Theme.CreateOutlineButton("Làm mới DS", 122, 32, Theme.Icons.Refresh);
        btnCatRefresh.Click += (_, _) => { _txtCatSearch.Clear(); LoadCategories(); ClearCatForm(); };
        catSearchBar.Controls.AddRange(new Control[] { _txtCatSearch, btnCatRefresh });

        _dgvCat = new DataGridView { Dock = DockStyle.Fill };
        Theme.StyleDataGridView(_dgvCat);
        _dgvCat.SelectionChanged += (_, _) => OnCatSelected();

        catLeft.Controls.Add(_dgvCat);
        catLeft.Controls.Add(catSearchBar);
        catLeft.Controls.Add(catHeader);

        var catRight = Theme.CreateCardPanel(new Padding(16));
        catRight.Dock = DockStyle.Fill;
        catRight.Margin = new Padding(8, 0, 0, 0);

        var catFormHeader = new Panel { Dock = DockStyle.Top, Height = 32 };
        var lblCatForm = Theme.CreateSectionHeader("Thông tin thể loại");
        lblCatForm.Location = new Point(0, 2);
        _lblCatMode = new Label { Text = "Chế độ: Thêm mới", Font = Theme.FontSmallBold, ForeColor = Theme.Accent, AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(catFormHeader.Width - 135, 6) };
        catFormHeader.Controls.AddRange(new Control[] { lblCatForm, _lblCatMode });

        _txtCatId = Theme.CreateTextBox("VD: TL08");
        _txtCatName = Theme.CreateTextBox("VD: Tiểu thuyết trinh thám");
        _txtCatDesc = new TextBox { Font = Theme.FontBase, Multiline = true, Height = 104, ScrollBars = ScrollBars.Vertical, BorderStyle = BorderStyle.FixedSingle };
        _chkCatActive = new CheckBox { Text = "Đang sử dụng", Checked = true, Font = Theme.FontBase, AutoSize = true, Margin = new Padding(0, 10, 0, 10) };

        var catFormStack = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        catFormStack.SizeChanged += (_, _) =>
        {
            int w = Math.Max(180, catFormStack.ClientSize.Width - 16);
            _txtCatId.Width = w;
            _txtCatName.Width = w;
            _txtCatDesc.Width = w;
        };
        catFormStack.Controls.AddRange(new Control[]
        {
            Theme.CreateFieldLabel("Mã thể loại (*)"), _txtCatId,
            Theme.CreateFieldLabel("Tên thể loại (*)"), _txtCatName,
            Theme.CreateFieldLabel("Mô tả"), _txtCatDesc,
            _chkCatActive
        });

        var catActions = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 50, Padding = new Padding(0, 8, 0, 0) };
        var btnCatNew = Theme.CreateOutlineButton("Nhập mới", 106, 36, Theme.Icons.Refresh);
        btnCatNew.Click += (_, _) => ClearCatForm();
        var btnCatAdd = Theme.CreateButton("Thêm", Theme.Accent, 90, 36, Theme.Icons.Add);
        btnCatAdd.Click += (_, _) => AddCategory();
        var btnCatUpd = Theme.CreateButton("Sửa", Theme.Success, 86, 36, Theme.Icons.Edit);
        btnCatUpd.Click += (_, _) => UpdateCategory();
        var btnCatDel = Theme.CreateButton("Xóa", Theme.Danger, 86, 36, Theme.Icons.Delete);
        btnCatDel.Click += (_, _) => DeleteCategory();
        catActions.Controls.AddRange(new Control[] { btnCatNew, btnCatAdd, btnCatUpd, btnCatDel });

        catRight.Controls.Add(catFormStack);
        catRight.Controls.Add(catActions);
        catRight.Controls.Add(catFormHeader);

        catSplit.Controls.Add(catLeft, 0, 0);
        catSplit.Controls.Add(catRight, 1, 0);
        tabCat.Controls.Add(catSplit);

        // ===== TAB 3: NHÀ XUẤT BẢN (NhaXuatBan.xml) =====
        var pubSplit = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        pubSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 64));
        pubSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36));

        var pubLeft = Theme.CreateCardPanel(new Padding(14));
        pubLeft.Dock = DockStyle.Fill;
        pubLeft.Margin = new Padding(0, 0, 8, 0);

        var pubHeader = new Panel { Dock = DockStyle.Top, Height = 32 };
        var lblPubList = Theme.CreateSectionHeader("Danh sách nhà xuất bản (NhaXuatBan.xml)");
        lblPubList.Location = new Point(0, 2);
        _lblPubCount = new Label { Text = "0 NXB", Font = Theme.FontSmallBold, ForeColor = Theme.AccentDark, AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(pubHeader.Width - 100, 6) };
        pubHeader.Controls.AddRange(new Control[] { lblPubList, _lblPubCount });

        var pubSearchBar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(0, 4, 0, 4), WrapContents = false };
        _txtPubSearch = Theme.CreateTextBox("Tìm mã, tên nhà xuất bản, điện thoại, địa chỉ...", 310);
        _txtPubSearch.TextChanged += (_, _) => LoadPublishers();
        var btnPubRefresh = Theme.CreateOutlineButton("Làm mới DS", 122, 32, Theme.Icons.Refresh);
        btnPubRefresh.Click += (_, _) => { _txtPubSearch.Clear(); LoadPublishers(); ClearPubForm(); };
        pubSearchBar.Controls.AddRange(new Control[] { _txtPubSearch, btnPubRefresh });

        _dgvPub = new DataGridView { Dock = DockStyle.Fill };
        Theme.StyleDataGridView(_dgvPub);
        _dgvPub.SelectionChanged += (_, _) => OnPubSelected();

        pubLeft.Controls.Add(_dgvPub);
        pubLeft.Controls.Add(pubSearchBar);
        pubLeft.Controls.Add(pubHeader);

        var pubRight = Theme.CreateCardPanel(new Padding(16));
        pubRight.Dock = DockStyle.Fill;
        pubRight.Margin = new Padding(8, 0, 0, 0);

        var pubFormHeader = new Panel { Dock = DockStyle.Top, Height = 32 };
        var lblPubForm = Theme.CreateSectionHeader("Thông tin nhà xuất bản");
        lblPubForm.Location = new Point(0, 2);
        _lblPubMode = new Label { Text = "Chế độ: Thêm mới", Font = Theme.FontSmallBold, ForeColor = Theme.Accent, AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(pubFormHeader.Width - 135, 6) };
        pubFormHeader.Controls.AddRange(new Control[] { lblPubForm, _lblPubMode });

        _txtPubId = Theme.CreateTextBox("VD: NXB07");
        _txtPubName = Theme.CreateTextBox("VD: NXB Hội Nhà Văn");
        _txtPubPhone = Theme.CreateTextBox("Số điện thoại liên hệ");
        _txtPubEmail = Theme.CreateTextBox("Email liên hệ");
        _txtPubAddress = new TextBox { Font = Theme.FontBase, Multiline = true, Height = 72, BorderStyle = BorderStyle.FixedSingle };

        var pubFormStack = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        pubFormStack.SizeChanged += (_, _) =>
        {
            int w = Math.Max(180, pubFormStack.ClientSize.Width - 16);
            _txtPubId.Width = w;
            _txtPubName.Width = w;
            _txtPubPhone.Width = w;
            _txtPubEmail.Width = w;
            _txtPubAddress.Width = w;
        };
        pubFormStack.Controls.AddRange(new Control[]
        {
            Theme.CreateFieldLabel("Mã nhà xuất bản (*)"), _txtPubId,
            Theme.CreateFieldLabel("Tên nhà xuất bản (*)"), _txtPubName,
            Theme.CreateFieldLabel("Điện thoại"), _txtPubPhone,
            Theme.CreateFieldLabel("Email"), _txtPubEmail,
            Theme.CreateFieldLabel("Địa chỉ"), _txtPubAddress
        });

        var pubActions = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 50, Padding = new Padding(0, 8, 0, 0) };
        var btnPubNew = Theme.CreateOutlineButton("Nhập mới", 106, 36, Theme.Icons.Refresh);
        btnPubNew.Click += (_, _) => ClearPubForm();
        var btnPubAdd = Theme.CreateButton("Thêm", Theme.Accent, 90, 36, Theme.Icons.Add);
        btnPubAdd.Click += (_, _) => AddPublisher();
        var btnPubUpd = Theme.CreateButton("Sửa", Theme.Success, 86, 36, Theme.Icons.Edit);
        btnPubUpd.Click += (_, _) => UpdatePublisher();
        var btnPubDel = Theme.CreateButton("Xóa", Theme.Danger, 86, 36, Theme.Icons.Delete);
        btnPubDel.Click += (_, _) => DeletePublisher();
        pubActions.Controls.AddRange(new Control[] { btnPubNew, btnPubAdd, btnPubUpd, btnPubDel });

        pubRight.Controls.Add(pubFormStack);
        pubRight.Controls.Add(pubActions);
        pubRight.Controls.Add(pubFormHeader);

        pubSplit.Controls.Add(pubLeft, 0, 0);
        pubSplit.Controls.Add(pubRight, 1, 0);
        tabPub.Controls.Add(pubSplit);

        _tabs.TabPages.Add(tabAuthor);
        _tabs.TabPages.Add(tabCat);
        _tabs.TabPages.Add(tabPub);
        Controls.Add(_tabs);

        ReloadAll();
    }

    public void SelectTab(int index)
    {
        if (index >= 0 && index < _tabs.TabPages.Count)
        {
            _tabs.SelectedIndex = index;
        }
    }

    public void ReloadAll()
    {
        LoadAuthors();
        LoadCategories();
        LoadPublishers();
        ClearAuthorForm();
        ClearCatForm();
        ClearPubForm();
    }

    private void NotifyChanged() => CatalogChanged?.Invoke();

    // ===== LOAD DATA =====
    private void LoadAuthors()
    {
        _authors = _services.Authors.Search(_txtAuthorSearch.Text);
        var books = _services.Books.GetAll();
        _lblAuthorCount.Text = $"{_authors.Count} tác giả";

        _suppressAuthorSelect = true;
        _dgvAuthor.DataSource = _authors.Select(a => new
        {
            Ma = a.Id,
            TenTacGia = a.FullName,
            NamSinh = a.BirthYear,
            QuocTich = a.Nationality,
            SoSach = books.Count(b => string.Equals(b.AuthorId, a.Id, StringComparison.OrdinalIgnoreCase)),
            GhiChu = a.Biography
        }).ToList();

        if (_dgvAuthor.Columns.Count >= 6)
        {
            _dgvAuthor.Columns[0].HeaderText = "Mã TG";
            _dgvAuthor.Columns[0].FillWeight = 10;
            _dgvAuthor.Columns[1].HeaderText = "Tên tác giả";
            _dgvAuthor.Columns[1].FillWeight = 24;
            _dgvAuthor.Columns[2].HeaderText = "Năm sinh";
            _dgvAuthor.Columns[2].FillWeight = 11;
            _dgvAuthor.Columns[3].HeaderText = "Quốc tịch";
            _dgvAuthor.Columns[3].FillWeight = 15;
            _dgvAuthor.Columns[4].HeaderText = "Số sách";
            _dgvAuthor.Columns[4].FillWeight = 10;
            _dgvAuthor.Columns[5].HeaderText = "Ghi chú";
            _dgvAuthor.Columns[5].FillWeight = 30;
        }
        _dgvAuthor.ClearSelection();
        _suppressAuthorSelect = false;
    }

    private void LoadCategories()
    {
        _categories = _services.Categories.Search(_txtCatSearch.Text);
        var books = _services.Books.GetAll();
        _lblCatCount.Text = $"{_categories.Count} thể loại";

        _suppressCatSelect = true;
        _dgvCat.DataSource = _categories.Select(c => new
        {
            Ma = c.Id,
            TenTheLoai = c.Name,
            SoDauSach = books.Count(b => string.Equals(b.CategoryId, c.Id, StringComparison.OrdinalIgnoreCase)),
            MoTa = c.Description,
            TrangThai = c.IsActive ? "Hoạt động" : "Tạm ẩn"
        }).ToList();

        if (_dgvCat.Columns.Count >= 5)
        {
            _dgvCat.Columns[0].HeaderText = "Mã TL";
            _dgvCat.Columns[0].FillWeight = 11;
            _dgvCat.Columns[1].HeaderText = "Tên thể loại";
            _dgvCat.Columns[1].FillWeight = 26;
            _dgvCat.Columns[2].HeaderText = "Số sách";
            _dgvCat.Columns[2].FillWeight = 11;
            _dgvCat.Columns[3].HeaderText = "Mô tả";
            _dgvCat.Columns[3].FillWeight = 38;
            _dgvCat.Columns[4].HeaderText = "Trạng thái";
            _dgvCat.Columns[4].FillWeight = 14;
        }
        _dgvCat.ClearSelection();
        _suppressCatSelect = false;
    }

    private void LoadPublishers()
    {
        string kw = _txtPubSearch.Text.Trim();
        _publishers = _services.Publishers.GetAll()
            .Where(p => string.IsNullOrEmpty(kw) ||
                        p.Id.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                        p.Name.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                        p.Phone.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                        p.Address.Contains(kw, StringComparison.OrdinalIgnoreCase))
            .ToList();
        var books = _services.Books.GetAll();
        _lblPubCount.Text = $"{_publishers.Count} NXB";

        _suppressPubSelect = true;
        _dgvPub.DataSource = _publishers.Select(p => new
        {
            Ma = p.Id,
            TenNXB = p.Name,
            SoDauSach = books.Count(b => string.Equals(b.PublisherId, p.Id, StringComparison.OrdinalIgnoreCase)),
            DienThoai = p.Phone,
            DiaChi = p.Address
        }).ToList();

        if (_dgvPub.Columns.Count >= 5)
        {
            _dgvPub.Columns[0].HeaderText = "Mã NXB";
            _dgvPub.Columns[0].FillWeight = 12;
            _dgvPub.Columns[1].HeaderText = "Nhà xuất bản";
            _dgvPub.Columns[1].FillWeight = 26;
            _dgvPub.Columns[2].HeaderText = "Số sách";
            _dgvPub.Columns[2].FillWeight = 12;
            _dgvPub.Columns[3].HeaderText = "Điện thoại";
            _dgvPub.Columns[3].FillWeight = 18;
            _dgvPub.Columns[4].HeaderText = "Địa chỉ";
            _dgvPub.Columns[4].FillWeight = 32;
        }
        _dgvPub.ClearSelection();
        _suppressPubSelect = false;
    }

    // ===== AUTHOR HANDLERS =====
    private void OnAuthorSelected()
    {
        if (_suppressAuthorSelect) return;
        if (_dgvAuthor.CurrentRow == null || _dgvAuthor.CurrentRow.Index < 0 || _dgvAuthor.CurrentRow.Index >= _authors.Count) return;

        var a = _authors[_dgvAuthor.CurrentRow.Index];
        _editingAuthor = true;
        _lblAuthorMode.Text = $"Đang sửa: {a.Id}";
        _lblAuthorMode.ForeColor = Theme.Success;

        _txtAuthorId.Text = a.Id;
        _txtAuthorId.ReadOnly = true;
        _txtAuthorId.BackColor = Theme.PageBg;
        _txtAuthorName.Text = a.FullName;
        _numAuthorYear.Value = Math.Clamp(a.BirthYear, (int)_numAuthorYear.Minimum, (int)_numAuthorYear.Maximum);
        _txtAuthorNation.Text = a.Nationality;
        _txtAuthorBio.Text = a.Biography;
    }

    private void ClearAuthorForm()
    {
        _editingAuthor = false;
        _lblAuthorMode.Text = "Chế độ: Thêm mới";
        _lblAuthorMode.ForeColor = Theme.Accent;

        _txtAuthorId.ReadOnly = false;
        _txtAuthorId.BackColor = Color.White;
        _txtAuthorId.Text = _services.Authors.GenerateNewId();
        _txtAuthorName.Clear();
        _numAuthorYear.Value = 1980;
        _txtAuthorNation.Text = "Việt Nam";
        _txtAuthorBio.Clear();
    }

    private void AddAuthor()
    {
        try
        {
            if (_editingAuthor)
            {
                Theme.ShowWarning("Bạn đang chọn một tác giả có sẵn. Hãy bấm 'Nhập mới' trước khi thêm tác giả mới (hoặc bấm 'Sửa' để cập nhật).");
                return;
            }

            var a = new Author
            {
                Id = _txtAuthorId.Text.Trim(),
                FullName = _txtAuthorName.Text.Trim(),
                BirthYear = (int)_numAuthorYear.Value,
                Nationality = _txtAuthorNation.Text.Trim(),
                Biography = _txtAuthorBio.Text.Trim()
            };
            var created = _services.Authors.Add(a);
            LoadAuthors();
            ClearAuthorForm();
            NotifyChanged();
            Theme.ShowInfo($"Đã thêm tác giả '{created.FullName}' (Mã: {created.Id}) vào TacGia.xml.");
        }
        catch (Exception ex) { Theme.ShowError(ex.Message); }
    }

    private void UpdateAuthor()
    {
        if (!_editingAuthor) { Theme.ShowWarning("Vui lòng chọn tác giả cần sửa."); return; }
        try
        {
            _services.Authors.Update(new Author
            {
                Id = _txtAuthorId.Text.Trim(),
                FullName = _txtAuthorName.Text.Trim(),
                BirthYear = (int)_numAuthorYear.Value,
                Nationality = _txtAuthorNation.Text.Trim(),
                Biography = _txtAuthorBio.Text.Trim()
            });
            LoadAuthors();
            NotifyChanged();
            Theme.ShowInfo("Đã cập nhật thông tin tác giả trong TacGia.xml.");
        }
        catch (Exception ex) { Theme.ShowError(ex.Message); }
    }

    private void DeleteAuthor()
    {
        if (!_editingAuthor) { Theme.ShowWarning("Vui lòng chọn tác giả cần xóa."); return; }
        if (!Theme.Confirm($"Xóa tác giả '{_txtAuthorName.Text}' ({_txtAuthorId.Text}) khỏi TacGia.xml?")) return;
        try
        {
            _services.Authors.Delete(_txtAuthorId.Text.Trim(), _services.Books);
            LoadAuthors();
            ClearAuthorForm();
            NotifyChanged();
            Theme.ShowInfo("Đã xóa tác giả khỏi TacGia.xml.");
        }
        catch (Exception ex) { Theme.ShowError(ex.Message); }
    }

    // ===== CATEGORY HANDLERS =====
    private void OnCatSelected()
    {
        if (_suppressCatSelect) return;
        if (_dgvCat.CurrentRow == null || _dgvCat.CurrentRow.Index < 0 || _dgvCat.CurrentRow.Index >= _categories.Count) return;

        var c = _categories[_dgvCat.CurrentRow.Index];
        _editingCat = true;
        _lblCatMode.Text = $"Đang sửa: {c.Id}";
        _lblCatMode.ForeColor = Theme.Success;

        _txtCatId.Text = c.Id;
        _txtCatId.ReadOnly = true;
        _txtCatId.BackColor = Theme.PageBg;
        _txtCatName.Text = c.Name;
        _txtCatDesc.Text = c.Description;
        _chkCatActive.Checked = c.IsActive;
    }

    private void ClearCatForm()
    {
        _editingCat = false;
        _lblCatMode.Text = "Chế độ: Thêm mới";
        _lblCatMode.ForeColor = Theme.Accent;

        _txtCatId.ReadOnly = false;
        _txtCatId.BackColor = Color.White;
        _txtCatId.Text = _services.Categories.GenerateNewId();
        _txtCatName.Clear();
        _txtCatDesc.Clear();
        _chkCatActive.Checked = true;
    }

    private void AddCategory()
    {
        try
        {
            if (_editingCat)
            {
                Theme.ShowWarning("Bạn đang chọn một thể loại có sẵn. Hãy bấm 'Nhập mới' trước khi thêm thể loại mới (hoặc bấm 'Sửa' để cập nhật).");
                return;
            }

            var cat = new Category
            {
                Id = _txtCatId.Text.Trim(),
                Name = _txtCatName.Text.Trim(),
                Description = _txtCatDesc.Text.Trim(),
                IsActive = _chkCatActive.Checked
            };
            var created = _services.Categories.Add(cat);
            LoadCategories();
            ClearCatForm();
            NotifyChanged();
            Theme.ShowInfo($"Đã thêm thể loại '{created.Name}' (Mã: {created.Id}) vào TheLoai.xml.");
        }
        catch (Exception ex) { Theme.ShowError(ex.Message); }
    }

    private void UpdateCategory()
    {
        if (!_editingCat) { Theme.ShowWarning("Vui lòng chọn thể loại cần sửa."); return; }
        try
        {
            _services.Categories.Update(new Category
            {
                Id = _txtCatId.Text.Trim(),
                Name = _txtCatName.Text.Trim(),
                Description = _txtCatDesc.Text.Trim(),
                IsActive = _chkCatActive.Checked
            });
            LoadCategories();
            NotifyChanged();
            Theme.ShowInfo("Đã cập nhật thể loại trong TheLoai.xml.");
        }
        catch (Exception ex) { Theme.ShowError(ex.Message); }
    }

    private void DeleteCategory()
    {
        if (!_editingCat) { Theme.ShowWarning("Vui lòng chọn thể loại cần xóa."); return; }
        if (!Theme.Confirm($"Xóa thể loại '{_txtCatName.Text}' ({_txtCatId.Text}) khỏi TheLoai.xml?")) return;
        try
        {
            _services.Categories.Delete(_txtCatId.Text.Trim(), _services.Books);
            LoadCategories();
            ClearCatForm();
            NotifyChanged();
            Theme.ShowInfo("Đã xóa thể loại khỏi TheLoai.xml.");
        }
        catch (Exception ex) { Theme.ShowError(ex.Message); }
    }

    // ===== PUBLISHER HANDLERS =====
    private void OnPubSelected()
    {
        if (_suppressPubSelect) return;
        if (_dgvPub.CurrentRow == null || _dgvPub.CurrentRow.Index < 0 || _dgvPub.CurrentRow.Index >= _publishers.Count) return;

        var p = _publishers[_dgvPub.CurrentRow.Index];
        _editingPub = true;
        _lblPubMode.Text = $"Đang sửa: {p.Id}";
        _lblPubMode.ForeColor = Theme.Success;

        _txtPubId.Text = p.Id;
        _txtPubId.ReadOnly = true;
        _txtPubId.BackColor = Theme.PageBg;
        _txtPubName.Text = p.Name;
        _txtPubPhone.Text = p.Phone;
        _txtPubEmail.Text = p.Email;
        _txtPubAddress.Text = p.Address;
    }

    private void ClearPubForm()
    {
        _editingPub = false;
        _lblPubMode.Text = "Chế độ: Thêm mới";
        _lblPubMode.ForeColor = Theme.Accent;

        _txtPubId.ReadOnly = false;
        _txtPubId.BackColor = Color.White;
        _txtPubId.Text = _services.Publishers.GenerateNewId();
        _txtPubName.Clear();
        _txtPubPhone.Clear();
        _txtPubEmail.Clear();
        _txtPubAddress.Clear();
    }

    private void AddPublisher()
    {
        try
        {
            if (_editingPub)
            {
                Theme.ShowWarning("Bạn đang chọn một NXB có sẵn. Hãy bấm 'Nhập mới' trước khi thêm NXB mới.");
                return;
            }

            var p = new Publisher
            {
                Id = _txtPubId.Text.Trim(),
                Name = _txtPubName.Text.Trim(),
                Phone = _txtPubPhone.Text.Trim(),
                Email = _txtPubEmail.Text.Trim(),
                Address = _txtPubAddress.Text.Trim()
            };
            var created = _services.Publishers.Add(p);
            LoadPublishers();
            ClearPubForm();
            NotifyChanged();
            Theme.ShowInfo($"Đã thêm nhà xuất bản '{created.Name}' vào NhaXuatBan.xml.");
        }
        catch (Exception ex) { Theme.ShowError(ex.Message); }
    }

    private void UpdatePublisher()
    {
        if (!_editingPub) { Theme.ShowWarning("Vui lòng chọn nhà xuất bản cần sửa."); return; }
        try
        {
            _services.Publishers.Update(new Publisher
            {
                Id = _txtPubId.Text.Trim(),
                Name = _txtPubName.Text.Trim(),
                Phone = _txtPubPhone.Text.Trim(),
                Email = _txtPubEmail.Text.Trim(),
                Address = _txtPubAddress.Text.Trim()
            });
            LoadPublishers();
            NotifyChanged();
            Theme.ShowInfo("Đã cập nhật nhà xuất bản trong NhaXuatBan.xml.");
        }
        catch (Exception ex) { Theme.ShowError(ex.Message); }
    }

    private void DeletePublisher()
    {
        if (!_editingPub) { Theme.ShowWarning("Vui lòng chọn nhà xuất bản cần xóa."); return; }
        if (!Theme.Confirm($"Xóa nhà xuất bản '{_txtPubName.Text}'?")) return;
        try
        {
            _services.Publishers.Delete(_txtPubId.Text.Trim(), _services.Books, _services.Imports);
            LoadPublishers();
            ClearPubForm();
            NotifyChanged();
            Theme.ShowInfo("Đã xóa nhà xuất bản khỏi NhaXuatBan.xml.");
        }
        catch (Exception ex) { Theme.ShowError(ex.Message); }
    }
}
