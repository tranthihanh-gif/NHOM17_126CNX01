using HaeginBookstore.Models;
using HaeginBookstore.Services;
using HaeginBookstore.Utils;

namespace HaeginBookstore.UI.Controls;

public class CustomersControl : UserControl
{
    private readonly ServiceContainer _services;

    public event Action? CustomerChanged;

    private readonly TextBox _txtSearch;
    private readonly ComboBox _cboFilterTier;
    private readonly Label _lblCount;
    private readonly DataGridView _dgvCustomers;
    private readonly DataGridView _dgvPurchaseHistory;

    private readonly Label _lblFormMode;
    private readonly TextBox _txtId;
    private readonly TextBox _txtFullName;
    private readonly TextBox _txtPhone;
    private readonly TextBox _txtEmail;
    private readonly TextBox _txtAddress;
    private readonly Label _lblMembershipSummary;

    private List<Customer> _displayed = new();
    private bool _isEditing;
    private bool _suppressSelect;

    public CustomersControl(ServiceContainer services)
    {
        _services = services;
        Dock = DockStyle.Fill;
        BackColor = Theme.PageBg;
        Padding = new Padding(14);

        var split = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 64));
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36));

        // ===== BÊN TRÁI: DANH SÁCH KHÁCH HÀNG + LỊCH SỬ MUA HÀNG =====
        var leftStack = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = new Padding(0, 0, 8, 0) };
        leftStack.RowStyles.Add(new RowStyle(SizeType.Percent, 62));
        leftStack.RowStyles.Add(new RowStyle(SizeType.Percent, 38));

        var listCard = Theme.CreateCardPanel(new Padding(14));
        listCard.Dock = DockStyle.Fill;
        listCard.Margin = new Padding(0, 0, 0, 8);

        var headerPanel = new Panel { Dock = DockStyle.Top, Height = 32 };
        var lblListTitle = Theme.CreateSectionHeader("Danh sách khách hàng (KhachHang.xml)");
        lblListTitle.Location = new Point(0, 2);
        _lblCount = new Label
        {
            Text = "0 khách hàng",
            Font = Theme.FontSmallBold,
            ForeColor = Theme.AccentDark,
            AutoSize = true,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(headerPanel.Width - 120, 6)
        };
        headerPanel.Controls.AddRange(new Control[] { lblListTitle, _lblCount });

        var filterBar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(0, 4, 0, 4), WrapContents = false };
        _txtSearch = Theme.CreateTextBox("Tìm theo họ tên, số điện thoại, mã KH, email...", 265);
        _txtSearch.TextChanged += (_, _) => LoadGrid();

        _cboFilterTier = Theme.CreateComboBox(140);
        _cboFilterTier.Items.AddRange(new object[] { "Tất cả hạng", "Thường", "Bạc", "Vàng", "Kim Cương" });
        _cboFilterTier.SelectedIndex = 0;
        _cboFilterTier.SelectedIndexChanged += (_, _) => LoadGrid();

        var btnRefresh = Theme.CreateOutlineButton("Làm mới DS", 122, 32, Theme.Icons.Refresh);
        btnRefresh.Click += (_, _) =>
        {
            _txtSearch.Clear();
            _cboFilterTier.SelectedIndex = 0;
            ReloadAll();
        };

        filterBar.Controls.AddRange(new Control[] { _txtSearch, _cboFilterTier, btnRefresh });

        _dgvCustomers = new DataGridView { Dock = DockStyle.Fill };
        Theme.StyleDataGridView(_dgvCustomers);
        _dgvCustomers.SelectionChanged += (_, _) => OnSelected();

        listCard.Controls.Add(_dgvCustomers);
        listCard.Controls.Add(filterBar);
        listCard.Controls.Add(headerPanel);

        var histCard = Theme.CreateCardPanel(new Padding(14));
        histCard.Dock = DockStyle.Fill;
        var lblHist = Theme.CreateSectionHeader("Lịch sử hóa đơn của khách đang chọn (HoaDon.xml)");
        lblHist.Dock = DockStyle.Top;
        lblHist.Height = 28;
        _dgvPurchaseHistory = new DataGridView { Dock = DockStyle.Fill };
        Theme.StyleDataGridView(_dgvPurchaseHistory);
        histCard.Controls.Add(_dgvPurchaseHistory);
        histCard.Controls.Add(lblHist);

        leftStack.Controls.Add(listCard, 0, 0);
        leftStack.Controls.Add(histCard, 0, 1);

        // ===== BÊN PHẢI: FORM THÔNG TIN KHÁCH HÀNG =====
        var rightCard = Theme.CreateCardPanel(new Padding(16));
        rightCard.Dock = DockStyle.Fill;
        rightCard.Margin = new Padding(8, 0, 0, 0);

        var formHeader = new Panel { Dock = DockStyle.Top, Height = 32 };
        var lblForm = Theme.CreateSectionHeader("Thông tin khách hàng");
        lblForm.Location = new Point(0, 2);
        _lblFormMode = new Label
        {
            Text = "Chế độ: Thêm mới",
            Font = Theme.FontSmallBold,
            ForeColor = Theme.Accent,
            AutoSize = true,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(formHeader.Width - 135, 6)
        };
        formHeader.Controls.AddRange(new Control[] { lblForm, _lblFormMode });

        _txtId = Theme.CreateTextBox("VD: KH009");
        _txtFullName = Theme.CreateTextBox("Nhập họ và tên khách hàng");
        _txtPhone = Theme.CreateTextBox("VD: 0909123456");
        _txtEmail = Theme.CreateTextBox("VD: khachhang@gmail.com");
        _txtAddress = new TextBox { Font = Theme.FontBase, Multiline = true, Height = 78, ScrollBars = ScrollBars.Vertical, BorderStyle = BorderStyle.FixedSingle };

        _lblMembershipSummary = new Label
        {
            Text = "Hạng: Thường (0%)  •  Điểm: 0  •  Chi tiêu: 0 đ\n(Tự động thăng hạng: Bạc ≥ 500k, Vàng ≥ 2tr, Kim Cương ≥ 5tr)",
            Font = Theme.FontSmall,
            ForeColor = Theme.AccentDark,
            AutoSize = false,
            Height = 48,
            Margin = new Padding(0, 12, 0, 6)
        };

        var stack = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true };
        stack.SizeChanged += (_, _) =>
        {
            int w = Math.Max(180, stack.ClientSize.Width - 16);
            _txtId.Width = w;
            _txtFullName.Width = w;
            _txtPhone.Width = w;
            _txtEmail.Width = w;
            _txtAddress.Width = w;
            _lblMembershipSummary.Width = w;
        };

        stack.Controls.AddRange(new Control[]
        {
            Theme.CreateFieldLabel("Mã khách hàng (*)"), _txtId,
            Theme.CreateFieldLabel("Họ và tên (*)"), _txtFullName,
            Theme.CreateFieldLabel("Số điện thoại (*) — 10-11 chữ số"), _txtPhone,
            Theme.CreateFieldLabel("Email — VD: ten@gmail.com"), _txtEmail,
            Theme.CreateFieldLabel("Địa chỉ"), _txtAddress,
            _lblMembershipSummary
        });

        var actions = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 50, Padding = new Padding(0, 8, 0, 0) };
        var btnNew = Theme.CreateOutlineButton("Nhập mới", 106, 36, Theme.Icons.Refresh);
        btnNew.Click += (_, _) => ClearForm();
        var btnAdd = Theme.CreateButton("Thêm", Theme.Accent, 90, 36, Theme.Icons.Add);
        btnAdd.Click += (_, _) => AddCustomer();
        var btnUpd = Theme.CreateButton("Sửa", Theme.Success, 86, 36, Theme.Icons.Edit);
        btnUpd.Click += (_, _) => UpdateCustomer();
        var btnDel = Theme.CreateButton("Xóa", Theme.Danger, 86, 36, Theme.Icons.Delete);
        btnDel.Click += (_, _) => DeleteCustomer();
        actions.Controls.AddRange(new Control[] { btnNew, btnAdd, btnUpd, btnDel });

        rightCard.Controls.Add(stack);
        rightCard.Controls.Add(actions);
        rightCard.Controls.Add(formHeader);

        split.Controls.Add(leftStack, 0, 0);
        split.Controls.Add(rightCard, 1, 0);
        Controls.Add(split);

        ReloadAll();
    }

    public void ReloadAll()
    {
        LoadGrid();
        ClearForm();
    }

    private void LoadGrid()
    {
        string tier = _cboFilterTier.SelectedIndex switch
        {
            1 => "Thuong",
            2 => "Bac",
            3 => "Vang",
            4 => "KimCuong",
            _ => "ALL"
        };

        _displayed = _services.Customers.Search(_txtSearch.Text, tier);
        _lblCount.Text = $"{_displayed.Count} khách hàng";

        _suppressSelect = true;
        _dgvCustomers.DataSource = _displayed.Select(c => new
        {
            Ma = c.Id,
            HoTen = c.FullName,
            SDT = c.Phone,
            Email = c.Email,
            DiaChi = c.Address,
            Hang = c.TierDisplay,
            ChiTieu = FormatHelper.Currency(c.TotalSpent)
        }).ToList();

        if (_dgvCustomers.Columns.Count >= 7)
        {
            _dgvCustomers.Columns[0].HeaderText = "Mã KH";
            _dgvCustomers.Columns[0].FillWeight = 10;
            _dgvCustomers.Columns[1].HeaderText = "Họ và tên";
            _dgvCustomers.Columns[1].FillWeight = 20;
            _dgvCustomers.Columns[2].HeaderText = "Điện thoại";
            _dgvCustomers.Columns[2].FillWeight = 14;
            _dgvCustomers.Columns[3].HeaderText = "Email";
            _dgvCustomers.Columns[3].FillWeight = 18;
            _dgvCustomers.Columns[4].HeaderText = "Địa chỉ";
            _dgvCustomers.Columns[4].FillWeight = 18;
            _dgvCustomers.Columns[5].HeaderText = "Hạng";
            _dgvCustomers.Columns[5].FillWeight = 9;
            _dgvCustomers.Columns[6].HeaderText = "Tổng chi";
            _dgvCustomers.Columns[6].FillWeight = 13;
        }
        _dgvCustomers.ClearSelection();
        _suppressSelect = false;
    }

    private void OnSelected()
    {
        if (_suppressSelect) return;
        if (_dgvCustomers.CurrentRow == null || _dgvCustomers.CurrentRow.Index < 0 || _dgvCustomers.CurrentRow.Index >= _displayed.Count)
            return;

        var c = _displayed[_dgvCustomers.CurrentRow.Index];
        _isEditing = true;
        _lblFormMode.Text = $"Đang sửa: {c.Id}";
        _lblFormMode.ForeColor = Theme.Success;

        _txtId.Text = c.Id;
        _txtId.ReadOnly = true;
        _txtId.BackColor = Theme.PageBg;
        _txtFullName.Text = c.FullName;
        _txtPhone.Text = c.Phone;
        _txtEmail.Text = c.Email;
        _txtAddress.Text = c.Address;
        _lblMembershipSummary.Text =
            $"Hạng: {c.TierDisplay} (Ưu đãi {c.DefaultDiscountPercent}%)  •  Điểm: {c.LoyaltyPoints}  •  Tổng chi: {FormatHelper.Currency(c.TotalSpent)}\nNgày tham gia: {FormatHelper.Date(c.CreatedDate)}";

        var invoices = _services.Invoices.Search(customerId: c.Id);
        _dgvPurchaseHistory.DataSource = invoices.Select(i => new
        {
            MaHD = i.Id,
            NgayMua = FormatHelper.DateTimeFull(i.InvoiceDate),
            SoSach = i.Items.Sum(x => x.Quantity),
            ThanhToan = i.PaymentMethod,
            TongTien = FormatHelper.Currency(i.TotalAmount),
            TrangThai = i.StatusDisplay
        }).ToList();

        if (_dgvPurchaseHistory.Columns.Count >= 6)
        {
            _dgvPurchaseHistory.Columns[0].HeaderText = "Mã HĐ";
            _dgvPurchaseHistory.Columns[1].HeaderText = "Ngày mua";
            _dgvPurchaseHistory.Columns[2].HeaderText = "SL sách";
            _dgvPurchaseHistory.Columns[3].HeaderText = "Thanh toán";
            _dgvPurchaseHistory.Columns[4].HeaderText = "Tổng tiền";
            _dgvPurchaseHistory.Columns[5].HeaderText = "Trạng thái";
        }
    }

    private void ClearForm()
    {
        _isEditing = false;
        _lblFormMode.Text = "Chế độ: Thêm mới";
        _lblFormMode.ForeColor = Theme.Accent;

        _txtId.ReadOnly = false;
        _txtId.BackColor = Color.White;
        _txtId.Text = _services.Customers.GenerateNewId();
        _txtFullName.Clear();
        _txtPhone.Clear();
        _txtEmail.Clear();
        _txtAddress.Clear();
        _dgvPurchaseHistory.DataSource = null;
        _lblMembershipSummary.Text = "Hạng: Thường (0%)  •  Điểm: 0  •  Chi tiêu: 0 đ\n(Tự động thăng hạng: Bạc ≥ 500k, Vàng ≥ 2tr, Kim Cương ≥ 5tr)";
    }

    private void AddCustomer()
    {
        try
        {
            if (_isEditing)
            {
                Theme.ShowWarning("Bạn đang chọn một khách hàng có sẵn. Hãy bấm 'Nhập mới' trước khi thêm mới (hoặc bấm 'Sửa' để cập nhật).");
                return;
            }

            var c = new Customer
            {
                Id = _txtId.Text.Trim(),
                FullName = _txtFullName.Text.Trim(),
                Phone = _txtPhone.Text.Trim(),
                Email = _txtEmail.Text.Trim(),
                Address = _txtAddress.Text.Trim()
            };
            var created = _services.Customers.Add(c);
            LoadGrid();
            ClearForm();
            CustomerChanged?.Invoke();
            Theme.ShowInfo($"Đã thêm khách hàng '{created.FullName}' (Mã: {created.Id}) vào KhachHang.xml.");
        }
        catch (Exception ex) { Theme.ShowError(ex.Message); }
    }

    private void UpdateCustomer()
    {
        if (!_isEditing) { Theme.ShowWarning("Vui lòng chọn khách hàng cần sửa."); return; }
        try
        {
            _services.Customers.Update(new Customer
            {
                Id = _txtId.Text.Trim(),
                FullName = _txtFullName.Text.Trim(),
                Phone = _txtPhone.Text.Trim(),
                Email = _txtEmail.Text.Trim(),
                Address = _txtAddress.Text.Trim()
            });
            LoadGrid();
            CustomerChanged?.Invoke();
            Theme.ShowInfo("Đã cập nhật thông tin khách hàng trong KhachHang.xml.");
        }
        catch (Exception ex) { Theme.ShowError(ex.Message); }
    }

    private void DeleteCustomer()
    {
        if (!_isEditing) { Theme.ShowWarning("Vui lòng chọn khách hàng cần xóa."); return; }
        if (!Theme.Confirm($"Xóa khách hàng '{_txtFullName.Text}' ({_txtId.Text}) khỏi KhachHang.xml?")) return;
        try
        {
            _services.Customers.Delete(_txtId.Text.Trim(), _services.Invoices);
            LoadGrid();
            ClearForm();
            CustomerChanged?.Invoke();
            Theme.ShowInfo("Đã xóa khách hàng khỏi KhachHang.xml.");
        }
        catch (Exception ex) { Theme.ShowError(ex.Message); }
    }
}
