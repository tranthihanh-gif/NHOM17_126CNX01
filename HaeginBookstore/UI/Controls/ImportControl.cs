using HaeginBookstore.Models;
using HaeginBookstore.Services;
using HaeginBookstore.Utils;

namespace HaeginBookstore.UI.Controls;

public class ImportControl : UserControl
{
    private readonly ServiceContainer _services;
    private readonly User _currentUser;

    public event Action? ImportCompleted;

    // Lập phiếu nhập
    private readonly ComboBox _cboPublisher;
    private readonly ComboBox _cboBook;
    private readonly NumericUpDown _numQty;
    private readonly NumericUpDown _numImportPrice;
    private readonly TextBox _txtNote;
    private readonly DataGridView _dgvDraftItems;
    private readonly Label _lblDraftTotal;
    private readonly List<ImportReceiptItem> _draftItems = new();

    // Lịch sử nhập kho
    private readonly DateTimePicker _dtpFrom;
    private readonly DateTimePicker _dtpTo;
    private readonly TextBox _txtSearch;
    private readonly DataGridView _dgvHistory;
    private readonly DataGridView _dgvHistoryDetail;
    private List<ImportReceipt> _history = new();

    public ImportControl(ServiceContainer services, User currentUser)
    {
        _services = services;
        _currentUser = currentUser;

        Dock = DockStyle.Fill;
        BackColor = Theme.PageBg;
        Padding = new Padding(14);

        var split = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46));
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54));

        // ===== BÊN TRÁI: TẠO PHIẾU NHẬP MỚI =====
        var leftCard = Theme.CreateCardPanel(new Padding(14));
        leftCard.Dock = DockStyle.Fill;
        leftCard.Margin = new Padding(0, 0, 8, 0);

        var lblNewTitle = Theme.CreateSectionHeader("Lập phiếu nhập kho sách");
        lblNewTitle.Dock = DockStyle.Top;
        lblNewTitle.Height = 30;

        var topForm = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 160,
            ColumnCount = 2,
            RowCount = 4
        };
        topForm.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        topForm.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        for (int i = 0; i < 4; i++) topForm.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));

        _cboPublisher = Theme.CreateComboBox(220);
        _cboPublisher.Dock = DockStyle.Fill;

        _cboBook = Theme.CreateComboBox(240);
        _cboBook.Dock = DockStyle.Fill;

        _numQty = new NumericUpDown { Minimum = 1, Maximum = 10000, Value = 10, Font = Theme.FontBase, Dock = DockStyle.Fill };
        _numImportPrice = new NumericUpDown { Minimum = 1000, Maximum = 50_000_000, Increment = 5000, Value = 50000, ThousandsSeparator = true, Font = Theme.FontBase, Dock = DockStyle.Fill };

        _cboBook.SelectedIndexChanged += (_, _) =>
        {
            if (_cboBook.SelectedItem is Book b && b.ImportPrice > 0)
                _numImportPrice.Value = Math.Clamp(b.ImportPrice, _numImportPrice.Minimum, _numImportPrice.Maximum);
        };

        topForm.Controls.Add(Theme.CreateFieldLabel("Nhà xuất bản / Nhà cung cấp:"), 0, 0);
        topForm.Controls.Add(_cboPublisher, 1, 0);
        topForm.Controls.Add(Theme.CreateFieldLabel("Chọn đầu sách cần nhập:"), 0, 1);
        topForm.Controls.Add(_cboBook, 1, 1);
        topForm.Controls.Add(Theme.CreateFieldLabel("Số lượng nhập:"), 0, 2);
        topForm.Controls.Add(_numQty, 1, 2);
        topForm.Controls.Add(Theme.CreateFieldLabel("Đơn giá nhập (đ):"), 0, 3);
        topForm.Controls.Add(_numImportPrice, 1, 3);

        var draftButtons = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(0, 4, 0, 4) };
        var btnAddLine = Theme.CreateButton("Thêm vào phiếu", Theme.Accent, 152, 36, Theme.Icons.Add);
        btnAddLine.Click += (_, _) => AddDraftItem();
        var btnRemoveLine = Theme.CreateButton("Xóa dòng", Theme.Danger, 112, 36, Theme.Icons.Delete);
        btnRemoveLine.Click += (_, _) => RemoveDraftItem();
        var btnClearDraft = Theme.CreateOutlineButton("Làm mới", 104, 36, Theme.Icons.Refresh);
        btnClearDraft.Click += (_, _) => { _draftItems.Clear(); RefreshDraftGrid(); };
        draftButtons.Controls.AddRange(new Control[] { btnAddLine, btnRemoveLine, btnClearDraft });

        _dgvDraftItems = new DataGridView { Dock = DockStyle.Fill };
        Theme.StyleDataGridView(_dgvDraftItems);

        var bottomDraft = new Panel { Dock = DockStyle.Bottom, Height = 96, Padding = new Padding(0, 8, 0, 0) };
        _txtNote = Theme.CreateTextBox("Ghi chú phiếu nhập (VD: Lô nhập bổ sung tháng 11)...", 240);
        _txtNote.Dock = DockStyle.Top;

        var totalBar = new Panel { Dock = DockStyle.Bottom, Height = 46 };
        _lblDraftTotal = new Label
        {
            Text = "Tổng tiền nhập: 0 đ",
            Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
            ForeColor = Theme.Success,
            AutoSize = true,
            Location = new Point(0, 12)
        };
        var btnSaveReceipt = Theme.CreateButton("LƯU PHIẾU NHẬP KHO", Theme.Success, 185, 38);
        btnSaveReceipt.Dock = DockStyle.Right;
        btnSaveReceipt.Click += (_, _) => SaveImportReceipt();

        totalBar.Controls.Add(_lblDraftTotal);
        totalBar.Controls.Add(btnSaveReceipt);
        bottomDraft.Controls.Add(totalBar);
        bottomDraft.Controls.Add(_txtNote);

        leftCard.Controls.Add(_dgvDraftItems);
        leftCard.Controls.Add(bottomDraft);
        leftCard.Controls.Add(draftButtons);
        leftCard.Controls.Add(topForm);
        leftCard.Controls.Add(lblNewTitle);

        // ===== BÊN PHẢI: LỊCH SỬ PHIẾU NHẬP =====
        var rightCard = Theme.CreateCardPanel(new Padding(14));
        rightCard.Dock = DockStyle.Fill;
        rightCard.Margin = new Padding(8, 0, 0, 0);

        var lblHistory = Theme.CreateSectionHeader("Lịch sử phiếu nhập kho (PhieuNhap.xml)");
        lblHistory.Dock = DockStyle.Top;
        lblHistory.Height = 30;

        var filterBar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 42, Padding = new Padding(0, 4, 0, 0) };
        _dtpFrom = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 105, Value = DateTime.Today.AddDays(-30), Font = Theme.FontBase };
        _dtpTo = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 105, Value = DateTime.Today, Font = Theme.FontBase };
        _txtSearch = Theme.CreateTextBox("Tìm mã phiếu, NXB, tên sách...", 175);
        var btnFilter = Theme.CreateButton("Tìm kiếm", Theme.Accent, 108, 32, Theme.Icons.Search);
        btnFilter.Click += (_, _) => LoadHistory();

        filterBar.Controls.AddRange(new Control[]
        {
            new Label { Text = "Từ:", AutoSize = true, Margin = new Padding(0, 7, 2, 0), Font = Theme.FontSmallBold },
            _dtpFrom,
            new Label { Text = "Đến:", AutoSize = true, Margin = new Padding(4, 7, 2, 0), Font = Theme.FontSmallBold },
            _dtpTo,
            _txtSearch,
            btnFilter
        });

        var histSplit = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        histSplit.RowStyles.Add(new RowStyle(SizeType.Percent, 56));
        histSplit.RowStyles.Add(new RowStyle(SizeType.Percent, 44));

        _dgvHistory = new DataGridView { Dock = DockStyle.Fill };
        Theme.StyleDataGridView(_dgvHistory);
        _dgvHistory.SelectionChanged += (_, _) => ShowSelectedHistoryDetails();

        var detailWrap = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0) };
        var lblDetail = Theme.CreateFieldLabel("Chi tiết các đầu sách trong phiếu nhập đang chọn:");
        lblDetail.Dock = DockStyle.Top;
        lblDetail.Height = 24;
        _dgvHistoryDetail = new DataGridView { Dock = DockStyle.Fill };
        Theme.StyleDataGridView(_dgvHistoryDetail);
        detailWrap.Controls.Add(_dgvHistoryDetail);
        detailWrap.Controls.Add(lblDetail);

        histSplit.Controls.Add(_dgvHistory, 0, 0);
        histSplit.Controls.Add(detailWrap, 0, 1);

        rightCard.Controls.Add(histSplit);
        rightCard.Controls.Add(filterBar);
        rightCard.Controls.Add(lblHistory);

        split.Controls.Add(leftCard, 0, 0);
        split.Controls.Add(rightCard, 1, 0);
        Controls.Add(split);

        ReloadAll();
    }

    public void ReloadAll()
    {
        var pubs = _services.Publishers.GetAll();
        _cboPublisher.Items.Clear();
        foreach (var p in pubs) _cboPublisher.Items.Add(p);
        if (_cboPublisher.Items.Count > 0) _cboPublisher.SelectedIndex = 0;

        var books = _services.Books.GetAll();
        _cboBook.Items.Clear();
        foreach (var b in books) _cboBook.Items.Add(b);
        if (_cboBook.Items.Count > 0) _cboBook.SelectedIndex = 0;

        RefreshDraftGrid();
        LoadHistory();
    }

    private void AddDraftItem()
    {
        if (_cboBook.SelectedItem is not Book book)
        {
            Theme.ShowWarning("Vui lòng chọn sách cần nhập.");
            return;
        }

        int qty = (int)_numQty.Value;
        decimal price = _numImportPrice.Value;

        var existing = _draftItems.FirstOrDefault(i => string.Equals(i.BookId, book.Id, StringComparison.OrdinalIgnoreCase));
        if (existing != null)
        {
            existing.Quantity += qty;
            existing.ImportPrice = price;
        }
        else
        {
            _draftItems.Add(new ImportReceiptItem
            {
                BookId = book.Id,
                BookTitle = book.Title,
                Quantity = qty,
                ImportPrice = price
            });
        }

        RefreshDraftGrid();
    }

    private void RemoveDraftItem()
    {
        if (_dgvDraftItems.CurrentRow == null || _dgvDraftItems.CurrentRow.Index < 0 || _dgvDraftItems.CurrentRow.Index >= _draftItems.Count) return;
        _draftItems.RemoveAt(_dgvDraftItems.CurrentRow.Index);
        RefreshDraftGrid();
    }

    private void RefreshDraftGrid()
    {
        _dgvDraftItems.DataSource = null;
        _dgvDraftItems.DataSource = _draftItems.Select(i => new
        {
            Ma = i.BookId,
            TenSach = i.BookTitle,
            SL = i.Quantity,
            GiaNhap = FormatHelper.Currency(i.ImportPrice),
            ThanhTien = FormatHelper.Currency(i.LineTotal)
        }).ToList();

        if (_dgvDraftItems.Columns.Count >= 5)
        {
            _dgvDraftItems.Columns[0].HeaderText = "Mã";
            _dgvDraftItems.Columns[0].FillWeight = 14;
            _dgvDraftItems.Columns[1].HeaderText = "Tên sách";
            _dgvDraftItems.Columns[1].FillWeight = 40;
            _dgvDraftItems.Columns[2].HeaderText = "SL";
            _dgvDraftItems.Columns[2].FillWeight = 10;
            _dgvDraftItems.Columns[3].HeaderText = "Giá nhập";
            _dgvDraftItems.Columns[3].FillWeight = 18;
            _dgvDraftItems.Columns[4].HeaderText = "Thành tiền";
            _dgvDraftItems.Columns[4].FillWeight = 20;
        }

        _lblDraftTotal.Text = $"Tổng tiền nhập: {FormatHelper.Currency(_draftItems.Sum(i => i.LineTotal))}";
    }

    private void SaveImportReceipt()
    {
        if (_cboPublisher.SelectedItem is not Publisher pub)
        {
            Theme.ShowWarning("Vui lòng chọn nhà xuất bản.");
            return;
        }
        if (_draftItems.Count == 0)
        {
            Theme.ShowWarning("Phiếu nhập chưa có đầu sách nào.");
            return;
        }

        try
        {
            var receipt = new ImportReceipt
            {
                ImportDate = DateTime.Now,
                PublisherId = pub.Id,
                PublisherName = pub.Name,
                StaffId = _currentUser.Id,
                StaffName = _currentUser.FullName,
                Note = _txtNote.Text.Trim(),
                Items = _draftItems.Select(i => new ImportReceiptItem
                {
                    BookId = i.BookId,
                    BookTitle = i.BookTitle,
                    Quantity = i.Quantity,
                    ImportPrice = i.ImportPrice
                }).ToList()
            };

            var saved = _services.Imports.CreateImportReceipt(receipt, _services.Books);
            _draftItems.Clear();
            _txtNote.Clear();
            RefreshDraftGrid();
            LoadHistory();
            ImportCompleted?.Invoke();
            Theme.ShowInfo($"Đã lưu phiếu nhập '{saved.Id}' thành công!\nTồn kho và giá nhập trong Sach.xml đã được tự động cập nhật.");
        }
        catch (Exception ex)
        {
            Theme.ShowError(ex.Message);
        }
    }

    private void LoadHistory()
    {
        if (_dtpFrom.Value.Date > _dtpTo.Value.Date)
        {
            Theme.ShowWarning("Ngày bắt đầu không được lớn hơn ngày kết thúc.");
            return;
        }

        _history = _services.Imports.Search(_dtpFrom.Value, _dtpTo.Value, null, _txtSearch.Text);
        _dgvHistory.DataSource = _history.Select(r => new
        {
            MaPhieu = r.Id,
            NgayNhap = FormatHelper.DateTimeFull(r.ImportDate),
            NhaXuatBan = r.PublisherName,
            NhanVien = r.StaffName,
            TongTien = FormatHelper.Currency(r.TotalAmount)
        }).ToList();

        if (_dgvHistory.Columns.Count >= 5)
        {
            _dgvHistory.Columns[0].HeaderText = "Mã phiếu";
            _dgvHistory.Columns[0].FillWeight = 22;
            _dgvHistory.Columns[1].HeaderText = "Ngày nhập";
            _dgvHistory.Columns[1].FillWeight = 22;
            _dgvHistory.Columns[2].HeaderText = "Nhà xuất bản";
            _dgvHistory.Columns[2].FillWeight = 22;
            _dgvHistory.Columns[3].HeaderText = "Nhân viên";
            _dgvHistory.Columns[3].FillWeight = 18;
            _dgvHistory.Columns[4].HeaderText = "Tổng tiền";
            _dgvHistory.Columns[4].FillWeight = 18;
        }

        if (_history.Count == 0) _dgvHistoryDetail.DataSource = null;
        else ShowSelectedHistoryDetails();
    }

    private void ShowSelectedHistoryDetails()
    {
        if (_dgvHistory.CurrentRow == null || _dgvHistory.CurrentRow.Index < 0 || _dgvHistory.CurrentRow.Index >= _history.Count)
            return;

        var r = _history[_dgvHistory.CurrentRow.Index];
        _dgvHistoryDetail.DataSource = r.Items.Select(i => new
        {
            MaSach = i.BookId,
            TenSach = i.BookTitle,
            SoLuong = i.Quantity,
            GiaNhap = FormatHelper.Currency(i.ImportPrice),
            ThanhTien = FormatHelper.Currency(i.LineTotal)
        }).ToList();

        if (_dgvHistoryDetail.Columns.Count >= 5)
        {
            _dgvHistoryDetail.Columns[0].HeaderText = "Mã sách";
            _dgvHistoryDetail.Columns[0].FillWeight = 14;
            _dgvHistoryDetail.Columns[1].HeaderText = "Tên sách";
            _dgvHistoryDetail.Columns[1].FillWeight = 42;
            _dgvHistoryDetail.Columns[2].HeaderText = "SL";
            _dgvHistoryDetail.Columns[2].FillWeight = 10;
            _dgvHistoryDetail.Columns[3].HeaderText = "Đơn giá nhập";
            _dgvHistoryDetail.Columns[3].FillWeight = 18;
            _dgvHistoryDetail.Columns[4].HeaderText = "Thành tiền";
            _dgvHistoryDetail.Columns[4].FillWeight = 18;
        }
    }
}
