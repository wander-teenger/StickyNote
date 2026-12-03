using System.Drawing.Drawing2D;

namespace ScreeTool;

internal sealed partial class WidgetForm
{
    private static readonly Color DefaultInk = Color.FromArgb(66, 167, 238);
    private static readonly (string Name, Color Color)[] PaletteColors =
    [
        ("默认蓝", DefaultInk),
        ("浅蓝", Color.FromArgb(140, 208, 255)),
        ("薄荷绿", Color.FromArgb(146, 227, 186)),
        ("暖黄", Color.FromArgb(250, 219, 144)),
        ("珊瑚粉", Color.FromArgb(255, 168, 174)),
        ("浅紫", Color.FromArgb(207, 180, 255)),
        ("月白", Color.FromArgb(235, 240, 245))
    ];

    private readonly Button _paletteButton = new();
    private readonly ContextMenuStrip _paletteMenu = new();
    private Color Ink { get; set; } = DefaultInk;
    private Color Muted { get; set; }
    private Color CompletedInk { get; set; }
    private Color DeleteDisabled { get; set; }

    private void ConfigurePalette()
    {
        _paletteButton.TabIndex = 3;
        _paletteButton.AccessibleName = "选择文字颜色";
        _paletteButton.FlatStyle = FlatStyle.Flat;
        _paletteButton.FlatAppearance.BorderSize = 0;
        _paletteButton.FlatAppearance.MouseOverBackColor = ButtonHover;
        _paletteButton.FlatAppearance.MouseDownBackColor = ButtonPressed;
        _paletteButton.UseVisualStyleBackColor = false;
        _paletteButton.BackColor = Surface;
        _paletteButton.Cursor = Cursors.Hand;
        _paletteButton.Paint += DrawPaletteButton;
        _paletteButton.Click += (_, _) => _paletteMenu.Show(_paletteButton, new Point(0, _paletteButton.Height));
        _tip.SetToolTip(_paletteButton, "选择文字颜色");

        var renderer = new ToolStripProfessionalRenderer(new PaletteMenuColors()) { RoundedEdges = false };
        _menu.Renderer = _paletteMenu.Renderer = renderer;
        _menu.BackColor = _paletteMenu.BackColor = Surface;
        _paletteMenu.ShowCheckMargin = true;
        _paletteMenu.ShowImageMargin = true;
        foreach (var (name, color) in PaletteColors)
        {
            var swatch = new Bitmap(16, 16);
            using (var graphics = Graphics.FromImage(swatch))
            using (var brush = new SolidBrush(color))
                graphics.FillRectangle(brush, 2, 2, 12, 12);

            var item = new ToolStripMenuItem(name, swatch) { Tag = color };
            item.Click += (_, _) => SelectColor(color);
            _paletteMenu.Items.Add(item);
        }

        _tip.OwnerDraw = true;
        _tip.Draw += (_, e) =>
        {
            e.DrawBackground();
            e.DrawBorder();
            e.DrawText();
        };

        ApplyPalette();
    }

    private void SelectColor(Color color)
    {
        if (Ink.ToArgb() == color.ToArgb())
            return;

        SaveLayout(_position.Current with { TextColorArgb = color.ToArgb() },
            "颜色保存失败，请检查数据目录是否可写。");
    }

    private void ApplyPalette()
    {
        Ink = _position.Current.TextColorArgb is int argb && (uint)argb >> 24 == byte.MaxValue
            ? Color.FromArgb(argb) : DefaultInk;
        Muted = Shade(Ink, 82);
        CompletedInk = Shade(Ink, 72);
        DeleteDisabled = Shade(Ink, 56);

        ForeColor = _title.ForeColor = _count.ForeColor = _input.ForeColor = _inputHint.ForeColor =
            _add.ForeColor = _empty.ForeColor = _error.ForeColor = _paletteButton.ForeColor = Ink;
        _menu.ForeColor = _paletteMenu.ForeColor = _tip.ForeColor = Ink;
        _tip.BackColor = Surface;

        foreach (ToolStripMenuItem swatch in _paletteMenu.Items)
            swatch.Checked = swatch.Tag is Color color && color.ToArgb() == Ink.ToArgb();

        UpdatePositionButton();
        _paletteButton.Invalidate();
        _list.Invalidate();
        Invalidate();
    }

    private static Color Shade(Color color, int intensity) => Color.FromArgb(
        (color.R * intensity + Surface.R * (100 - intensity)) / 100,
        (color.G * intensity + Surface.G * (100 - intensity)) / 100,
        (color.B * intensity + Surface.B * (100 - intensity)) / 100);

    private void DrawPaletteButton(object? sender, PaintEventArgs e)
    {
        var graphics = e.Graphics;
        var state = graphics.Save();
        float scale = DeviceDpi / 96f;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.TranslateTransform((_paletteButton.Width - 16 * scale) / 2,
            (_paletteButton.Height - 16 * scale) / 2);
        graphics.ScaleTransform(scale, scale);
        using var outline = new GraphicsPath();
        outline.AddBezier(8, 1, 3.8f, 1, 1, 4, 1, 8.2f);
        outline.AddBezier(1, 8.2f, 1, 12.4f, 4.1f, 15, 8.1f, 15);
        outline.AddBezier(8.1f, 15, 11, 15, 12.1f, 12.5f, 10.6f, 11);
        outline.AddBezier(10.6f, 11, 9.1f, 9.3f, 10.4f, 8.5f, 12.4f, 8.6f);
        outline.AddBezier(12.4f, 8.6f, 17.4f, 8.9f, 15, 1, 8, 1);
        outline.CloseFigure();

        using var pen = new Pen(Ink, 1.35f);
        using var brush = new SolidBrush(Ink);
        graphics.DrawPath(pen, outline);
        graphics.FillEllipse(brush, 4f, 4.5f, 2.1f, 2.1f);
        graphics.FillEllipse(brush, 7.8f, 3.5f, 2.1f, 2.1f);
        graphics.FillEllipse(brush, 3.7f, 8.4f, 2.1f, 2.1f);
        graphics.Restore(state);
    }

    private sealed class PaletteMenuColors : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground => Surface;
        public override Color MenuBorder => Border;
        public override Color MenuItemBorder => Divider;
        public override Color MenuItemSelected => ButtonHover;
        public override Color ImageMarginGradientBegin => Surface;
        public override Color ImageMarginGradientMiddle => Surface;
        public override Color ImageMarginGradientEnd => Surface;
    }
}
