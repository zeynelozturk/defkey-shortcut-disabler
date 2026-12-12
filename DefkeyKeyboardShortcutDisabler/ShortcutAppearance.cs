using System.Drawing.Drawing2D;

namespace DefkeyKeyboardShortcutDisabler;

internal static class ShortcutAppearance
{
    private static bool IsLight => SystemColors.Window.GetBrightness() >= 0.5f;
    public static Color Accent => IsLight ? Color.FromArgb(128, 59, 36) : Color.FromArgb(255, 191, 158);
    public static Color AccentText => IsLight ? Color.White : Color.FromArgb(55, 28, 17);
    public static Color Line => IsLight ? Color.FromArgb(221, 210, 197) : Color.FromArgb(88, 74, 65);
    public static Color MutedText => SystemInformation.HighContrast ? SystemColors.WindowText
        : IsLight ? Color.FromArgb(99, 85, 75) : Color.FromArgb(200, 185, 174);
    public static Color RowSurface => SystemInformation.HighContrast ? SystemColors.Control
        : IsLight ? Color.FromArgb(250, 248, 245) : Color.FromArgb(43, 38, 34);
    public static Color ActiveSurface => SystemInformation.HighContrast ? SystemColors.Control
        : IsLight ? Color.FromArgb(255, 239, 221) : Color.FromArgb(69, 43, 25);

    public static Color ActiveOutline => IsLight ? Color.FromArgb(196, 85, 0) : Color.FromArgb(255, 157, 0);

    public static GraphicsPath RoundRectangle(RectangleF bounds, float radius)
    {
        float diameter = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));
        var path = new GraphicsPath();
        path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }
}

// Retain standard Button activation, keyboard navigation and UI Automation.
internal sealed class ShortcutButton : Button
{
    private readonly bool _primary;
    private readonly bool _quiet;
    private bool _hovered;
    private bool _pressed;

    public ShortcutButton(string text, bool primary = false, bool quiet = false)
    {
        Text = text;
        _primary = primary;
        _quiet = quiet;
        AutoSize = true;
        Padding = new Padding(10, 5, 10, 5);
        Margin = Padding.Empty;
        SetStyle(ControlStyles.OptimizedDoubleBuffer, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (SystemInformation.HighContrast || ClientSize.Width <= 2 || ClientSize.Height <= 2)
        {
            base.OnPaint(e);
            return;
        }

        Color accent = ShortcutAppearance.Accent;
        Color surface = Parent?.BackColor ?? SystemColors.Window;
        Color fill = _quiet ? surface : SystemColors.Window;
        Color textColor = _quiet ? ShortcutAppearance.MutedText : SystemColors.WindowText;
        if (Enabled && _primary)
        {
            fill = accent;
            textColor = ShortcutAppearance.AccentText;
        }
        else if (!Enabled)
        {
            fill = ShortcutAppearance.RowSurface;
            textColor = SystemColors.GrayText;
        }

        if (Enabled && (_pressed || _hovered))
            fill = ControlPaint.Dark(fill, _pressed ? 0.12f : 0.05f);

        e.Graphics.Clear(surface);
        var bounds = RectangleF.Inflate(ClientRectangle, -0.75f, -0.75f);
        using var path = ShortcutAppearance.RoundRectangle(bounds, LogicalToDeviceUnits(6));
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var brush = new SolidBrush(fill);
        e.Graphics.FillPath(brush, path);
        bool focused = Focused && ShowFocusCues;
        if (!_quiet || focused)
        {
            using var outline = new Pen(focused ? SystemColors.Highlight : ShortcutAppearance.Line,
                focused ? LogicalToDeviceUnits(2) : 1);
            e.Graphics.DrawPath(outline, path);
        }

        var format = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
            TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
        if (!ShowKeyboardCues)
            format |= TextFormatFlags.HidePrefix;
        TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, textColor, format);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _hovered = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hovered = false;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        _pressed = e.Button == MouseButtons.Left;
        Invalidate();
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        if (!Capture)
        {
            _pressed = false;
            Invalidate();
        }
    }
}

internal sealed class ShortcutPanel : TableLayoutPanel
{
    private bool _emphasize;

    public ShortcutPanel() => DoubleBuffered = true;

    public void SetEmphasis(bool emphasize)
    {
        if (_emphasize == emphasize)
            return;

        _emphasize = emphasize;
        Invalidate();
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        if (SystemInformation.HighContrast || Parent is null || ClientSize.Width <= 2 || ClientSize.Height <= 2)
        {
            base.OnPaintBackground(e);
            return;
        }

        e.Graphics.Clear(Parent.BackColor);
        float borderWidth = _emphasize ? LogicalToDeviceUnits(2) : 1;
        float inset = borderWidth / 2 + 0.25f;
        var bounds = RectangleF.Inflate(ClientRectangle, -inset, -inset);
        using var outline = ShortcutAppearance.RoundRectangle(bounds, LogicalToDeviceUnits(8));
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var fill = new SolidBrush(BackColor);
        using var border = new Pen(_emphasize ? ShortcutAppearance.ActiveOutline : ShortcutAppearance.Line, borderWidth);
        e.Graphics.FillPath(fill, outline);
        e.Graphics.DrawPath(border, outline);
    }
}

internal sealed class ShortcutTrayMenuRenderer : ToolStripSystemRenderer
{
    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
    {
        if (SystemInformation.HighContrast)
        {
            base.OnRenderMenuItemBackground(e);
            return;
        }

        if (e.Item.Enabled && e.Item.Selected)
        {
            Color highlight = SystemColors.Menu.GetBrightness() >= 0.5f
                ? Color.FromArgb(232, 232, 232)
                : Color.FromArgb(75, 75, 75);
            using var brush = new SolidBrush(highlight);
            e.Graphics.FillRectangle(brush, new Rectangle(Point.Empty, e.Item.Size));
        }
    }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        if (!SystemInformation.HighContrast && e.Item.Enabled && e.Item.Selected)
            e.TextColor = SystemColors.MenuText;

        base.OnRenderItemText(e);
    }
}
