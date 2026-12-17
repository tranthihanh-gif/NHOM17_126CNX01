using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace HaeginBookstore.UI;

/// <summary>
/// Card bo góc thanh lịch với nền trắng #FFFFFF, viền mảnh và bóng đổ siêu nhẹ.
/// </summary>
public class RoundedCardPanel : Panel
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int CornerRadius { get; set; } = 14;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color BorderColor { get; set; } = Theme.CardBorder;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color FillColor { get; set; } = Theme.CardBg;

    public RoundedCardPanel()
    {
        DoubleBuffered = true;
        BackColor = Theme.CardBg;
        Padding = new Padding(16);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        // Tô màu nền vùng ngoài góc bo bằng màu của container cha để bo góc mượt không răng cưa
        Color parentBg = Parent?.BackColor ?? Theme.PageBg;
        using var bgBrush = new SolidBrush(parentBg);
        e.Graphics.FillRectangle(bgBrush, ClientRectangle);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var rect = new RectangleF(1, 1, Width - 3, Height - 3);
        var shadowRect = new RectangleF(2, 3, Width - 4, Height - 4);

        using (var shadowPath = Theme.CreateRoundedPath(shadowRect, CornerRadius))
        using (var shadowBrush = new SolidBrush(Color.FromArgb(14, 109, 40, 217)))
        {
            g.FillPath(shadowBrush, shadowPath);
        }

        using var path = Theme.CreateRoundedPath(rect, CornerRadius);
        using var fillBrush = new SolidBrush(FillColor);
        using var borderPen = new Pen(BorderColor, 1f);
        g.FillPath(fillBrush, path);
        g.DrawPath(borderPen, path);
    }
}

/// <summary>
/// Nút bấm bo góc thống nhất cho toàn bộ ứng dụng, hỗ trợ icon monochrome sắc nét và hiệu ứng hover mượt nhẹ.
/// </summary>
public class RoundedButton : Button
{
    private bool _isHovered;
    private bool _isPressed;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int CornerRadius { get; set; } = 9;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string IconGlyph { get; set; } = string.Empty;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsOutline { get; set; }

    public RoundedButton()
    {
        DoubleBuffered = true;
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Font = Theme.FontBold;
        Cursor = Cursors.Hand;
        UseVisualStyleBackColor = false;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _isHovered = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _isHovered = false;
        _isPressed = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs mevent)
    {
        _isPressed = true;
        Invalidate();
        base.OnMouseDown(mevent);
    }

    protected override void OnMouseUp(MouseEventArgs mevent)
    {
        _isPressed = false;
        Invalidate();
        base.OnMouseUp(mevent);
    }

    protected override void OnPaint(PaintEventArgs pevent)
    {
        var g = pevent.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        Color parentBg = Parent?.BackColor ?? Theme.CardBg;
        using (var bg = new SolidBrush(parentBg))
            g.FillRectangle(bg, ClientRectangle);

        var rect = new RectangleF(1, 1, Width - 3, Height - 3);
        using var path = Theme.CreateRoundedPath(rect, CornerRadius);

        Color fill;
        Color textCol;
        Color borderCol;

        if (!Enabled)
        {
            fill = ColorTranslator.FromHtml("#EFEBF7");
            textCol = Theme.TextMuted;
            borderCol = Theme.CardBorder;
        }
        else if (IsOutline)
        {
            fill = _isPressed
                ? Theme.PrimarySoft
                : _isHovered ? ColorTranslator.FromHtml("#FAF5FF") : Theme.CardBg;
            textCol = _isHovered ? Theme.AccentDark : Theme.TextPrimary;
            borderCol = _isHovered ? Theme.Accent : Theme.InputBorder;
        }
        else
        {
            fill = _isPressed
                ? Theme.Blend(BackColor, Color.Black, 0.16)
                : _isHovered ? Theme.Blend(BackColor, Theme.AccentDark, 0.16) : BackColor;
            textCol = ForeColor;
            borderCol = Color.Transparent;
        }

        using (var brush = new SolidBrush(fill))
            g.FillPath(brush, path);

        if (borderCol != Color.Transparent)
        {
            using var pen = new Pen(borderCol, 1f);
            g.DrawPath(pen, path);
        }

        string labelText = Text.Trim();
        bool hasIcon = !string.IsNullOrEmpty(IconGlyph);

        using var textBrush = new SolidBrush(textCol);
        using var iconFont = new Font(Theme.IconFontName, 10f, FontStyle.Regular);

        if (hasIcon)
        {
            var iconSize = TextRenderer.MeasureText(g, IconGlyph, iconFont, Size, TextFormatFlags.NoPadding);
            var textSize = TextRenderer.MeasureText(g, labelText, Font, Size, TextFormatFlags.NoPadding);
            int gap = string.IsNullOrEmpty(labelText) ? 0 : 6;
            int totalW = iconSize.Width + gap + textSize.Width;
            int startX = Math.Max(8, (Width - totalW) / 2);

            TextRenderer.DrawText(g, IconGlyph, iconFont,
                new Rectangle(startX, 0, iconSize.Width + 2, Height),
                textCol, TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);

            if (!string.IsNullOrEmpty(labelText))
            {
                TextRenderer.DrawText(g, labelText, Font,
                    new Rectangle(startX + iconSize.Width + gap, 0, Width - (startX + iconSize.Width + gap) - 4, Height),
                    textCol, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            }
        }
        else
        {
            TextRenderer.DrawText(g, labelText, Font, ClientRectangle, textCol,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }
}

/// <summary>
/// Nút điều hướng Sidebar bo góc pill, có icon monochrome, thanh nhấn tím #8B5CF6 và hiệu ứng hover mềm.
/// </summary>
public class NavMenuButton : Button
{
    private bool _isHovered;
    private bool _isActive;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string IconGlyph { get; set; } = string.Empty;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsActive
    {
        get => _isActive;
        set { _isActive = value; Invalidate(); }
    }

    public NavMenuButton()
    {
        DoubleBuffered = true;
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Width = 216;
        Height = 44;
        Font = Theme.FontBold;
        Cursor = Cursors.Hand;
        Margin = new Padding(0, 2, 0, 2);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _isHovered = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _isHovered = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnPaint(PaintEventArgs pevent)
    {
        var g = pevent.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        using (var bg = new SolidBrush(Theme.SidebarBg))
            g.FillRectangle(bg, ClientRectangle);

        var pillRect = new RectangleF(2, 2, Width - 5, Height - 4);
        using var pillPath = Theme.CreateRoundedPath(pillRect, 10);

        if (_isActive)
        {
            using var activeGrad = new LinearGradientBrush(pillRect,
                Theme.SidebarActiveBg,
                Theme.BrandSoft,
                LinearGradientMode.Horizontal);
            g.FillPath(activeGrad, pillPath);

            using var activeBorder = new Pen(Theme.Blend(Theme.BrandPrimary, Theme.Accent, 0.35), 1f);
            g.DrawPath(activeBorder, pillPath);

            // Thanh chỉ báo bên trái màu tím nhấn #8B5CF6
            using var indicatorPath = Theme.CreateRoundedPath(new RectangleF(5, 10, 4, Height - 20), 2);
            using var indicatorBrush = new SolidBrush(Theme.Accent);
            g.FillPath(indicatorBrush, indicatorPath);
        }
        else if (_isHovered)
        {
            using var hoverBrush = new SolidBrush(Theme.SidebarHover);
            g.FillPath(hoverBrush, pillPath);
        }

        Color iconColor = _isActive ? Theme.AccentDark : (_isHovered ? Theme.Accent : Theme.TextMuted);
        Color textColor = _isActive ? Theme.AccentDark : (_isHovered ? Theme.TextPrimary : Theme.SidebarText);

        using var iconFont = new Font(Theme.IconFontName, 12f, FontStyle.Regular);
        TextRenderer.DrawText(g, IconGlyph, iconFont,
            new Rectangle(18, 0, 26, Height),
            iconColor, TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);

        using var textFont = new Font(Theme.FontFamilyName, 9.5f, _isActive ? FontStyle.Bold : FontStyle.Regular);
        TextRenderer.DrawText(g, Text.Trim(), textFont,
            new Rectangle(50, 0, Width - 58, Height),
            textColor, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
    }
}

/// <summary>
/// Logo vector HAEGIN BOOKSTORE thanh lịch với biểu tượng sách mở kết hợp màu chủ đạo #FFCCFF, #8B5CF6, #6D28D9.
/// </summary>
public class HaeginLogoPanel : Panel
{
    public HaeginLogoPanel()
    {
        DoubleBuffered = true;
        Height = 84;
        BackColor = Theme.SidebarBg;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        using (var bg = new SolidBrush(BackColor))
            g.FillRectangle(bg, ClientRectangle);

        // Hộp biểu tượng bo góc phối gradient #FFCCFF -> #8B5CF6
        var badgeRect = new RectangleF(18, 18, 44, 44);
        using (var badgePath = Theme.CreateRoundedPath(badgeRect, 12))
        using (var grad = new LinearGradientBrush(badgeRect, Theme.BrandPrimary, Theme.Accent, 45f))
        {
            g.FillPath(grad, badgePath);
        }

        // Vẽ biểu tượng quyển sách mở thanh lịch bên trong badge
        using (var pen = new Pen(Color.White, 2.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
        {
            float cx = badgeRect.X + badgeRect.Width / 2f;
            float topY = badgeRect.Y + 13;
            float botY = badgeRect.Y + 31;

            // Trang trái
            g.DrawBezier(pen, cx, topY + 2, cx - 5, topY - 1, cx - 10, topY, cx - 12, topY + 2);
            g.DrawLine(pen, cx - 12, topY + 2, cx - 12, botY - 1);
            g.DrawBezier(pen, cx - 12, botY - 1, cx - 8, botY - 3, cx - 4, botY - 2, cx, botY + 1);

            // Trang phải
            g.DrawBezier(pen, cx, topY + 2, cx + 5, topY - 1, cx + 10, topY, cx + 12, topY + 2);
            g.DrawLine(pen, cx + 12, topY + 2, cx + 12, botY - 1);
            g.DrawBezier(pen, cx + 12, botY - 1, cx + 8, botY - 3, cx + 4, botY - 2, cx, botY + 1);

            // Gáy sách giữa
            g.DrawLine(pen, cx, topY + 2, cx, botY + 1);
        }

        // Chữ HAEGIN + BOOKSTORE
        using var titleFont = new Font(Theme.FontFamilyName, 14f, FontStyle.Bold);
        using var subFont = new Font(Theme.FontFamilyName, 7.8f, FontStyle.Bold);
        using var titleBrush = new SolidBrush(Theme.AccentDark);
        using var subBrush = new SolidBrush(Theme.TextMuted);

        g.DrawString("HAEGIN", titleFont, titleBrush, 72, 17);
        g.DrawString("BOOKSTORE", subFont, subBrush, 74, 43);

        // Đường phân tách mảnh phía dưới logo
        using var divPen = new Pen(Theme.SidebarBorder, 1f);
        g.DrawLine(divPen, 18, Height - 1, Width - 18, Height - 1);
    }
}

/// <summary>
/// Avatar tròn thanh lịch hiển thị tên viết tắt người dùng trên Header.
/// </summary>
public class UserAvatarBadge : Control
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Initials { get; set; } = "HB";

    public UserAvatarBadge()
    {
        DoubleBuffered = true;
        Size = new Size(38, 38);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        using (var bg = new SolidBrush(Parent?.BackColor ?? Theme.CardBg))
            g.FillRectangle(bg, ClientRectangle);

        var circle = new RectangleF(1, 1, Width - 3, Height - 3);
        using var grad = new LinearGradientBrush(circle, Theme.BrandPrimary, Theme.Accent, 45f);
        g.FillEllipse(grad, circle);

        using var border = new Pen(Theme.AccentDark, 1f);
        g.DrawEllipse(border, circle);

        using var font = new Font(Theme.FontFamilyName, 9.5f, FontStyle.Bold);
        TextRenderer.DrawText(g, Initials, font, ClientRectangle, Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}
