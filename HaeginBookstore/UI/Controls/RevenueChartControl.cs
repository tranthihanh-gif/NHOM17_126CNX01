using System.Drawing.Drawing2D;
using System.Drawing.Text;
using HaeginBookstore.Models;
using HaeginBookstore.Utils;

namespace HaeginBookstore.UI.Controls;

public class RevenueChartControl : Control
{
    private List<DailyRevenuePoint> _points = new();
    private readonly List<RectangleF> _barRects = new();
    private int _hoveredIndex = -1;
    private readonly ToolTip _toolTip = new();

    public RevenueChartControl()
    {
        DoubleBuffered = true;
        BackColor = Theme.CardBg;
        MinimumSize = new Size(300, 220);

        MouseMove += RevenueChartControl_MouseMove;
        MouseLeave += (_, _) =>
        {
            if (_hoveredIndex != -1)
            {
                _hoveredIndex = -1;
                _toolTip.Hide(this);
                Invalidate();
            }
        };
    }

    public void SetData(List<DailyRevenuePoint> points)
    {
        _points = points ?? new List<DailyRevenuePoint>();
        _hoveredIndex = -1;
        Invalidate();
    }

    private void RevenueChartControl_MouseMove(object? sender, MouseEventArgs e)
    {
        int found = -1;
        for (int i = 0; i < _barRects.Count; i++)
        {
            if (_barRects[i].Contains(e.Location))
            {
                found = i;
                break;
            }
        }

        if (found != _hoveredIndex)
        {
            _hoveredIndex = found;
            if (found >= 0 && found < _points.Count)
            {
                var pt = _points[found];
                _toolTip.Show($"{pt.Date:dd/MM/yyyy}\nDoanh thu: {FormatHelper.Currency(pt.Revenue)}\nSố hóa đơn: {pt.InvoiceCount}", this, e.X + 14, e.Y - 10, 4000);
            }
            else
            {
                _toolTip.Hide(this);
            }
            Invalidate();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        g.Clear(BackColor);

        _barRects.Clear();

        if (_points.Count == 0)
        {
            using var brush = new SolidBrush(Theme.TextMuted);
            var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString("Chưa có dữ liệu doanh thu.", Theme.FontBase, brush, ClientRectangle, sf);
            return;
        }

        const int padLeft = 68;
        const int padRight = 20;
        const int padTop = 30;
        const int padBottom = 38;

        int chartW = Math.Max(40, Width - padLeft - padRight);
        int chartH = Math.Max(40, Height - padTop - padBottom);

        decimal maxVal = _points.Max(p => p.Revenue);
        if (maxVal <= 0) maxVal = 500_000m;
        else maxVal = Math.Ceiling(maxVal / 100_000m) * 100_000m;

        using var gridPen = new Pen(ColorTranslator.FromHtml("#EFEAF8"), 1);
        using var axisBrush = new SolidBrush(Theme.TextMuted);
        using var valueBrush = new SolidBrush(Theme.AccentDark);

        int gridLines = 4;
        for (int i = 0; i <= gridLines; i++)
        {
            float y = padTop + chartH - (chartH * i / (float)gridLines);
            g.DrawLine(gridPen, padLeft, y, padLeft + chartW, y);

            decimal tickVal = maxVal * i / gridLines;
            string tickLabel = tickVal >= 1_000_000m
                ? $"{tickVal / 1_000_000m:0.#}tr"
                : tickVal >= 1_000m
                    ? $"{tickVal / 1_000m:0}k"
                    : "0";

            var rect = new RectangleF(4, y - 9, padLeft - 10, 18);
            var sfRight = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center };
            g.DrawString(tickLabel, Theme.FontSmall, axisBrush, rect, sfRight);
        }

        float slotW = chartW / (float)_points.Count;
        float barW = Math.Min(42f, Math.Max(18f, slotW * 0.48f));

        for (int i = 0; i < _points.Count; i++)
        {
            var pt = _points[i];
            float ratio = maxVal > 0 ? (float)(pt.Revenue / maxVal) : 0f;
            float barH = Math.Max(pt.Revenue > 0 ? 6f : 0f, chartH * ratio);
            float x = padLeft + i * slotW + (slotW - barW) / 2f;
            float y = padTop + chartH - barH;

            var barRect = new RectangleF(x, y, barW, barH);
            _barRects.Add(new RectangleF(x - 6, padTop, barW + 12, chartH));

            if (barH > 0)
            {
                Color topColor = i == _hoveredIndex ? Theme.AccentDark : Theme.Accent;
                Color botColor = i == _hoveredIndex ? Theme.Accent : Theme.Blend(Theme.BrandPrimary, Theme.Accent, 0.45);

                using var barPath = Theme.CreateRoundedPath(barRect, Math.Min(8f, barH / 2f));
                using var barBrush = new LinearGradientBrush(
                    new RectangleF(x, y, barW, Math.Max(1, barH)),
                    topColor,
                    botColor,
                    LinearGradientMode.Vertical);
                g.FillPath(barBrush, barPath);

                string valText = pt.Revenue >= 1_000_000m
                    ? $"{pt.Revenue / 1_000_000m:0.##}tr"
                    : $"{pt.Revenue / 1_000m:0}k";
                var sfCenter = new StringFormat { Alignment = StringAlignment.Center };
                g.DrawString(valText, Theme.FontSmallBold, valueBrush, new RectangleF(x - 16, y - 20, barW + 32, 16), sfCenter);
            }

            var sfX = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Near };
            g.DrawString(pt.Label, i == _hoveredIndex ? Theme.FontSmallBold : Theme.FontSmall,
                i == _hoveredIndex ? valueBrush : axisBrush,
                new RectangleF(x - 12, padTop + chartH + 8, barW + 24, 20), sfX);
        }
    }
}
