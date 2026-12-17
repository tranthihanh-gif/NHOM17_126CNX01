using HaeginBookstore.Models;
using HaeginBookstore.Services;
using HaeginBookstore.UI.Forms;
using HaeginBookstore.Utils;

namespace HaeginBookstore.UI.Controls;

public class SalesControl : UserControl
{
    private readonly ServiceContainer _services;
    private readonly User _currentUser;

    public event Action? InvoiceCompleted;

    // Cột trái: Danh mục sách đang bán
    private readonly TextBox _txtSearch;
    private readonly ComboBox _cboCategory;
    private readonly DataGridView _dgvBooks;
    private readonly Label _lblSelectedBookInfo;
    private readonly NumericUpDown _numAddQty;

    // Cột phải: Thông tin hóa đơn + Giỏ hàng + Thanh toán
    private readonly Label _lblInvoiceId;
    private readonly Label _lblInvoiceDate;
    private readonly Label _lblStaffName;
    private readonly ComboBox _cboCustomer;
    private readonly Label _lblCustomerInfo;
    private readonly DataGridView _dgvCart;
    private readonly NumericUpDown _numDiscount;
    private readonly ComboBox _cboPayment;
    private readonly NumericUpDown _numCashReceived;
    private readonly TextBox _txtNote;

    private readonly Label _lblSubtotal;
    private readonly Label _lblDiscountAmt;
    private readonly Label _lblTotal;
    private readonly Label _lblChange;

    private readonly List<InvoiceItem> _cart = new();
    private List<Book> _displayedBooks = new();
    private List<Customer> _customers = new();
    private Dictionary<string, string> _categoryMap = new();
    private string _pendingInvoiceId = string.Empty;

    public SalesControl(ServiceContainer services, User currentUser)
    {
        _services = services;
        _currentUser = currentUser;

        Dock = DockStyle.Fill;
        BackColor = Theme.PageBg;
        Padding = new Padding(14);

        var split = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 53));
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 47));

        // ===== BÊN TRÁI: CHỌN SÁCH BÁN =====
        var leftCard = Theme.CreateCardPanel(new Padding(14));
        leftCard.Dock = DockStyle.Fill;
        leftCard.Margin = new Padding(0, 0, 8, 0);

        var lblLeftTitle = Theme.CreateSectionHeader("Chọn sách bán (Sach.xml)");
        lblLeftTitle.Dock = DockStyle.Top;
        lblLeftTitle.Height = 28;

        var leftTop = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 46,
            WrapContents = false,
            Padding = new Padding(0, 4, 0, 0)
        };
        _txtSearch = Theme.CreateTextBox("Tìm mã sách, tên sách, tác giả, ISBN...", 235);
        _txtSearch.TextChanged += (_, _) => LoadBooks();

        _cboCategory = Theme.CreateComboBox(160);
        _cboCategory.SelectedIndexChanged += (_, _) => LoadBooks();

        var btnReload = Theme.CreateOutlineButton("Tải lại", 98, 32, Theme.Icons.Refresh);
        btnReload.Click += (_, _) => ReloadAll();

        leftTop.Controls.AddRange(new Control[] { _txtSearch, _cboCategory, btnReload });

        // Khung chọn số lượng + tự động hiển thị đơn giá bán của sách đang chọn
        var leftBottomWrap = new Panel { Dock = DockStyle.Bottom, Height = 82, Padding = new Padding(0, 8, 0, 0) };

        _lblSelectedBookInfo = new Label
        {
            Text = "Chọn một đầu sách trong danh sách để xem đơn giá và tồn kho.",
            Font = Theme.FontSmallBold,
            ForeColor = Theme.AccentDark,
            Dock = DockStyle.Top,
            Height = 24,
            AutoEllipsis = true
        };

        var leftBottom = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0, 6, 0, 0)
        };

        var lblQty = new Label { Text = "Số lượng bán:", AutoSize = true, Font = Theme.FontBold, Margin = new Padding(0, 8, 6, 0) };
        _numAddQty = new NumericUpDown { Minimum = 1, Maximum = 999, Value = 1, Width = 74, Font = Theme.FontBase, Margin = new Padding(0, 4, 10, 0) };
        var btnAddCart = Theme.CreateButton("Thêm vào hóa đơn", Theme.Accent, 168, 36, Theme.Icons.Add);
        btnAddCart.Click += (_, _) => AddSelectedBookToCart();

        var lblHint = new Label { Text = "(Hoặc nhấp đúp sách để thêm nhanh)", Font = Theme.FontSmall, ForeColor = Theme.TextMuted, AutoSize = true, Margin = new Padding(8, 10, 0, 0) };
        leftBottom.Controls.AddRange(new Control[] { lblQty, _numAddQty, btnAddCart, lblHint });

        leftBottomWrap.Controls.Add(leftBottom);
        leftBottomWrap.Controls.Add(_lblSelectedBookInfo);

        _dgvBooks = new DataGridView { Dock = DockStyle.Fill };
        Theme.StyleDataGridView(_dgvBooks);
        _dgvBooks.SelectionChanged += (_, _) => UpdateSelectedBookPreview();
        _dgvBooks.CellDoubleClick += (_, _) => AddSelectedBookToCart();

        leftCard.Controls.Add(_dgvBooks);
        leftCard.Controls.Add(leftBottomWrap);
        leftCard.Controls.Add(leftTop);
        leftCard.Controls.Add(lblLeftTitle);

        // ===== BÊN PHẢI: THÔNG TIN HÓA ĐƠN, GIỎ HÀNG & XÁC NHẬN BÁN =====
        var rightCard = Theme.CreateCardPanel(new Padding(14));
        rightCard.Dock = DockStyle.Fill;
        rightCard.Margin = new Padding(8, 0, 0, 0);

        var rightHeader = new Panel { Dock = DockStyle.Top, Height = 36 };
        var lblRightTitle = Theme.CreateSectionHeader("Hóa đơn bán sách");
        lblRightTitle.Location = new Point(0, 4);
        var btnNewInvoice = Theme.CreateOutlineButton("Tạo HĐ mới", 120, 30, Theme.Icons.Add);
        btnNewInvoice.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnNewInvoice.Location = new Point(rightHeader.Width - 122, 2);
        btnNewInvoice.Click += (_, _) => StartNewInvoice();
        rightHeader.Controls.AddRange(new Control[] { lblRightTitle, btnNewInvoice });

        // Thẻ thông tin đầu phiếu: Mã HĐ, Ngày lập, Nhân viên
        var metaCard = new RoundedCardPanel
        {
            Dock = DockStyle.Top,
            Height = 46,
            CornerRadius = 10,
            FillColor = Theme.PageBg,
            BorderColor = Theme.CardBorder,
            Padding = new Padding(10, 6, 10, 6),
            Margin = new Padding(0, 4, 0, 6)
        };
        var metaTable = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1 };
        metaTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36));
        metaTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
        metaTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));

        _lblInvoiceId = new Label { Text = "Mã HĐ: -", Font = Theme.FontSmallBold, ForeColor = Theme.AccentDark, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
        _lblInvoiceDate = new Label { Text = $"Ngày: {FormatHelper.Date(DateTime.Now)}", Font = Theme.FontSmall, ForeColor = Theme.TextSecondary, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter };
        _lblStaffName = new Label { Text = $"NV: {_currentUser.FullName}", Font = Theme.FontSmall, ForeColor = Theme.TextSecondary, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight, AutoEllipsis = true };

        metaTable.Controls.Add(_lblInvoiceId, 0, 0);
        metaTable.Controls.Add(_lblInvoiceDate, 1, 0);
        metaTable.Controls.Add(_lblStaffName, 2, 0);
        metaCard.Controls.Add(metaTable);

        // Chọn khách hàng
        var customerPanel = new Panel { Dock = DockStyle.Top, Height = 62, Padding = new Padding(0, 6, 0, 2) };
        var lblCus = Theme.CreateFieldLabel("Khách hàng:");
        lblCus.Location = new Point(0, 8);
        _cboCustomer = Theme.CreateComboBox(300);
        _cboCustomer.Location = new Point(92, 6);
        _cboCustomer.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _cboCustomer.SelectedIndexChanged += (_, _) => OnCustomerSelected();

        _lblCustomerInfo = new Label
        {
            Text = "Khách vãng lai  •  Ưu đãi mặc định: 0%",
            Font = Theme.FontSmall,
            ForeColor = Theme.AccentDark,
            Location = new Point(92, 36),
            AutoSize = true
        };
        customerPanel.Controls.AddRange(new Control[] { lblCus, _cboCustomer, _lblCustomerInfo });

        // Nút thao tác giỏ hàng
        var cartActions = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 40, Padding = new Padding(0, 2, 0, 2) };
        var btnInc = Theme.CreateOutlineButton("+1", 52, 32, "");
        btnInc.Click += (_, _) => AdjustSelectedCartQty(1);
        var btnDec = Theme.CreateOutlineButton("-1", 52, 32, "");
        btnDec.Click += (_, _) => AdjustSelectedCartQty(-1);
        var btnRemove = Theme.CreateButton("Xóa món", Theme.Danger, 112, 32, Theme.Icons.Delete);
        btnRemove.Click += (_, _) => RemoveSelectedCartItem();
        var btnClear = Theme.CreateOutlineButton("Xóa giỏ", 104, 32, Theme.Icons.Refresh);
        btnClear.Click += (_, _) => ClearCart();
        cartActions.Controls.AddRange(new Control[] { btnInc, btnDec, btnRemove, btnClear });

        // Bảng giỏ hàng
        _dgvCart = new DataGridView { Dock = DockStyle.Fill };
        Theme.StyleDataGridView(_dgvCart);

        // Khối tổng kết & xác nhận bán sách
        var checkoutPanel = new Panel { Dock = DockStyle.Bottom, Height = 256, Padding = new Padding(0, 8, 0, 0) };
        var tbl = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 198,
            ColumnCount = 2,
            RowCount = 7
        };
        tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46));
        tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54));
        for (int r = 0; r < 7; r++) tbl.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));

        _lblSubtotal = new Label { Text = "0 đ", Font = Theme.FontBold, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight };
        _numDiscount = new NumericUpDown { Minimum = 0, Maximum = 50, DecimalPlaces = 1, Value = 0, Width = 90, Font = Theme.FontBase, Anchor = AnchorStyles.Right };
        _numDiscount.ValueChanged += (_, _) => RecalculateTotals();
        _lblDiscountAmt = new Label { Text = "-0 đ", Font = Theme.FontBase, ForeColor = Theme.Danger, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight };
        _lblTotal = new Label { Text = "0 đ", Font = new Font(Theme.FontFamilyName, 13f, FontStyle.Bold), ForeColor = Theme.AccentDark, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight };

        _cboPayment = Theme.CreateComboBox(160);
        _cboPayment.Items.AddRange(new object[] { "Tiền mặt", "Chuyển khoản", "Thẻ ngân hàng" });
        _cboPayment.SelectedIndex = 0;
        _cboPayment.Anchor = AnchorStyles.Right;

        _numCashReceived = new NumericUpDown { Minimum = 0, Maximum = 100_000_000, Increment = 10_000, ThousandsSeparator = true, Width = 160, Font = Theme.FontBase, Anchor = AnchorStyles.Right };
        _numCashReceived.ValueChanged += (_, _) => UpdateChange();
        _lblChange = new Label { Text = "0 đ", Font = Theme.FontBold, ForeColor = Theme.Success, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight };

        tbl.Controls.Add(new Label { Text = "Tạm tính:", Font = Theme.FontBase, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
        tbl.Controls.Add(_lblSubtotal, 1, 0);
        tbl.Controls.Add(new Label { Text = "Giảm giá (%):", Font = Theme.FontBase, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 1);
        tbl.Controls.Add(_numDiscount, 1, 1);
        tbl.Controls.Add(new Label { Text = "Tiền giảm:", Font = Theme.FontBase, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 2);
        tbl.Controls.Add(_lblDiscountAmt, 1, 2);
        tbl.Controls.Add(new Label { Text = "TỔNG HÓA ĐƠN:", Font = Theme.FontBold, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 3);
        tbl.Controls.Add(_lblTotal, 1, 3);
        tbl.Controls.Add(new Label { Text = "Phương thức TT:", Font = Theme.FontBase, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 4);
        tbl.Controls.Add(_cboPayment, 1, 4);
        tbl.Controls.Add(new Label { Text = "Tiền khách đưa:", Font = Theme.FontBase, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 5);
        tbl.Controls.Add(_numCashReceived, 1, 5);
        tbl.Controls.Add(new Label { Text = "Tiền thối lại:", Font = Theme.FontBase, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 6);
        tbl.Controls.Add(_lblChange, 1, 6);

        var bottomBar = new Panel { Dock = DockStyle.Bottom, Height = 50 };
        _txtNote = Theme.CreateTextBox("Ghi chú hóa đơn (nếu có)...", 180);
        _txtNote.Dock = DockStyle.Fill;

        var btnCheckout = Theme.CreateButton("XÁC NHẬN BÁN & LƯU", Theme.Success, 198, 42, Theme.Icons.Check);
        btnCheckout.Dock = DockStyle.Right;
        btnCheckout.Click += (_, _) => Checkout();

        var noteWrap = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 7, 10, 0) };
        noteWrap.Controls.Add(_txtNote);

        bottomBar.Controls.Add(noteWrap);
        bottomBar.Controls.Add(btnCheckout);

        checkoutPanel.Controls.Add(tbl);
        checkoutPanel.Controls.Add(bottomBar);

        rightCard.Controls.Add(_dgvCart);
        rightCard.Controls.Add(checkoutPanel);
        rightCard.Controls.Add(cartActions);
        rightCard.Controls.Add(customerPanel);
        rightCard.Controls.Add(metaCard);
        rightCard.Controls.Add(rightHeader);

        split.Controls.Add(leftCard, 0, 0);
        split.Controls.Add(rightCard, 1, 0);
        Controls.Add(split);

        ReloadAll();
    }

    public void ReloadAll()
    {
        RefreshPendingInvoiceMeta();

        var categories = _services.Categories.GetAll();
        _categoryMap = categories.ToDictionary(c => c.Id, c => c.Name, StringComparer.OrdinalIgnoreCase);

        _cboCategory.Items.Clear();
        _cboCategory.Items.Add(new Category { Id = "ALL", Name = "Tất cả thể loại" });
        foreach (var c in categories) _cboCategory.Items.Add(c);
        _cboCategory.SelectedIndex = 0;

        string? selectedCusId = (_cboCustomer.SelectedItem as Customer)?.Id;
        _customers = _services.Customers.GetAll();
        _cboCustomer.Items.Clear();
        _cboCustomer.Items.Add(new Customer { Id = "", FullName = "Khách vãng lai", MembershipTier = "Thuong" });
        foreach (var c in _customers) _cboCustomer.Items.Add(c);
        _cboCustomer.SelectedIndex = 0;

        if (!string.IsNullOrEmpty(selectedCusId))
        {
            for (int i = 0; i < _cboCustomer.Items.Count; i++)
            {
                if (_cboCustomer.Items[i] is Customer cu && string.Equals(cu.Id, selectedCusId, StringComparison.OrdinalIgnoreCase))
                {
                    _cboCustomer.SelectedIndex = i;
                    break;
                }
            }
        }

        LoadBooks();
        RefreshCartGrid();
    }

    private void RefreshPendingInvoiceMeta()
    {
        _pendingInvoiceId = _services.Invoices.GenerateNewId(DateTime.Now);
        _lblInvoiceId.Text = $"Mã HĐ: {_pendingInvoiceId}";
        _lblInvoiceDate.Text = $"Ngày: {FormatHelper.Date(DateTime.Now)}";
        _lblStaffName.Text = $"NV: {_currentUser.FullName}";
    }

    private void StartNewInvoice()
    {
        if (_cart.Count > 0 && !Theme.Confirm("Hóa đơn hiện tại chưa được xác nhận. Bạn muốn hủy giỏ tạm để tạo hóa đơn mới? (Tồn kho không bị ảnh hưởng)"))
            return;

        _cart.Clear();
        _txtNote.Clear();
        _numCashReceived.Value = 0;
        if (_cboCustomer.Items.Count > 0) _cboCustomer.SelectedIndex = 0;
        _cboPayment.SelectedIndex = 0;
        RefreshPendingInvoiceMeta();
        RefreshCartGrid();
    }

    private void LoadBooks()
    {
        string? catId = (_cboCategory.SelectedItem as Category)?.Id;
        _displayedBooks = _services.Books.Search(_txtSearch.Text, catId, onlyActive: true);

        _dgvBooks.DataSource = _displayedBooks.Select(b => new
        {
            Ma = b.Id,
            TenSach = b.Title,
            TheLoai = _categoryMap.GetValueOrDefault(b.CategoryId, b.CategoryId),
            TonKho = b.StockQuantity,
            GiaBan = FormatHelper.Currency(b.SalePrice)
        }).ToList();

        if (_dgvBooks.Columns.Count >= 5)
        {
            _dgvBooks.Columns[0].HeaderText = "Mã";
            _dgvBooks.Columns[0].FillWeight = 13;
            _dgvBooks.Columns[1].HeaderText = "Tên sách";
            _dgvBooks.Columns[1].FillWeight = 42;
            _dgvBooks.Columns[2].HeaderText = "Thể loại";
            _dgvBooks.Columns[2].FillWeight = 20;
            _dgvBooks.Columns[3].HeaderText = "Tồn";
            _dgvBooks.Columns[3].FillWeight = 10;
            _dgvBooks.Columns[4].HeaderText = "Giá bán";
            _dgvBooks.Columns[4].FillWeight = 18;
        }

        UpdateSelectedBookPreview();
    }

    private void UpdateSelectedBookPreview()
    {
        if (_dgvBooks.CurrentRow == null || _dgvBooks.CurrentRow.Index < 0 || _dgvBooks.CurrentRow.Index >= _displayedBooks.Count)
        {
            _lblSelectedBookInfo.Text = "Chọn một đầu sách trong danh sách để xem đơn giá bán và tồn kho.";
            return;
        }

        var b = _displayedBooks[_dgvBooks.CurrentRow.Index];
        _lblSelectedBookInfo.Text = $"Đang chọn: {b.Title}  •  Đơn giá: {FormatHelper.Currency(b.SalePrice)}  •  Tồn kho: {b.StockQuantity} cuốn";
        _lblSelectedBookInfo.ForeColor = b.StockQuantity <= 0 ? Theme.Danger : Theme.AccentDark;
    }

    private void OnCustomerSelected()
    {
        if (_cboCustomer.SelectedItem is Customer cus)
        {
            if (string.IsNullOrWhiteSpace(cus.Id))
            {
                _lblCustomerInfo.Text = "Khách vãng lai  •  Ưu đãi mặc định: 0%";
                _numDiscount.Value = 0;
            }
            else
            {
                _lblCustomerInfo.Text = $"Hạng: {cus.TierDisplay}  •  Điểm: {cus.LoyaltyPoints}  •  Ưu đãi: {cus.DefaultDiscountPercent}%";
                _numDiscount.Value = cus.DefaultDiscountPercent;
            }
            RecalculateTotals();
        }
    }

    private void AddSelectedBookToCart()
    {
        if (_dgvBooks.CurrentRow == null || _dgvBooks.CurrentRow.Index < 0 || _dgvBooks.CurrentRow.Index >= _displayedBooks.Count)
        {
            Theme.ShowWarning("Vui lòng chọn một cuốn sách từ danh sách.");
            return;
        }

        var book = _displayedBooks[_dgvBooks.CurrentRow.Index];
        int qtyToAdd = (int)_numAddQty.Value;
        if (qtyToAdd <= 0)
        {
            Theme.ShowWarning("Số lượng bán phải lớn hơn 0.");
            return;
        }

        if (book.StockQuantity <= 0)
        {
            Theme.ShowWarning($"Sách '{book.Title}' hiện đã hết hàng trong kho.");
            return;
        }

        var existing = _cart.FirstOrDefault(i => string.Equals(i.BookId, book.Id, StringComparison.OrdinalIgnoreCase));
        int currentInCart = existing?.Quantity ?? 0;

        if (currentInCart + qtyToAdd > book.StockQuantity)
        {
            Theme.ShowWarning($"Sách '{book.Title}' chỉ còn {book.StockQuantity} cuốn trong kho (đang có {currentInCart} cuốn trong giỏ). Không thể bán vượt tồn kho.");
            return;
        }

        if (existing != null)
        {
            existing.Quantity += qtyToAdd;
        }
        else
        {
            _cart.Add(new InvoiceItem
            {
                BookId = book.Id,
                BookTitle = book.Title,
                Quantity = qtyToAdd,
                UnitPrice = book.SalePrice,
                ImportPriceSnapshot = book.ImportPrice
            });
        }

        _numAddQty.Value = 1;
        RefreshCartGrid();
    }

    private void AdjustSelectedCartQty(int delta)
    {
        if (_dgvCart.CurrentRow == null || _dgvCart.CurrentRow.Index < 0 || _dgvCart.CurrentRow.Index >= _cart.Count) return;

        int idx = _dgvCart.CurrentRow.Index;
        var item = _cart[idx];
        int newQty = item.Quantity + delta;

        if (newQty <= 0)
        {
            _cart.RemoveAt(idx);
        }
        else
        {
            var book = _services.Books.GetById(item.BookId);
            if (book != null && newQty > book.StockQuantity)
            {
                Theme.ShowWarning($"Sách '{book.Title}' chỉ còn tối đa {book.StockQuantity} cuốn trong kho.");
                return;
            }
            item.Quantity = newQty;
        }

        RefreshCartGrid();
    }

    private void RemoveSelectedCartItem()
    {
        if (_dgvCart.CurrentRow == null || _dgvCart.CurrentRow.Index < 0 || _dgvCart.CurrentRow.Index >= _cart.Count) return;
        _cart.RemoveAt(_dgvCart.CurrentRow.Index);
        RefreshCartGrid();
    }

    private void ClearCart()
    {
        if (_cart.Count == 0) return;
        if (!Theme.Confirm("Xóa toàn bộ sách trong giỏ hàng tạm? (Tồn kho chưa bị trừ)")) return;
        _cart.Clear();
        RefreshCartGrid();
    }

    private void RefreshCartGrid()
    {
        _dgvCart.DataSource = null;
        _dgvCart.DataSource = _cart.Select(i => new
        {
            Ma = i.BookId,
            TenSach = i.BookTitle,
            SL = i.Quantity,
            DonGia = FormatHelper.Currency(i.UnitPrice),
            ThanhTien = FormatHelper.Currency(i.LineTotal)
        }).ToList();

        if (_dgvCart.Columns.Count >= 5)
        {
            _dgvCart.Columns[0].HeaderText = "Mã";
            _dgvCart.Columns[0].FillWeight = 13;
            _dgvCart.Columns[1].HeaderText = "Tên sách";
            _dgvCart.Columns[1].FillWeight = 41;
            _dgvCart.Columns[2].HeaderText = "SL";
            _dgvCart.Columns[2].FillWeight = 10;
            _dgvCart.Columns[3].HeaderText = "Đơn giá";
            _dgvCart.Columns[3].FillWeight = 18;
            _dgvCart.Columns[4].HeaderText = "Thành tiền";
            _dgvCart.Columns[4].FillWeight = 20;
        }

        RecalculateTotals();
    }

    private decimal GetCurrentTotal()
    {
        decimal subtotal = _cart.Sum(i => i.LineTotal);
        decimal discount = Math.Round(subtotal * _numDiscount.Value / 100m, 0, MidpointRounding.AwayFromZero);
        return Math.Max(0m, subtotal - discount);
    }

    private void RecalculateTotals()
    {
        decimal subtotal = _cart.Sum(i => i.LineTotal);
        decimal discount = Math.Round(subtotal * _numDiscount.Value / 100m, 0, MidpointRounding.AwayFromZero);
        decimal total = Math.Max(0m, subtotal - discount);

        _lblSubtotal.Text = FormatHelper.Currency(subtotal);
        _lblDiscountAmt.Text = $"-{FormatHelper.Currency(discount)}";
        _lblTotal.Text = FormatHelper.Currency(total);

        if (_numCashReceived.Value < total)
            _numCashReceived.Value = total;

        UpdateChange();
    }

    private void UpdateChange()
    {
        decimal total = GetCurrentTotal();
        decimal change = _numCashReceived.Value - total;
        _lblChange.Text = change >= 0 ? FormatHelper.Currency(change) : $"Thiếu {FormatHelper.Currency(-change)}";
        _lblChange.ForeColor = change >= 0 ? Theme.Success : Theme.Danger;
    }

    private void Checkout()
    {
        if (_cart.Count == 0)
        {
            Theme.ShowWarning("Hóa đơn đang trống. Vui lòng thêm ít nhất một đầu sách trước khi xác nhận bán.");
            return;
        }

        decimal total = GetCurrentTotal();
        if (_cboPayment.SelectedItem?.ToString() == "Tiền mặt" && _numCashReceived.Value < total)
        {
            Theme.ShowWarning("Số tiền khách đưa nhỏ hơn tổng tiền hóa đơn.");
            return;
        }

        var selectedCus = _cboCustomer.SelectedItem as Customer;
        string cusName = string.IsNullOrWhiteSpace(selectedCus?.Id) ? "Khách vãng lai" : selectedCus.FullName;
        int totalQty = _cart.Sum(i => i.Quantity);

        if (!Theme.Confirm(
            $"Xác nhận lập hóa đơn {_pendingInvoiceId}?\n\n" +
            $"• Khách hàng: {cusName}\n" +
            $"• Tổng số sách: {totalQty} cuốn ({_cart.Count} đầu sách)\n" +
            $"• Tổng thanh toán: {FormatHelper.Currency(total)}\n\n" +
            $"Sau khi xác nhận, hệ thống sẽ lưu HoaDon.xml và trừ tồn kho trong Sach.xml.",
            "Xác nhận bán sách"))
        {
            return;
        }

        try
        {
            var invoice = new Invoice
            {
                Id = _pendingInvoiceId,
                InvoiceDate = DateTime.Now,
                CustomerId = selectedCus?.Id ?? "",
                CustomerName = cusName,
                StaffId = _currentUser.Id,
                StaffName = _currentUser.FullName,
                DiscountPercent = _numDiscount.Value,
                PaymentMethod = _cboPayment.SelectedItem?.ToString() ?? "Tiền mặt",
                Note = _txtNote.Text.Trim(),
                Items = _cart.Select(i => new InvoiceItem
                {
                    BookId = i.BookId,
                    BookTitle = i.BookTitle,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice,
                    ImportPriceSnapshot = i.ImportPriceSnapshot
                }).ToList()
            };

            var saved = _services.Invoices.CreateInvoice(invoice, _services.Books, _services.Customers);

            _cart.Clear();
            _txtNote.Clear();
            _numCashReceived.Value = 0;
            ReloadAll();
            InvoiceCompleted?.Invoke();

            using var preview = new InvoicePreviewForm(saved);
            preview.ShowDialog(FindForm());
        }
        catch (Exception ex)
        {
            Theme.ShowError(ex.Message);
        }
    }
}
