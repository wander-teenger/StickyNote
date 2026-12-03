using System.Drawing.Drawing2D;

namespace ScreeTool;

internal sealed partial class WidgetForm
{
    private readonly WidgetPositionStore _position;
    private readonly Button _positionButton = new();
    private Control? _dragHandle;
    private Point _dragStart;
    private Rectangle _dragOrigin;
    private Point? _dragLocation;
    private ResizeEdges _resizeEdges;
    private Rectangle _resizeWorkArea;
    private Rectangle? _resizeBounds;

    private void ConfigurePositionControls()
    {
        _positionButton.TabIndex = 4;
        _positionButton.FlatStyle = FlatStyle.Flat;
        _positionButton.FlatAppearance.BorderSize = 1;
        _positionButton.FlatAppearance.MouseOverBackColor = ButtonHover;
        _positionButton.FlatAppearance.MouseDownBackColor = ButtonPressed;
        _positionButton.UseVisualStyleBackColor = false;
        _positionButton.Cursor = Cursors.Hand;
        _positionButton.Click += (_, _) =>
        {
            FinishPositionDrag();
            SaveLayout(_position.Current with { Locked = !_position.Current.Locked });
        };
        _positionButton.Paint += DrawPositionButton;
        MouseLeave += (_, _) =>
        {
            if (_dragHandle is null)
                Cursor = Cursors.Default;
        };

        foreach (Control grip in new Control[] { this, _title, _count })
        {
            grip.MouseDown += BeginPositionDrag;
            grip.MouseMove += MovePositionDrag;
            grip.MouseUp += (_, e) =>
            {
                if (e.Button == MouseButtons.Left)
                    FinishPositionDrag();
            };
            grip.MouseCaptureChanged += (_, _) =>
            {
                if (ReferenceEquals(_dragHandle, grip) && !grip.Capture)
                    FinishPositionDrag();
            };
        }
    }

    private void UpdatePositionButton()
    {
        bool locked = _position.Current.Locked;
        _positionButton.AccessibleName = locked ? "位置已锁定，解锁位置" : "位置已解锁，锁定位置";
        _positionButton.BackColor = locked ? Surface : ButtonFill;
        _positionButton.FlatAppearance.BorderColor = locked ? Divider : Muted;
        _tip.SetToolTip(_positionButton, locked ? "解锁后可拖动标题栏和边缘" : "锁定尺寸和位置");
        _title.Cursor = _count.Cursor = locked ? Cursors.Default : Cursors.SizeAll;
        if (locked)
            Cursor = Cursors.Default;
        _positionButton.Invalidate();
    }

    private void DrawPositionButton(object? sender, PaintEventArgs e)
    {
        bool locked = _position.Current.Locked;
        float scale = DeviceDpi / 96f;
        var graphics = e.Graphics;
        var state = graphics.Save();
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.TranslateTransform((_positionButton.Width - 16 * scale) / 2,
            (_positionButton.Height - 16 * scale) / 2);
        graphics.ScaleTransform(scale, scale);

        using var pen = new Pen(locked ? Muted : Ink, 1.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        float shackle = locked ? 4 : 5;
        graphics.DrawArc(pen, shackle, 1, 8, 8, 180, 180);
        graphics.DrawLine(pen, shackle, 5f, shackle, 8f);
        graphics.DrawLine(pen, shackle + 8, 5f, shackle + 8, locked ? 8f : 5.6f);
        graphics.DrawRectangle(pen, 2.5f, 8f, 11f, 7f);
        graphics.DrawLine(pen, 8f, 10.6f, 8f, 12.4f);
        graphics.Restore(state);
    }

    private void BeginPositionDrag(object? sender, MouseEventArgs e)
    {
        if (_position.Current.Locked || _dragHandle is not null || e.Button != MouseButtons.Left)
            return;
        var edges = sender == this ? GetResizeEdges(e.Location) : ResizeEdges.None;
        if (sender == this && edges == ResizeEdges.None && e.Y >= Px(50))
            return;

        _dragHandle = (Control)sender!;
        _dragStart = _dragHandle.PointToScreen(e.Location);
        _dragOrigin = Bounds;
        _resizeEdges = edges;
        if (edges != ResizeEdges.None)
            _resizeWorkArea = Screen.FromRectangle(_dragOrigin).WorkingArea;
        _dragHandle.Capture = true;
    }

    private void MovePositionDrag(object? sender, MouseEventArgs e)
    {
        if (_dragHandle is not { } grip)
        {
            if (sender == this)
                Cursor = ResizeCursor(_position.Current.Locked ? ResizeEdges.None : GetResizeEdges(e.Location));
            return;
        }

        if (!ReferenceEquals(sender, grip) || _position.Current.Locked)
            return;

        var cursor = grip.PointToScreen(e.Location);
        var delta = new Size(cursor.X - _dragStart.X, cursor.Y - _dragStart.Y);
        if (_resizeEdges == ResizeEdges.None)
            _dragLocation = _dragOrigin.Location + delta;
        else
            _resizeBounds = WidgetPosition.Resize(_dragOrigin, delta, _resizeWorkArea, new Size(Px(290), Px(230)), _resizeEdges);
        KeepInPlace();
    }

    private void FinishPositionDrag()
    {
        if (_dragHandle is not { } grip)
            return;

        bool resized = _resizeBounds.HasValue;
        bool dragged = resized || _dragLocation.HasValue;
        _dragHandle = null;
        _dragLocation = null;
        _resizeBounds = null;
        grip.Capture = false;
        if (!dragged || IsDisposed || Disposing || !IsHandleCreated)
            return;

        var bounds = Bounds;
        if (bounds != _dragOrigin)
        {
            var position = _position.Current.WithLocation(bounds.Location);
            if (resized)
            {
                position = position with
                {
                    Width = bounds.Width == _dragOrigin.Width ? position.Width : bounds.Width * 96.0 / DeviceDpi,
                    Height = bounds.Height == _dragOrigin.Height ? position.Height : bounds.Height * 96.0 / DeviceDpi
                };
                SaveLayout(position, "尺寸保存失败，请检查数据目录是否可写。");
            }
            else
                SaveLayout(position);
        }

        KeepInPlace();
        Cursor = ResizeCursor(GetResizeEdges(PointToClient(Cursor.Position)));
    }

    private ResizeEdges GetResizeEdges(Point point)
    {
        if (!ClientRectangle.Contains(point))
            return ResizeEdges.None;

        int hit = Px(8);
        ResizeEdges horizontal = point.X < hit ? ResizeEdges.Left
            : point.X >= ClientSize.Width - hit ? ResizeEdges.Right : ResizeEdges.None;
        ResizeEdges vertical = point.Y < hit ? ResizeEdges.Top
            : point.Y >= ClientSize.Height - hit ? ResizeEdges.Bottom : ResizeEdges.None;
        return horizontal | vertical;
    }

    private static Cursor ResizeCursor(ResizeEdges edges) => edges switch
    {
        ResizeEdges.Left | ResizeEdges.Top or ResizeEdges.Right | ResizeEdges.Bottom => Cursors.SizeNWSE,
        ResizeEdges.Left | ResizeEdges.Bottom or ResizeEdges.Right | ResizeEdges.Top => Cursors.SizeNESW,
        ResizeEdges.Left or ResizeEdges.Right => Cursors.SizeWE,
        ResizeEdges.Top or ResizeEdges.Bottom => Cursors.SizeNS,
        _ => Cursors.Default
    };

    private void DrawResizeGrip(Graphics graphics)
    {
        if (_position.Current.Locked)
            return;

        using var pen = new Pen(Muted);
        int right = ClientSize.Width - Px(3);
        int bottom = ClientSize.Height - Px(3);
        graphics.DrawLine(pen, right - Px(5), bottom, right, bottom - Px(5));
        graphics.DrawLine(pen, right - Px(2), bottom, right, bottom - Px(2));
    }

    private void SaveLayout(WidgetPosition position, string failureMessage = "位置保存失败，请检查数据目录是否可写。")
    {
        try
        {
            _position.Update(position);
            _error.Visible = false;
            ApplyPalette();
            LayoutPanel();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            ShowSaveError(failureMessage);
        }
    }

    internal void KeepInPlace()
    {
        Rectangle bounds;
        if (_resizeBounds is Rectangle preview)
            bounds = preview;
        else
        {
            var preferred = _dragLocation ?? _position.Current.Location;
            var screen = _dragLocation.HasValue ? Screen.FromPoint(Cursor.Position)
                : preferred is Point location ? Screen.FromPoint(location) : Screen.PrimaryScreen;
            if (screen is null)
                return;

            var area = screen.WorkingArea;
            var size = new Size(
                PanelExtent(_position.Current.Width ?? 340, 290, area.Width),
                PanelExtent(_position.Current.Height ?? 368, 230, area.Height));
            bounds = WidgetPosition.Fit(area, size, Px(20), preferred);
        }

        DesktopLayer.Place(Handle, bounds);
        LayoutPanel();
    }

    private int PanelExtent(double logicalSize, int logicalMinimum, int available)
    {
        int minimum = Px(logicalMinimum);
        return (int)Math.Clamp(Math.Round(logicalSize * (DeviceDpi / 96.0)), minimum, Math.Max(minimum, available));
    }
}
