using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace HaeginBookstore.UI.Controls;

public class StatCard : RoundedCardPanel
{
    private readonly Label _lblTitle;
    private readonly Label _lblValue;
    private readonly Label _lblSub;
    private Color _accentColor;
    private string _iconGlyph;

    public StatCard(string title, Color accentColor, string iconGlyph = "")
    {
        _accentColor = accentColor;
        _iconGlyph = iconGlyph;
        CornerRadius = 14;
        Margin = new Padding(6);
        Padding = new Padding(18, 16, 62, 14);
        MinimumSize = new Size(190, 114);

        _lblTitle = new Label
        {
            Text = title.ToUpperInvariant(),
            Font = new Font(Theme.FontFamilyName, 8f, FontStyle.Bold),
            ForeColor = Theme.TextMuted,
            BackColor = Color.Transparent,
            Dock = DockStyle.Top,
            Height = 20
        };

        _lblValue = new Label
        {
            Text = "0",
            Font = Theme.FontKpi,
            ForeColor = Theme.TextPrimary,
            BackColor = Color.Transparent,
            Dock = DockStyle.Top,
            Height = 38,
            TextAlign = ContentAlignment.MiddleLeft
        };

        _lblSub = new Label
        {
            Text = string.Empty,
            Font = Theme.FontSmall,
            ForeColor = Theme.TextSecondary,
            BackColor = Color.Transparent,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.BottomLeft
        };

        Controls.Add(_lblSub);
        Controls.Add(_lblValue);
        Controls.Add(_lblTitle);
    }

    public void SetData(string value, string subtitle, Color? valueColor = null)
    {
        _lblValue.Text = value;
        _lblSub.Text = subtitle;
        _lblValue.ForeColor = valueColor ?? Theme.TextPrimary;
    }

    public void SetAccent(Color accentColor, string? iconGlyph = null)
    {
        _accentColor = accentColor;
        if (iconGlyph != null) _iconGlyph = iconGlyph;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        // Thanh nhấn mềm phía trên bên trái
        using (var topPill = Theme.CreateRoundedPath(new RectangleF(18, 1, 44, 4), 2))
        using (var accentBrush = new SolidBrush(_accentColor))
        {
            g.FillPath(accentBrush, topPill);
        }

        // Hộp icon tròn thanh lịch góc trên phải
        if (!string.IsNullOrEmpty(_iconGlyph))
        {
            var iconRect = new RectangleF(Width - 54, 16, 38, 38);
            using var badgePath = Theme.CreateRoundedPath(iconRect, 11);
            using var softBg = new SolidBrush(Theme.Blend(_accentColor, Color.White, 0.86));
            g.FillPath(softBg, badgePath);

            using var iconFont = new Font(Theme.IconFontName, 13f, FontStyle.Regular);
            TextRenderer.DrawText(g, _iconGlyph, iconFont,
                Rectangle.Round(iconRect),
                _accentColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }
}
