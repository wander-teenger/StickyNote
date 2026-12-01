using System.Drawing.Drawing2D;

namespace ScreeTool;

internal sealed partial class WidgetForm
{
    private readonly WidgetPositionStore _position;
    private readonly Button _positionButton = new();
    private Control? _dragHandle;
    private Point _dragOffset;
    private Point? _dragLocation;

    private void ConfigurePositionControls()
    {
        _positionButton.TabIndex = 3;
        _positionButton.FlatStyle = FlatStyle.Flat;
        _positionButton.FlatAppearance.BorderSize = 1;
        _positionButton.FlatAppearance.MouseOverBackColor = ButtonHover;
        _positionButton.FlatAppearance.MouseDownBackColor = ButtonPressed;
        _positionButton.UseVisualStyleBackColor = false;
        _positionButton.Cursor = Cursors.Hand;
        _positionButton.Click += (_, _) => SavePosition(_position.Current with { Locked = !_position.Current.Locked });
        _positionButton.Paint += DrawPositionButton;
        UpdatePositionButton();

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
        _positionButton.FlatAppearance.BorderColor = locked ? Divider : Accent;
        _tip.SetToolTip(_positionButton, locked ? "解锁后可拖动标题栏" : "锁定当前位置");
        _title.Cursor = _count.Cursor = locked ? Cursors.Default : Cursors.SizeAll;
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
        if (sender == this && e.Y >= Px(50))
            return;

        _dragHandle = (Control)sender!;
        var cursor = Cursor.Position;
        var location = PointToScreen(Point.Empty);
        _dragOffset = new Point(cursor.X - location.X, cursor.Y - location.Y);
        _dragHandle.Capture = true;
    }

    private void MovePositionDrag(object? sender, MouseEventArgs e)
    {
        if (!ReferenceEquals(sender, _dragHandle))
            return;

        var cursor = Cursor.Position;
        _dragLocation = new Point(cursor.X - _dragOffset.X, cursor.Y - _dragOffset.Y);
        KeepInPlace();
    }

    private void FinishPositionDrag()
    {
        if (_dragHandle is not { } grip)
            return;

        bool moved = _dragLocation.HasValue;
        _dragHandle = null;
        _dragLocation = null;
        grip.Capture = false;
        if (!moved || IsDisposed || Disposing || !IsHandleCreated)
            return;

        var location = PointToScreen(Point.Empty);
        if (location != _position.Current.Location)
            SavePosition(_position.Current.WithLocation(location));
        KeepInPlace();
    }

    private void SavePosition(WidgetPosition position)
    {
        try
        {
            _position.Update(position);
            _error.Visible = false;
            UpdatePositionButton();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            ShowSaveError("位置保存失败，请检查数据目录是否可写。");
        }
    }

    internal void KeepInPlace()
    {
        var preferred = _dragLocation ?? _position.Current.Location;
        var screen = _dragLocation.HasValue ? Screen.FromPoint(Cursor.Position)
            : preferred is Point location ? Screen.FromPoint(location) : Screen.PrimaryScreen;
        if (screen is null)
            return;

        var bounds = WidgetPosition.Fit(screen.WorkingArea, new Size(Px(340), Px(368)), Px(20), preferred);
        DesktopLayer.Place(Handle, bounds);
        LayoutPanel();
    }
}
