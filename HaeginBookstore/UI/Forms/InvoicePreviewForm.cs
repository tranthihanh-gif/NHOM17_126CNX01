using HaeginBookstore.Models;
using HaeginBookstore.Utils;

namespace HaeginBookstore.UI.Forms;

public class InvoicePreviewForm : Form
{
    private readonly Invoice _invoice;
    private readonly TextBox _txtReceipt;

    public InvoicePreviewForm(Invoice invoice)
    {
        _invoice = invoice;

        Text = $"Chi tiết hóa đơn {invoice.Id} - HAEGIN BOOKSTORE";
        Size = new Size(740, 660);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Theme.PageBg;
        Font = Theme.FontBase;

        var wrap = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16) };

        var tabs = new TabControl { Dock = DockStyle.Fill, Font = Theme.FontBold };

        // Tab 1: Chi tiết hóa đơn dạng bảng trực quan
        var tabDetail = new TabPage("Chi tiết hóa đơn") { BackColor = Theme.PageBg, Padding = new Padding(8) };
        var detailCard = Theme.CreateCardPanel(new Padding(16));
        detailCard.Dock = DockStyle.Fill;

        var lblHeader = Theme.CreateSectionHeader($"Hóa đơn {invoice.Id}  •  {invoice.StatusDisplay}");
        lblHeader.Dock = DockStyle.Top;
        lblHeader.Height = 30;

        var infoGrid = new TableLayoutPanel { Dock = DockStyle.Top, Height = 82, ColumnCount = 2, RowCount = 3, Margin = new Padding(0, 4, 0, 8) };
        infoGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        infoGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        infoGrid.Controls.Add(new Label { Text = $"Ngày lập: {FormatHelper.DateTimeFull(invoice.InvoiceDate)}", Font = Theme.FontBase, Dock = DockStyle.Fill }, 0, 0);
        infoGrid.Controls.Add(new Label { Text = $"Nhân viên: {invoice.StaffName} ({invoice.StaffId})", Font = Theme.FontBase, Dock = DockStyle.Fill }, 1, 0);
        infoGrid.Controls.Add(new Label { Text = $"Khách hàng: {invoice.CustomerName}", Font = Theme.FontBold, ForeColor = Theme.AccentDark, Dock = DockStyle.Fill }, 0, 1);
        infoGrid.Controls.Add(new Label { Text = $"Thanh toán: {invoice.PaymentMethod}", Font = Theme.FontBase, Dock = DockStyle.Fill }, 1, 1);
        infoGrid.Controls.Add(new Label { Text = $"Ghi chú: {(string.IsNullOrWhiteSpace(invoice.Note) ? "Không có" : invoice.Note)}", Font = Theme.FontSmall, ForeColor = Theme.TextSecondary, Dock = DockStyle.Fill }, 0, 2);
        infoGrid.SetColumnSpan(infoGrid.GetControlFromPosition(0, 2)!, 2);

        var dgvItems = new DataGridView { Dock = DockStyle.Fill };
        Theme.StyleDataGridView(dgvItems);
        dgvItems.DataSource = invoice.Items.Select(i => new
        {
            MaSach = i.BookId,
            TenSach = i.BookTitle,
            SoLuong = i.Quantity,
            DonGia = FormatHelper.Currency(i.UnitPrice),
            ThanhTien = FormatHelper.Currency(i.LineTotal)
        }).ToList();
        if (dgvItems.Columns.Count >= 5)
        {
            dgvItems.Columns[0].HeaderText = "Mã sách";
            dgvItems.Columns[0].FillWeight = 14;
            dgvItems.Columns[1].HeaderText = "Tên sách";
            dgvItems.Columns[1].FillWeight = 42;
            dgvItems.Columns[2].HeaderText = "SL";
            dgvItems.Columns[2].FillWeight = 10;
            dgvItems.Columns[3].HeaderText = "Đơn giá";
            dgvItems.Columns[3].FillWeight = 17;
            dgvItems.Columns[4].HeaderText = "Thành tiền";
            dgvItems.Columns[4].FillWeight = 17;
        }

        var totalFooter = new RoundedCardPanel
        {
            Dock = DockStyle.Bottom,
            Height = 76,
            CornerRadius = 10,
            FillColor = Theme.PrimarySoft,
            BorderColor = Theme.BrandPrimary,
            Padding = new Padding(14, 8, 14, 8)
        };
        var lblSummary = new Label
        {
            Text = $"Tạm tính: {FormatHelper.Currency(invoice.Subtotal)}   •   Giảm giá ({invoice.DiscountPercent:0.##}%): -{FormatHelper.Currency(invoice.DiscountAmount)}",
            Font = Theme.FontSmallBold,
            ForeColor = Theme.TextSecondary,
            Dock = DockStyle.Top,
            Height = 22,
            TextAlign = ContentAlignment.MiddleRight
        };
        var lblGrand = new Label
        {
            Text = $"TỔNG THANH TOÁN: {FormatHelper.Currency(invoice.TotalAmount)}",
            Font = new Font(Theme.FontFamilyName, 13.5f, FontStyle.Bold),
            ForeColor = Theme.AccentDark,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleRight
        };
        totalFooter.Controls.Add(lblGrand);
        totalFooter.Controls.Add(lblSummary);

        detailCard.Controls.Add(dgvItems);
        detailCard.Controls.Add(totalFooter);
        detailCard.Controls.Add(infoGrid);
        detailCard.Controls.Add(lblHeader);
        tabDetail.Controls.Add(detailCard);

        // Tab 2: Bản xem trước phiếu in
        var tabPrint = new TabPage("Mẫu phiếu in") { BackColor = Theme.PageBg, Padding = new Padding(8) };
        var printCard = Theme.CreateCardPanel(new Padding(14));
        printCard.Dock = DockStyle.Fill;

        _txtReceipt = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            Font = new Font("Consolas", 10f),
            BackColor = Theme.PageBg,
            ForeColor = Theme.TextPrimary,
            BorderStyle = BorderStyle.FixedSingle,
            Text = InvoicePrinter.BuildReceiptText(invoice)
        };
        printCard.Controls.Add(_txtReceipt);
        tabPrint.Controls.Add(printCard);

        tabs.TabPages.Add(tabDetail);
        tabs.TabPages.Add(tabPrint);
        wrap.Controls.Add(tabs);

        var bottomBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 60,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(16, 12, 16, 12),
            BackColor = Theme.CardBg
        };

        var btnClose = Theme.CreateOutlineButton("Đóng", 92, 36);
        btnClose.Click += (_, _) => Close();

        var btnPrint = Theme.CreateButton("In hóa đơn", Theme.Accent, 126, 36, Theme.Icons.Print);
        btnPrint.Click += (_, _) => PrintInvoice();

        var btnSaveTxt = Theme.CreateButton("Lưu phiếu (.txt)", Theme.Success, 146, 36, Theme.Icons.Export);
        btnSaveTxt.Click += (_, _) => SaveReceiptText();

        bottomBar.Controls.AddRange(new Control[] { btnClose, btnPrint, btnSaveTxt });

        Controls.Add(wrap);
        Controls.Add(bottomBar);
    }

    private void PrintInvoice()
    {
        try
        {
            using var doc = InvoicePrinter.CreatePrintDocument(_invoice);
            using var preview = new PrintPreviewDialog { Document = doc, Width = 800, Height = 650 };
            preview.ShowDialog(this);
        }
        catch (Exception ex)
        {
            Theme.ShowError($"Không thể mở hộp thoại in: {ex.Message}");
        }
    }

    private void SaveReceiptText()
    {
        using var sfd = new SaveFileDialog
        {
            Filter = "Text files (*.txt)|*.txt",
            FileName = $"HoaDon_{_invoice.Id}.txt"
        };
        if (sfd.ShowDialog() != DialogResult.OK) return;

        File.WriteAllText(sfd.FileName, _txtReceipt.Text);
        Theme.ShowInfo($"Đã lưu phiếu hóa đơn tại:\n{sfd.FileName}");
    }
}
