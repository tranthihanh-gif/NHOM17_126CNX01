using HaeginBookstore.Models;
using HaeginBookstore.Services;
using HaeginBookstore.UI.Forms;
using HaeginBookstore.Utils;

namespace HaeginBookstore.UI.Controls;

public class InvoicesControl : UserControl
{
    private readonly ServiceContainer _services;
    private readonly User _currentUser;

    public event Action? InvoiceChanged;

    private readonly DateTimePicker _dtpFrom;
    private readonly DateTimePicker _dtpTo;
    private readonly TextBox _txtSearch;
    private readonly ComboBox _cboStatus;
    private readonly DataGridView _dgvInvoices;
    private readonly DataGridView _dgvItems;
    private readonly Label _lblDetailSummary;
    private readonly Button _btnCancelInvoice;

    private List<Invoice> _displayed = new();

    public InvoicesControl(ServiceContainer services, User currentUser)
    {
        _services = services;
        _currentUser = currentUser;

        Dock = DockStyle.Fill;
        BackColor = Theme.PageBg;
        Padding = new Padding(14);

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 58));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 42));

        // ===== PHẦN TRÊN: DANH SÁCH HÓA ĐƠN =====
        var topCard = Theme.CreateCardPanel(new Padding(14));
        topCard.Dock = DockStyle.Fill;
        topCard.Margin = new Padding(0, 0, 0, 8);

        var lblTitle = Theme.CreateSectionHeader("Quản lý hóa đơn bán hàng (HoaDon.xml)");
        lblTitle.Dock = DockStyle.Top;
        lblTitle.Height = 28;

        var filterBar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(0, 4, 0, 0) };
        _dtpFrom = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 108, Value = DateTime.Today.AddDays(-30), Font = Theme.FontBase };
        _dtpTo = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 108, Value = DateTime.Today, Font = Theme.FontBase };
        _txtSearch = Theme.CreateTextBox("Tìm mã HĐ, khách hàng, nhân viên, sách...", 220);
        _cboStatus = Theme.CreateComboBox(135);
        _cboStatus.Items.AddRange(new object[] { "Tất cả trạng thái", "Hoàn thành", "Đã hủy" });
        _cboStatus.SelectedIndex = 0;

        var btnFilter = Theme.CreateButton("Tìm kiếm", Theme.Accent, 112, 34, Theme.Icons.Search);
        btnFilter.Click += (_, _) => LoadInvoices();

        var btnPrint = Theme.CreateOutlineButton("Xem / In HĐ", 128, 34, Theme.Icons.Print);
        btnPrint.Click += (_, _) => PreviewSelectedInvoice();

        _btnCancelInvoice = Theme.CreateButton("Hủy hóa đơn", Theme.Danger, 132, 34, Theme.Icons.Delete);
        _btnCancelInvoice.Visible = _currentUser.IsAdmin;
        _btnCancelInvoice.Click += (_, _) => CancelSelectedInvoice();

        filterBar.Controls.AddRange(new Control[]
        {
            new Label { Text = "Từ:", AutoSize = true, Margin = new Padding(0, 8, 2, 0), Font = Theme.FontSmallBold },
            _dtpFrom,
            new Label { Text = "Đến:", AutoSize = true, Margin = new Padding(6, 8, 2, 0), Font = Theme.FontSmallBold },
            _dtpTo,
            _txtSearch,
            _cboStatus,
            btnFilter,
            btnPrint,
            _btnCancelInvoice
        });

        _dgvInvoices = new DataGridView { Dock = DockStyle.Fill };
        Theme.StyleDataGridView(_dgvInvoices);
        _dgvInvoices.SelectionChanged += (_, _) => OnSelectedInvoice();
        _dgvInvoices.CellDoubleClick += (_, _) => PreviewSelectedInvoice();

        topCard.Controls.Add(_dgvInvoices);
        topCard.Controls.Add(filterBar);
        topCard.Controls.Add(lblTitle);

        // ===== PHẦN DƯỚI: CHI TIẾT HÓA ĐƠN =====
        var bottomCard = Theme.CreateCardPanel(new Padding(14));
        bottomCard.Dock = DockStyle.Fill;

        _lblDetailSummary = new Label
        {
            Text = "Chọn một hóa đơn ở trên để xem chi tiết sản phẩm.",
            Font = Theme.FontBold,
            ForeColor = Theme.TextPrimary,
            Dock = DockStyle.Top,
            Height = 30
        };

        _dgvItems = new DataGridView { Dock = DockStyle.Fill };
        Theme.StyleDataGridView(_dgvItems);

        bottomCard.Controls.Add(_dgvItems);
        bottomCard.Controls.Add(_lblDetailSummary);

        root.Controls.Add(topCard, 0, 0);
        root.Controls.Add(bottomCard, 0, 1);
        Controls.Add(root);

        LoadInvoices();
    }

    public void LoadInvoices()
    {
        if (_dtpFrom.Value.Date > _dtpTo.Value.Date)
        {
            Theme.ShowWarning("Ngày bắt đầu không được lớn hơn ngày kết thúc.");
            return;
        }

        string status = _cboStatus.SelectedIndex switch
        {
            1 => "Completed",
            2 => "Cancelled",
            _ => "ALL"
        };

        _displayed = _services.Invoices.Search(_dtpFrom.Value, _dtpTo.Value, _txtSearch.Text, status);

        _dgvInvoices.DataSource = _displayed.Select(i => new
        {
            MaHD = i.Id,
            NgayLap = FormatHelper.DateTimeFull(i.InvoiceDate),
            KhachHang = i.CustomerName,
            NhanVien = i.StaffName,
            ThanhToan = i.PaymentMethod,
            GiamGia = $"{i.DiscountPercent:0.#}%",
            TongTien = FormatHelper.Currency(i.TotalAmount),
            TrangThai = i.StatusDisplay
        }).ToList();

        if (_dgvInvoices.Columns.Count >= 8)
        {
            _dgvInvoices.Columns[0].HeaderText = "Mã hóa đơn";
            _dgvInvoices.Columns[0].FillWeight = 16;
            _dgvInvoices.Columns[1].HeaderText = "Ngày lập";
            _dgvInvoices.Columns[1].FillWeight = 15;
            _dgvInvoices.Columns[2].HeaderText = "Khách hàng";
            _dgvInvoices.Columns[2].FillWeight = 17;
            _dgvInvoices.Columns[3].HeaderText = "Nhân viên";
            _dgvInvoices.Columns[3].FillWeight = 14;
            _dgvInvoices.Columns[4].HeaderText = "Thanh toán";
            _dgvInvoices.Columns[4].FillWeight = 12;
            _dgvInvoices.Columns[5].HeaderText = "Giảm";
            _dgvInvoices.Columns[5].FillWeight = 7;
            _dgvInvoices.Columns[6].HeaderText = "Tổng tiền";
            _dgvInvoices.Columns[6].FillWeight = 13;
            _dgvInvoices.Columns[7].HeaderText = "Trạng thái";
            _dgvInvoices.Columns[7].FillWeight = 11;
        }

        if (_displayed.Count == 0)
        {
            _dgvItems.DataSource = null;
            _lblDetailSummary.Text = "Không tìm thấy hóa đơn nào phù hợp điều kiện lọc.";
        }
        else
        {
            OnSelectedInvoice();
        }
    }

    private Invoice? GetSelectedInvoice()
    {
        if (_dgvInvoices.CurrentRow == null || _dgvInvoices.CurrentRow.Index < 0 || _dgvInvoices.CurrentRow.Index >= _displayed.Count)
            return null;
        return _displayed[_dgvInvoices.CurrentRow.Index];
    }

    private void OnSelectedInvoice()
    {
        var inv = GetSelectedInvoice();
        if (inv == null) return;

        _lblDetailSummary.Text =
            $"Chi tiết {inv.Id}  •  Tạm tính: {FormatHelper.Currency(inv.Subtotal)}  •  Giảm: {FormatHelper.Currency(inv.DiscountAmount)}  •  Thực thu: {FormatHelper.Currency(inv.TotalAmount)}" +
            (string.IsNullOrWhiteSpace(inv.Note) ? "" : $"  •  Ghi chú: {inv.Note}");

        _dgvItems.DataSource = inv.Items.Select(it => new
        {
            MaSach = it.BookId,
            TenSach = it.BookTitle,
            SoLuong = it.Quantity,
            DonGia = FormatHelper.Currency(it.UnitPrice),
            ThanhTien = FormatHelper.Currency(it.LineTotal)
        }).ToList();

        if (_dgvItems.Columns.Count >= 5)
        {
            _dgvItems.Columns[0].HeaderText = "Mã sách";
            _dgvItems.Columns[0].FillWeight = 14;
            _dgvItems.Columns[1].HeaderText = "Tên sách";
            _dgvItems.Columns[1].FillWeight = 44;
            _dgvItems.Columns[2].HeaderText = "Số lượng";
            _dgvItems.Columns[2].FillWeight = 12;
            _dgvItems.Columns[3].HeaderText = "Đơn giá";
            _dgvItems.Columns[3].FillWeight = 15;
            _dgvItems.Columns[4].HeaderText = "Thành tiền";
            _dgvItems.Columns[4].FillWeight = 15;
        }
    }

    private void PreviewSelectedInvoice()
    {
        var inv = GetSelectedInvoice();
        if (inv == null)
        {
            Theme.ShowWarning("Vui lòng chọn một hóa đơn để xem / in.");
            return;
        }
        using var preview = new InvoicePreviewForm(inv);
        preview.ShowDialog(FindForm());
    }

    private void CancelSelectedInvoice()
    {
        var inv = GetSelectedInvoice();
        if (inv == null)
        {
            Theme.ShowWarning("Vui lòng chọn hóa đơn cần hủy.");
            return;
        }
        if (inv.Status == "Cancelled")
        {
            Theme.ShowWarning("Hóa đơn này đã bị hủy trước đó.");
            return;
        }

        if (!Theme.Confirm($"Bạn có chắc muốn HỦY hóa đơn '{inv.Id}'?\nHệ thống sẽ tự động hoàn trả tồn kho sách và trừ lại điểm tích lũy khách hàng trong tệp XML."))
            return;

        try
        {
            _services.Invoices.CancelInvoice(inv.Id, $"Admin {_currentUser.FullName} hủy đơn", _services.Books, _services.Customers);
            LoadInvoices();
            InvoiceChanged?.Invoke();
            Theme.ShowInfo($"Đã hủy hóa đơn '{inv.Id}' và hoàn trả tồn kho thành công.");
        }
        catch (Exception ex)
        {
            Theme.ShowError(ex.Message);
        }
    }
}
