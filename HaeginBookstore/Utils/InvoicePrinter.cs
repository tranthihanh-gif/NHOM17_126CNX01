using System.Drawing.Printing;
using System.Text;
using HaeginBookstore.Models;

namespace HaeginBookstore.Utils;

public static class InvoicePrinter
{
    public static string BuildReceiptText(Invoice invoice)
    {
        var sb = new StringBuilder();
        sb.AppendLine("==========================================================");
        sb.AppendLine("                 NHÀ SÁCH HAEGIN BOOKSTORE                ");
        sb.AppendLine("      Địa chỉ: 128 Nguyễn Văn Cừ, Quận 5, TP. Hồ Chí Minh ");
        sb.AppendLine("      Hotline: 1900 6868   |   Web: haeginbooks.vn        ");
        sb.AppendLine("==========================================================");
        sb.AppendLine("                    HÓA ĐƠN BÁN HÀNG                      ");
        sb.AppendLine("----------------------------------------------------------");
        sb.AppendLine($"Mã hóa đơn : {invoice.Id}");
        sb.AppendLine($"Ngày lập   : {FormatHelper.DateTimeFull(invoice.InvoiceDate)}");
        sb.AppendLine($"Nhân viên  : {invoice.StaffName} ({invoice.StaffId})");
        sb.AppendLine($"Khách hàng : {invoice.CustomerName}");
        sb.AppendLine($"Thanh toán : {invoice.PaymentMethod}");
        sb.AppendLine($"Trạng thái : {invoice.StatusDisplay}");
        sb.AppendLine("----------------------------------------------------------");
        sb.AppendLine($"{"Tên sách",-28} {"SL",4} {"Đơn giá",11} {"Thành tiền",12}");
        sb.AppendLine("----------------------------------------------------------");

        foreach (var item in invoice.Items)
        {
            string title = item.BookTitle.Length > 27 ? item.BookTitle[..24] + "..." : item.BookTitle;
            sb.AppendLine($"{title,-28} {item.Quantity,4} {FormatHelper.Number(item.UnitPrice),11} {FormatHelper.Number(item.LineTotal),12}");
        }

        sb.AppendLine("----------------------------------------------------------");
        sb.AppendLine($"{"Tạm tính:",-42} {FormatHelper.Currency(invoice.Subtotal),15}");
        sb.AppendLine($"{"Giảm giá (" + invoice.DiscountPercent.ToString("0.##") + "%):",-42} {"-" + FormatHelper.Currency(invoice.DiscountAmount),15}");
        sb.AppendLine($"{"TỔNG THANH TOÁN:",-42} {FormatHelper.Currency(invoice.TotalAmount),15}");
        if (!string.IsNullOrWhiteSpace(invoice.Note))
        {
            sb.AppendLine("----------------------------------------------------------");
            sb.AppendLine($"Ghi chú: {invoice.Note}");
        }
        sb.AppendLine("==========================================================");
        sb.AppendLine("       Cảm ơn quý khách đã mua sắm tại Nhà sách HAEGIN!   ");
        sb.AppendLine("             Hẹn gặp lại quý khách lần sau.               ");
        sb.AppendLine("==========================================================");
        return sb.ToString();
    }

    public static PrintDocument CreatePrintDocument(Invoice invoice)
    {
        string text = BuildReceiptText(invoice);
        var doc = new PrintDocument { DocumentName = $"HoaDon_{invoice.Id}" };
        doc.PrintPage += (_, e) =>
        {
            using var font = new Font("Consolas", 10f);
            e.Graphics?.DrawString(text, font, Brushes.Black, new RectangleF(40, 40, e.MarginBounds.Width, e.MarginBounds.Height));
            e.HasMorePages = false;
        };
        return doc;
    }
}
