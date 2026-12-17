using HaeginBookstore.Models;
using HaeginBookstore.Services;
using HaeginBookstore.Utils;

namespace HaeginBookstore.UI.Controls;

public class AdminXmlControl : UserControl
{
    private readonly ServiceContainer _services;
    private readonly User _currentUser;

    public event Action? DataRestored;

    // Tab Nhân viên
    private readonly DataGridView _dgvUsers;
    private readonly TextBox _txtUserId;
    private readonly TextBox _txtUsername;
    private readonly TextBox _txtPassword;
    private readonly TextBox _txtFullName;
    private readonly ComboBox _cboRole;
    private readonly TextBox _txtPhone;
    private readonly TextBox _txtEmail;
    private readonly CheckBox _chkActive;
    private List<User> _users = new();
    private bool _editingUser;

    // Tab Công cụ XML
    private readonly DataGridView _dgvXmlFiles;
    private readonly TextBox _txtXmlPreview;
    private readonly Label _lblDataDir;
    private List<XmlFileHealthInfo> _xmlFiles = new();

    public AdminXmlControl(ServiceContainer services, User currentUser)
    {
        _services = services;
        _currentUser = currentUser;

        Dock = DockStyle.Fill;
        BackColor = Theme.PageBg;
        Padding = new Padding(14);

        var tabs = new TabControl { Dock = DockStyle.Fill, Font = Theme.FontBold };

        // ===== TAB 1: QUẢN LÝ TÀI KHOẢN (ADMIN) =====
        var tabUsers = new TabPage("Quản lý Nhân viên & Phân quyền (TaiKhoan.xml)") { BackColor = Theme.PageBg, Padding = new Padding(10) };

        var userSplit = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        userSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
        userSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));

        var userLeft = Theme.CreateCardPanel(new Padding(14));
        userLeft.Dock = DockStyle.Fill;
        userLeft.Margin = new Padding(0, 0, 8, 0);
        var lblUserList = Theme.CreateSectionHeader("Danh sách tài khoản hệ thống");
        lblUserList.Dock = DockStyle.Top;
        lblUserList.Height = 30;
        _dgvUsers = new DataGridView { Dock = DockStyle.Fill };
        Theme.StyleDataGridView(_dgvUsers);
        _dgvUsers.SelectionChanged += (_, _) => OnUserSelected();
        userLeft.Controls.Add(_dgvUsers);
        userLeft.Controls.Add(lblUserList);

        var userRight = Theme.CreateCardPanel(new Padding(16));
        userRight.Dock = DockStyle.Fill;
        userRight.Margin = new Padding(8, 0, 0, 0);
        var lblUserForm = Theme.CreateSectionHeader("Thông tin tài khoản");
        lblUserForm.Dock = DockStyle.Top;
        lblUserForm.Height = 32;

        _txtUserId = Theme.CreateTextBox();
        _txtUserId.ReadOnly = true;
        _txtUserId.BackColor = Theme.PageBg;
        _txtUsername = Theme.CreateTextBox("VD: nv03");
        _txtPassword = Theme.CreateTextBox("Nhập khi thêm mới hoặc đặt lại MK");
        _txtPassword.UseSystemPasswordChar = true;
        _txtFullName = Theme.CreateTextBox("Họ và tên nhân viên");
        _cboRole = Theme.CreateComboBox();
        _cboRole.Items.AddRange(new object[] { "NhanVien", "Admin" });
        _cboRole.SelectedIndex = 0;
        _txtPhone = Theme.CreateTextBox("Số điện thoại");
        _txtEmail = Theme.CreateTextBox("Email");
        _chkActive = new CheckBox { Text = "Tài khoản đang hoạt động", Checked = true, Font = Theme.FontBase, AutoSize = true, Margin = new Padding(0, 8, 0, 8) };

        var userStack = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true };
        userStack.SizeChanged += (_, _) =>
        {
            int w = Math.Max(180, userStack.ClientSize.Width - 20);
            _txtUserId.Width = w;
            _txtUsername.Width = w;
            _txtPassword.Width = w;
            _txtFullName.Width = w;
            _cboRole.Width = w;
            _txtPhone.Width = w;
            _txtEmail.Width = w;
        };

        userStack.Controls.AddRange(new Control[]
        {
            Theme.CreateFieldLabel("Mã nhân viên"), _txtUserId,
            Theme.CreateFieldLabel("Tên đăng nhập (*)"), _txtUsername,
            Theme.CreateFieldLabel("Mật khẩu (tối thiểu 4 ký tự)"), _txtPassword,
            Theme.CreateFieldLabel("Họ và tên (*)"), _txtFullName,
            Theme.CreateFieldLabel("Vai trò phân quyền"), _cboRole,
            Theme.CreateFieldLabel("Điện thoại"), _txtPhone,
            Theme.CreateFieldLabel("Email"), _txtEmail,
            _chkActive
        });

        var userActions = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 52, Padding = new Padding(0, 8, 0, 0) };
        var btnUserNew = Theme.CreateOutlineButton("Làm mới", 98, 36, Theme.Icons.Refresh);
        btnUserNew.Click += (_, _) => ClearUserForm();
        var btnUserAdd = Theme.CreateButton("Thêm", Theme.Accent, 86, 36, Theme.Icons.Add);
        btnUserAdd.Click += (_, _) => AddUser();
        var btnUserUpd = Theme.CreateButton("Sửa", Theme.Success, 82, 36, Theme.Icons.Edit);
        btnUserUpd.Click += (_, _) => UpdateUser();
        var btnResetPw = Theme.CreateButton("Đặt MK", Theme.AccentDark, 96, 36, Theme.Icons.Lock);
        btnResetPw.Click += (_, _) => ResetUserPassword();
        userActions.Controls.AddRange(new Control[] { btnUserNew, btnUserAdd, btnUserUpd, btnResetPw });

        userRight.Controls.Add(userStack);
        userRight.Controls.Add(userActions);
        userRight.Controls.Add(lblUserForm);

        userSplit.Controls.Add(userLeft, 0, 0);
        userSplit.Controls.Add(userRight, 1, 0);
        tabUsers.Controls.Add(userSplit);

        // ===== TAB 2: CÔNG CỤ QUẢN TRỊ & KIỂM TRA XML =====
        var tabXml = new TabPage("Kho dữ liệu XML (Kiểm tra, Xem thô, Sao lưu & Khôi phục)") { BackColor = Theme.PageBg, Padding = new Padding(10) };

        var xmlRoot = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        xmlRoot.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
        xmlRoot.RowStyles.Add(new RowStyle(SizeType.Percent, 55));

        var xmlTopCard = Theme.CreateCardPanel(new Padding(14));
        xmlTopCard.Dock = DockStyle.Fill;
        xmlTopCard.Margin = new Padding(0, 0, 0, 8);

        var xmlToolBar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(0, 2, 0, 4) };
        var btnInspect = Theme.CreateButton("Kiểm tra XML", Theme.Accent, 140, 36, Theme.Icons.Check);
        btnInspect.Click += (_, _) => LoadXmlHealth();

        var btnBackup = Theme.CreateButton("Sao lưu XML", Theme.Success, 136, 36, Theme.Icons.Backup);
        btnBackup.Click += (_, _) => BackupXml();

        var btnRestore = Theme.CreateButton("Khôi phục XML", Theme.AccentDark, 148, 36, Theme.Icons.Restore);
        btnRestore.Enabled = _currentUser.IsAdmin;
        btnRestore.Click += (_, _) => RestoreXml();

        _lblDataDir = new Label
        {
            Text = $"Thư mục XML: {_services.Paths.DataDirectory}",
            Font = Theme.FontSmall,
            ForeColor = Theme.TextMuted,
            AutoSize = true,
            Margin = new Padding(12, 10, 0, 0)
        };

        xmlToolBar.Controls.AddRange(new Control[] { btnInspect, btnBackup, btnRestore, _lblDataDir });

        _dgvXmlFiles = new DataGridView { Dock = DockStyle.Fill };
        Theme.StyleDataGridView(_dgvXmlFiles);
        _dgvXmlFiles.SelectionChanged += (_, _) => PreviewSelectedXmlFile();

        xmlTopCard.Controls.Add(_dgvXmlFiles);
        xmlTopCard.Controls.Add(xmlToolBar);

        var xmlBottomCard = Theme.CreateCardPanel(new Padding(14));
        xmlBottomCard.Dock = DockStyle.Fill;
        var lblRaw = Theme.CreateSectionHeader("Nội dung tệp XML trực tiếp (XDocument)");
        lblRaw.Dock = DockStyle.Top;
        lblRaw.Height = 28;

        _txtXmlPreview = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Both,
            WordWrap = false,
            Font = new Font("Consolas", 9.5f),
            BackColor = ColorTranslator.FromHtml("#1E1B2E"),
            ForeColor = ColorTranslator.FromHtml("#F5F0FF"),
            BorderStyle = BorderStyle.FixedSingle
        };

        xmlBottomCard.Controls.Add(_txtXmlPreview);
        xmlBottomCard.Controls.Add(lblRaw);

        xmlRoot.Controls.Add(xmlTopCard, 0, 0);
        xmlRoot.Controls.Add(xmlBottomCard, 0, 1);
        tabXml.Controls.Add(xmlRoot);

        if (_currentUser.IsAdmin)
        {
            tabs.TabPages.Add(tabUsers);
        }
        tabs.TabPages.Add(tabXml);
        Controls.Add(tabs);

        ReloadAll();
    }

    public void ReloadAll()
    {
        if (_currentUser.IsAdmin) LoadUsers();
        LoadXmlHealth();
    }

    private void LoadUsers()
    {
        _users = _services.Users.GetAll();
        _dgvUsers.DataSource = _users.Select(u => new
        {
            Ma = u.Id,
            TenDangNhap = u.Username,
            HoTen = u.FullName,
            VaiTro = u.RoleDisplay,
            SDT = u.Phone,
            TrangThai = u.StatusDisplay
        }).ToList();

        if (_dgvUsers.Columns.Count >= 6)
        {
            _dgvUsers.Columns[0].HeaderText = "Mã NV";
            _dgvUsers.Columns[1].HeaderText = "Tài khoản";
            _dgvUsers.Columns[2].HeaderText = "Họ và tên";
            _dgvUsers.Columns[3].HeaderText = "Vai trò";
            _dgvUsers.Columns[4].HeaderText = "Điện thoại";
            _dgvUsers.Columns[5].HeaderText = "Trạng thái";
        }
        ClearUserForm();
    }

    private void OnUserSelected()
    {
        if (_dgvUsers.CurrentRow == null || _dgvUsers.CurrentRow.Index < 0 || _dgvUsers.CurrentRow.Index >= _users.Count) return;
        var u = _users[_dgvUsers.CurrentRow.Index];
        _editingUser = true;
        _txtUserId.Text = u.Id;
        _txtUsername.Text = u.Username;
        _txtUsername.ReadOnly = true;
        _txtPassword.Clear();
        _txtFullName.Text = u.FullName;
        _cboRole.SelectedItem = u.IsAdmin ? "Admin" : "NhanVien";
        _txtPhone.Text = u.Phone;
        _txtEmail.Text = u.Email;
        _chkActive.Checked = u.IsActive;
    }

    private void ClearUserForm()
    {
        _editingUser = false;
        _txtUserId.Text = "(Tự sinh)";
        _txtUsername.Clear();
        _txtUsername.ReadOnly = false;
        _txtPassword.Clear();
        _txtFullName.Clear();
        _cboRole.SelectedIndex = 0;
        _txtPhone.Clear();
        _txtEmail.Clear();
        _chkActive.Checked = true;
    }

    private void AddUser()
    {
        try
        {
            var u = new User
            {
                Username = _txtUsername.Text.Trim(),
                FullName = _txtFullName.Text.Trim(),
                Role = _cboRole.SelectedItem?.ToString() ?? "NhanVien",
                Phone = _txtPhone.Text.Trim(),
                Email = _txtEmail.Text.Trim(),
                IsActive = _chkActive.Checked
            };
            var created = _services.Users.Add(u, _txtPassword.Text);
            LoadUsers();
            Theme.ShowInfo($"Đã tạo tài khoản '{created.Username}' ({created.Id}) vào TaiKhoan.xml.");
        }
        catch (Exception ex) { Theme.ShowError(ex.Message); }
    }

    private void UpdateUser()
    {
        if (!_editingUser) { Theme.ShowWarning("Vui lòng chọn tài khoản cần cập nhật."); return; }
        try
        {
            _services.Users.Update(new User
            {
                Id = _txtUserId.Text.Trim(),
                Username = _txtUsername.Text.Trim(),
                FullName = _txtFullName.Text.Trim(),
                Role = _cboRole.SelectedItem?.ToString() ?? "NhanVien",
                Phone = _txtPhone.Text.Trim(),
                Email = _txtEmail.Text.Trim(),
                IsActive = _chkActive.Checked
            });
            LoadUsers();
            Theme.ShowInfo("Đã cập nhật tài khoản nhân viên.");
        }
        catch (Exception ex) { Theme.ShowError(ex.Message); }
    }

    private void ResetUserPassword()
    {
        if (!_editingUser) { Theme.ShowWarning("Vui lòng chọn tài khoản cần đặt lại mật khẩu."); return; }
        if (string.IsNullOrWhiteSpace(_txtPassword.Text) || _txtPassword.Text.Length < 4)
        {
            Theme.ShowWarning("Vui lòng nhập mật khẩu mới (ít nhất 4 ký tự) vào ô Mật khẩu trước khi bấm Đặt lại MK.");
            return;
        }
        try
        {
            _services.Users.ResetPassword(_txtUserId.Text.Trim(), _txtPassword.Text);
            _txtPassword.Clear();
            Theme.ShowInfo($"Đã đặt lại mật khẩu cho tài khoản '{_txtUsername.Text}' thành công.");
        }
        catch (Exception ex) { Theme.ShowError(ex.Message); }
    }

    private void LoadXmlHealth()
    {
        _xmlFiles = _services.Maintenance.InspectAllFiles();
        _dgvXmlFiles.DataSource = _xmlFiles.Select(f => new
        {
            TepXml = f.FileName,
            TrangThai = f.IsWellFormed ? "Hợp lệ" : "Lỗi",
            SoBanGhi = f.RecordCount,
            DungLuong = $"{f.SizeBytes:N0} B",
            CapNhatLuc = f.Exists ? FormatHelper.DateTimeFull(f.LastModified) : "-",
            ChiTiet = f.Message
        }).ToList();

        if (_dgvXmlFiles.Columns.Count >= 6)
        {
            _dgvXmlFiles.Columns[0].HeaderText = "Tệp XML";
            _dgvXmlFiles.Columns[0].FillWeight = 18;
            _dgvXmlFiles.Columns[1].HeaderText = "Trạng thái";
            _dgvXmlFiles.Columns[1].FillWeight = 11;
            _dgvXmlFiles.Columns[2].HeaderText = "Số phần tử";
            _dgvXmlFiles.Columns[2].FillWeight = 12;
            _dgvXmlFiles.Columns[3].HeaderText = "Dung lượng";
            _dgvXmlFiles.Columns[3].FillWeight = 12;
            _dgvXmlFiles.Columns[4].HeaderText = "Cập nhật gần nhất";
            _dgvXmlFiles.Columns[4].FillWeight = 18;
            _dgvXmlFiles.Columns[5].HeaderText = "Kết quả kiểm tra";
            _dgvXmlFiles.Columns[5].FillWeight = 29;
        }

        PreviewSelectedXmlFile();
    }

    private void PreviewSelectedXmlFile()
    {
        if (_dgvXmlFiles.CurrentRow == null || _dgvXmlFiles.CurrentRow.Index < 0 || _dgvXmlFiles.CurrentRow.Index >= _xmlFiles.Count)
            return;

        var file = _xmlFiles[_dgvXmlFiles.CurrentRow.Index];
        try
        {
            _txtXmlPreview.Text = _services.Maintenance.ReadRawXml(file.FullPath);
        }
        catch (Exception ex)
        {
            _txtXmlPreview.Text = $"Không thể đọc tệp XML: {ex.Message}";
        }
    }

    private void BackupXml()
    {
        using var fbd = new FolderBrowserDialog { Description = "Chọn thư mục lưu bản sao lưu dữ liệu XML" };
        if (fbd.ShowDialog() != DialogResult.OK) return;

        try
        {
            string target = _services.Maintenance.BackupToDirectory(fbd.SelectedPath);
            Theme.ShowInfo($"Sao lưu toàn bộ kho dữ liệu XML thành công!\nThư mục sao lưu:\n{target}");
        }
        catch (Exception ex) { Theme.ShowError(ex.Message); }
    }

    private void RestoreXml()
    {
        using var fbd = new FolderBrowserDialog { Description = "Chọn thư mục chứa bản sao lưu XML (HaeginBackup_...)" };
        if (fbd.ShowDialog() != DialogResult.OK) return;

        if (!Theme.Confirm("Khôi phục sẽ ghi đè các tệp XML hiện tại bằng bản sao lưu đã chọn. Bạn có chắc muốn tiếp tục?"))
            return;

        try
        {
            int restored = _services.Maintenance.RestoreFromDirectory(fbd.SelectedPath);
            ReloadAll();
            DataRestored?.Invoke();
            Theme.ShowInfo($"Đã khôi phục thành công {restored} tệp XML hợp lệ!");
        }
        catch (Exception ex) { Theme.ShowError(ex.Message); }
    }
}
