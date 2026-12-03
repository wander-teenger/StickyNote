using System.Drawing.Drawing2D;

namespace ScreeTool;

internal sealed class TodoList : Control
{
    private const int WheelDelta = 120;

    private static readonly Color ScrollThumbColor = Color.FromArgb(116, 156, 182);
    private readonly StringFormat _textFormat = new() { Trimming = StringTrimming.None };
    private int[] _rowOffsets = [0];
    private int _rowWidth;
    private int _selectedIndex = -1;
    private int _scrollOffset;
    private int _thumbGrabOffset = -1;
    private bool _scrollbarPress;

    public TodoList()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        TabStop = true;
        AccessibleRole = AccessibleRole.List;

    }

    public event DrawItemEventHandler? DrawItem;
    public event EventHandler? ViewportScrolled;

    public IReadOnlyList<TodoItem> Items { get; private set; } = [];

    public int SelectedIndex
    {
        get => _selectedIndex;
        set
        {
            if (_selectedIndex == value)
                return;
            _selectedIndex = value;
            Invalidate();
        }
    }

    public int ScrollOffset
    {
        get => _scrollOffset;
        set
        {
            int offset = Math.Clamp(value, 0, MaxScrollOffset);
            if (_scrollOffset == offset)
                return;

            _scrollOffset = offset;
            Invalidate();
            ViewportScrolled?.Invoke(this, EventArgs.Empty);
        }
    }

    private int MaxScrollOffset => Math.Max(0, _rowOffsets[^1] - ClientSize.Height);

    private Rectangle ScrollTrack => new(_rowWidth, Px(3), ClientSize.Width - _rowWidth,
        Math.Max(0, ClientSize.Height - 2 * Px(3)));

    private Rectangle GetScrollThumb(Rectangle track)
    {
        int height = Math.Min(track.Height, Math.Max(Px(24),
            (int)((long)track.Height * ClientSize.Height / _rowOffsets[^1])));
        int top = track.Top + (int)((long)(track.Height - height) * ScrollOffset / MaxScrollOffset);
        return new Rectangle(track.Left, top, track.Width, height);
    }

    public void SetItems(IReadOnlyList<TodoItem> items)
    {
        Items = items;
        SelectedIndex = -1;
        Reflow();
    }

    public Rectangle GetItemRectangle(int index) => new(0, _rowOffsets[index] - ScrollOffset,
        _rowWidth, _rowOffsets[index + 1] - _rowOffsets[index]);

    public int IndexFromPoint(Point location)
    {
        var viewport = new Rectangle(0, 0, _rowWidth, ClientSize.Height);
        return viewport.Contains(location) ? RowAt(location.Y + ScrollOffset) : -1;
    }

    public void ScrollToItem(int index)
    {
        if (index >= 0 && index < _rowOffsets.Length - 1)
            ScrollOffset = _rowOffsets[index];
    }

    public void DrawRowText(Graphics graphics, string text, Rectangle row, Color color)
    {
        int padding = Px(7);
        var textArea = new Rectangle(row.Left + Px(33), row.Top + padding, TextWidth(row.Width),
            row.Height - 2 * padding);
        if (textArea.Width <= 0 || textArea.Height <= 0)
            return;

        using var brush = new SolidBrush(color);
        graphics.DrawString(text, Font, brush, textArea, _textFormat);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Reflow();
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        Reflow();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        Reflow();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        Reflow();
    }

    private void Reflow()
    {
        if (!IsHandleCreated)
            return;

        _rowWidth = ClientSize.Width;
        using var graphics = CreateGraphics();
        MeasureRows(graphics, _rowWidth);
        if (MaxScrollOffset > 0)
        {
            _rowWidth = Math.Max(0, _rowWidth - Px(14));
            MeasureRows(graphics, _rowWidth);
        }

        ScrollOffset = _scrollOffset;
        Invalidate();
    }

    private void MeasureRows(Graphics graphics, int width)
    {
        _rowOffsets = new int[Items.Count + 1];
        int textWidth = Math.Max(1, TextWidth(width));
        for (int i = 0; i < Items.Count; i++)
        {
            float measured = graphics.MeasureString(Items[i].Text, Font, textWidth, _textFormat).Height;
            int rowHeight = Math.Max(Px(36), (int)Math.Ceiling(measured) + 2 * Px(7));
            _rowOffsets[i + 1] = _rowOffsets[i] + rowHeight;
        }
    }

    private int TextWidth(int rowWidth) => Math.Max(0, rowWidth - Px(71));

    private int Px(int value) => (int)Math.Round(value * DeviceDpi / 96.0);

    private int RowAt(int y)
    {
        if (y < 0 || y >= _rowOffsets[^1])
            return -1;
        int index = Array.BinarySearch(_rowOffsets, y);
        return index >= 0 ? index : ~index - 1;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var track = ScrollTrack;
        if (track.Width > 0 && track.Height > 0 && MaxScrollOffset > 0)
        {
            var thumb = GetScrollThumb(track);
            float width = Math.Min(Px(5), Math.Min(thumb.Width, thumb.Height));
            float x = thumb.Left + thumb.Width / 2f;
            var previousSmoothing = e.Graphics.SmoothingMode;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var pen = new Pen(ScrollThumbColor, width) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            e.Graphics.DrawLine(pen, x, thumb.Top + width / 2, x, thumb.Bottom - width / 2);
            e.Graphics.SmoothingMode = previousSmoothing;
        }

        var clip = Rectangle.Intersect(e.ClipRectangle, new Rectangle(0, 0, _rowWidth, ClientSize.Height));
        int first = RowAt(ScrollOffset + clip.Top);
        if (first < 0 || clip.Width <= 0 || clip.Height <= 0)
            return;

        for (int index = first; index < Items.Count; index++)
        {
            var row = GetItemRectangle(index);
            if (row.Top >= clip.Bottom)
                break;
            var state = index == SelectedIndex ? DrawItemState.Selected : DrawItemState.None;
            if (index == SelectedIndex && Focused)
                state |= DrawItemState.Focus;
            DrawItem?.Invoke(this, new DrawItemEventArgs(e.Graphics, Font, row, index, state));
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
            return;

        var track = ScrollTrack;
        _scrollbarPress = MaxScrollOffset > 0 && e.X >= _rowWidth && e.X < ClientSize.Width;
        if (_scrollbarPress)
        {
            if (!track.Contains(e.Location))
                return;

            Focus();
            var thumb = GetScrollThumb(track);
            if (thumb.Contains(e.Location))
            {
                _thumbGrabOffset = e.Y - thumb.Top;
                Capture = true;
            }
            else
                ScrollOffset += e.Y < thumb.Top ? -ClientSize.Height : ClientSize.Height;
            return;
        }

        int index = IndexFromPoint(e.Location);
        if (index >= 0)
        {
            Focus();
            SelectedIndex = index;
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_thumbGrabOffset < 0 || MaxScrollOffset == 0)
            return;

        var track = ScrollTrack;
        int travel = track.Height - GetScrollThumb(track).Height;
        if (travel > 0)
        {
            int top = Math.Clamp(e.Y - _thumbGrabOffset - track.Top, 0, travel);
            ScrollOffset = (int)(((long)top * MaxScrollOffset + travel / 2) / travel);
        }
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || !_scrollbarPress)
            base.OnMouseClick(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && _thumbGrabOffset >= 0)
            Capture = false;
        base.OnMouseUp(e);
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        if (!Capture)
            _thumbGrabOffset = -1;
        base.OnMouseCaptureChanged(e);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        int lines = SystemInformation.MouseWheelScrollLines;
        int step = lines < 0 ? ClientSize.Height : lines * Px(20);
        ScrollOffset -= e.Delta * step / WheelDelta;
        if (e is HandledMouseEventArgs handled)
            handled.Handled = true;
        base.OnMouseWheel(e);
    }

    protected override bool IsInputKey(Keys keyData) =>
        (keyData & Keys.KeyCode) is Keys.Up or Keys.Down or Keys.Home or Keys.End or
            Keys.PageUp or Keys.PageDown or Keys.Space || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || Items.Count == 0 || e.Modifiers != Keys.None)
            return;

        if (e.KeyCode is Keys.PageUp or Keys.PageDown)
        {
            ScrollOffset += e.KeyCode == Keys.PageUp ? -ClientSize.Height : ClientSize.Height;
            SelectedIndex = RowAt(ScrollOffset);
            e.Handled = true;
            return;
        }

        int index = e.KeyCode switch
        {
            Keys.Up => Math.Max(0, SelectedIndex - 1),
            Keys.Down => Math.Min(Items.Count - 1, SelectedIndex + 1),
            Keys.Home => 0,
            Keys.End => Items.Count - 1,
            _ => -1
        };
        if (index < 0)
            return;

        SelectedIndex = index;
        EnsureItemVisible(index);
        e.Handled = true;
    }

    private void EnsureItemVisible(int index)
    {
        var row = GetItemRectangle(index);
        if (row.Top < 0 || row.Height > ClientSize.Height)
            ScrollToItem(index);
        else if (row.Bottom > ClientSize.Height)
            ScrollOffset += row.Bottom - ClientSize.Height;
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }

    protected override AccessibleObject CreateAccessibilityInstance() => new ListAccessibility(this);

    private sealed class ListAccessibility(TodoList list) : ControlAccessibleObject(list)
    {
        public override int GetChildCount() => list.Items.Count;

        public override AccessibleObject? GetChild(int index) =>
            index >= 0 && index < list.Items.Count ? new RowAccessibility(list, index, this) : null;

        public override AccessibleObject? GetSelected() => GetChild(list.SelectedIndex);
        public override AccessibleObject? GetFocused() => list.Focused ? GetSelected() ?? this : null;
    }

    private sealed class RowAccessibility(TodoList list, int index, AccessibleObject parent) : AccessibleObject
    {
        public override AccessibleRole Role => AccessibleRole.ListItem;
        public override AccessibleObject Parent => parent;
        public override string? Name
        {
            get => index < list.Items.Count ? list.Items[index].Text : null;
            set { }
        }

        public override Rectangle Bounds
        {
            get
            {
                if (index >= list._rowOffsets.Length - 1)
                    return Rectangle.Empty;
                var visible = Rectangle.Intersect(list.GetItemRectangle(index), list.ClientRectangle);
                return visible.Width > 0 && visible.Height > 0
                    ? list.RectangleToScreen(visible) : Rectangle.Empty;
            }
        }

        public override AccessibleStates State
        {
            get
            {
                var state = AccessibleStates.Selectable | AccessibleStates.Focusable;
                if (index == list.SelectedIndex)
                    state |= AccessibleStates.Selected | (list.Focused ? AccessibleStates.Focused : 0);
                if (Bounds.IsEmpty)
                    state |= AccessibleStates.Offscreen;
                return state;
            }
        }

        public override void Select(AccessibleSelection flags)
        {
            if (index >= list._rowOffsets.Length - 1)
                return;
            if ((flags & AccessibleSelection.TakeFocus) != 0)
                list.Focus();
            if ((flags & AccessibleSelection.TakeSelection) != 0)
            {
                list.SelectedIndex = index;
                list.EnsureItemVisible(index);
            }
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _textFormat.Dispose();
        base.Dispose(disposing);
    }
}
