using System.Drawing.Drawing2D;

namespace ScreeTool;

internal sealed partial class WidgetForm : Form
{
    private static readonly Color Surface = Color.FromArgb(36, 41, 46);
    private static readonly Color InputOutline = Color.FromArgb(93, 126, 152);
    private static readonly Color Ink = Color.FromArgb(66, 167, 238);
    private static readonly Color Muted = Color.FromArgb(82, 154, 204);
    private static readonly Color Accent = Color.FromArgb(143, 182, 170);
    private static readonly Color ButtonFill = Color.FromArgb(31, 47, 54);
    private static readonly Color ButtonHover = Color.FromArgb(40, 54, 63);
    private static readonly Color ButtonPressed = Color.FromArgb(28, 42, 49);
    private static readonly Color Border = Color.FromArgb(82, 97, 95);
    private static readonly Color Divider = Color.FromArgb(56, 68, 74);
    private static readonly Color Selection = Color.FromArgb(37, 50, 59);
    private static readonly Color CompletedSelection = Color.FromArgb(36, 42, 47);
    private static readonly Color CompletedInk = Color.FromArgb(84, 155, 196);
    private static readonly Color DeleteHover = Color.FromArgb(76, 46, 52);
    private static readonly Color ErrorText = Color.FromArgb(234, 167, 160);

    private readonly TodoStore _store;
    private readonly Label _title = new();
    private readonly Label _count = new();
    private readonly TextBox _input = new();
    private readonly Label _inputHint = new();
    private readonly Button _add = new();
    private readonly ListBox _list = new();
    private readonly Label _empty = new();
    private readonly Label _error = new();
    private readonly ToolTip _tip = new();
    private readonly ContextMenuStrip _menu = new();
    private readonly Font _heading = new("Microsoft YaHei UI", 17, FontStyle.Bold);
    private readonly Font _body = new("Microsoft YaHei UI", 11, FontStyle.Bold);
    private readonly Font _small = new("Microsoft YaHei UI", 10);
    private int _hoverItem = -1;
    private bool _hoverDelete;
    private bool _spaceDown;

    public WidgetForm(TodoStore store, WidgetPositionStore position)
    {
        _store = store;
        _position = position;
        Text = "桌面待办 · ScreeTool";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Surface;
        ForeColor = Ink;
        Font = _body;
        DoubleBuffered = true;
        AccessibleName = "桌面待办";

        _title.Text = "桌面待办";
        _title.Font = _heading;
        _title.TextAlign = ContentAlignment.MiddleLeft;
        _count.Font = _small;
        _count.ForeColor = Muted;
        _count.TextAlign = ContentAlignment.MiddleRight;

        _input.AccessibleName = "待办事项";
        _input.MaxLength = 200;
        _input.BorderStyle = BorderStyle.None;
        _input.BackColor = Surface;
        _input.ForeColor = Ink;
        _input.TabIndex = 0;
        _input.TextChanged += (_, _) => UpdateInputHint();
        _input.GotFocus += (_, _) => UpdateInputHint();
        _input.LostFocus += (_, _) => UpdateInputHint();
        _input.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter)
                return;
            e.SuppressKeyPress = true;
            AddItem();
        };
        _inputHint.Text = "输入待办事项";
        _inputHint.Font = _small;
        _inputHint.BackColor = Surface;
        _inputHint.ForeColor = Muted;
        _inputHint.TextAlign = ContentAlignment.MiddleLeft;
        _inputHint.Cursor = Cursors.IBeam;
        _inputHint.MouseDown += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
                _input.Focus();
        };

        _add.Text = "添加";
        _add.AccessibleName = "添加待办";
        _add.TabIndex = 1;
        _add.FlatStyle = FlatStyle.Flat;
        _add.FlatAppearance.BorderSize = 0;
        _add.FlatAppearance.MouseOverBackColor = ButtonHover;
        _add.FlatAppearance.MouseDownBackColor = ButtonPressed;
        _add.UseVisualStyleBackColor = false;
        _add.BackColor = ButtonFill;
        _add.ForeColor = Ink;
        _add.Cursor = Cursors.Hand;
        _add.Click += (_, _) => AddItem();

        _list.AccessibleName = "待办列表。按空格切换所选事项的完成状态。";
        _list.TabIndex = 2;
        _list.DisplayMember = nameof(TodoItem.Text);
        _list.BorderStyle = BorderStyle.None;
        _list.DrawMode = DrawMode.OwnerDrawFixed;
        _list.IntegralHeight = false;
        _list.BackColor = Surface;
        _list.DrawItem += DrawTodo;
        _list.MouseClick += ClickTodo;
        _list.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Space)
                return;
            e.SuppressKeyPress = true;
            if (_spaceDown)
                return;
            _spaceDown = true;
            if (_list.SelectedIndex >= 0)
                UpdateItem(_list.SelectedIndex, _store.ToggleCompleted);
        };
        _list.KeyUp += (_, e) =>
        {
            if (e.KeyCode == Keys.Space)
                _spaceDown = false;
        };
        _list.LostFocus += (_, _) => _spaceDown = false;
        _list.MouseMove += (_, e) =>
        {
            int index = HitItem(e.Location);
            bool overDelete = index >= 0 && DeleteBounds(_list.GetItemRectangle(index)).Contains(e.Location);
            UpdateItemHover(index, overDelete);
        };
        _list.MouseLeave += (_, _) => UpdateItemHover(-1, false);

        _empty.Text = "暂无待办";
        _empty.ForeColor = Muted;
        _empty.Font = _small;
        _empty.TextAlign = ContentAlignment.MiddleCenter;
        _error.ForeColor = ErrorText;
        _error.Font = _small;
        _error.TextAlign = ContentAlignment.MiddleLeft;
        _error.Visible = false;

        _menu.Items.Add("退出桌面待办", null, (_, _) => Close());
        ContextMenuStrip = _menu;
        foreach (Control control in new Control[] { _title, _count, _list, _empty, _error })
            control.ContextMenuStrip = _menu;

        ConfigurePositionControls();
        Controls.AddRange([_title, _count, _positionButton, _input, _inputHint, _add, _list, _empty, _error]);
        _inputHint.BringToFront();
        RefreshItems();
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var parameters = base.CreateParams;
            parameters.ExStyle = (parameters.ExStyle & ~0x00040000) | 0x0080; // Tool window, without a taskbar button.
            return parameters;
        }
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        KeepInPlace();
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        BeginInvoke(KeepInPlace);
    }

    private int Px(int value) => (int)Math.Round(value * DeviceDpi / 96.0);

    private void LayoutPanel()
    {
        int padding = Px(16);
        int innerWidth = Math.Max(0, ClientSize.Width - 2 * padding);
        int buttonWidth = Px(62);
        int inputWidth = Math.Max(0, innerWidth - buttonWidth - Px(8));
        int positionButtonLeft = ClientSize.Width - padding - Px(32);
        _title.SetBounds(padding, Px(14), Math.Max(0, innerWidth - Px(122)), Px(32));
        _count.SetBounds(positionButtonLeft - Px(90), Px(14), Px(82), Px(32));
        _positionButton.SetBounds(positionButtonLeft, Px(14), Px(32), Px(32));
        _add.SetBounds(ClientSize.Width - padding - buttonWidth, Px(58), buttonWidth, Px(34));
        _input.SetBounds(padding + Px(10), Px(58) + (Px(34) - _input.PreferredHeight) / 2,
            Math.Max(0, inputWidth - Px(20)), _input.PreferredHeight);
        _inputHint.Bounds = _input.Bounds;
        if (_list.ItemHeight != Px(36))
            _list.ItemHeight = Px(36);
        _list.SetBounds(padding, Px(106), innerWidth, Math.Max(0, ClientSize.Height - Px(_error.Visible ? 138 : 121)));
        _empty.Bounds = _list.Bounds;
        _error.SetBounds(padding, ClientSize.Height - Px(30), innerWidth, Px(20));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var panelBorder = new Pen(Border);
        e.Graphics.DrawRectangle(panelBorder, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
        DrawInputOutline(e.Graphics);
    }

    private void DrawInputOutline(Graphics graphics)
    {
        Rectangle frame = InputFrame;
        int diameter = Math.Max(1, Math.Min(Px(12), Math.Min(frame.Width, frame.Height)));
        using var outline = new GraphicsPath();
        outline.AddArc(frame.Left, frame.Top, diameter, diameter, 180, 90);
        outline.AddArc(frame.Right - diameter, frame.Top, diameter, diameter, 270, 90);
        outline.AddArc(frame.Right - diameter, frame.Bottom - diameter, diameter, diameter, 0, 90);
        outline.AddArc(frame.Left, frame.Bottom - diameter, diameter, diameter, 90, 90);
        outline.CloseFigure();

        using var pen = new Pen(_input.Focused ? Ink : InputOutline, Math.Max(1f, DeviceDpi / 96f));
        var state = graphics.Save();
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.DrawPath(pen, outline);
        graphics.Restore(state);
    }

    private Rectangle InputFrame => new(Px(16), Px(58), _input.Width + Px(20), Px(34));

    private void UpdateInputHint()
    {
        _inputHint.Visible = _input.TextLength == 0 && !_input.Focused;
        Invalidate(Rectangle.Inflate(InputFrame, Px(2), Px(2)));
    }

    private void DrawTodo(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0)
            return;

        var item = (TodoItem)_list.Items[e.Index];
        bool selected = (e.State & DrawItemState.Selected) != 0;
        Color rowFill = selected ? (item.Completed ? CompletedSelection : Selection) : Surface;
        Color textColor = item.Completed ? CompletedInk : Ink;
        using var background = new SolidBrush(rowFill);
        using var line = new Pen(Divider);
        using var check = new Pen(item.Completed ? CompletedInk : Accent, Px(1));
        e.Graphics.FillRectangle(background, e.Bounds);
        DrawCheckbox(e.Graphics, e.Bounds, check, item.Completed);
        e.Graphics.DrawLine(line, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
        TextRenderer.DrawText(e.Graphics, item.Text, _body, TextBounds(e.Bounds), textColor,
            TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter |
            TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        DrawDelete(e.Graphics, DeleteBounds(e.Bounds), e.Index == _hoverItem && _hoverDelete);
        if ((e.State & DrawItemState.Focus) != 0)
            e.Graphics.DrawRectangle(check, Rectangle.Inflate(e.Bounds, -1, -1));
    }

    private void DrawCheckbox(Graphics graphics, Rectangle row, Pen outline, bool completed)
    {
        int left = row.Left + Px(7);
        int top = row.Top + Px(9);
        graphics.DrawRectangle(outline, left, top, Px(17), Px(17));
        if (!completed)
            return;

        using var tick = new Pen(CompletedInk, Px(2));
        graphics.DrawLines(tick, new Point[]
        {
            new(left + Px(4), top + Px(9)),
            new(left + Px(7), top + Px(12)),
            new(left + Px(13), top + Px(5))
        });
    }

    private void DrawDelete(Graphics graphics, Rectangle bounds, bool hovered)
    {
        if (hovered)
        {
            using var fill = new SolidBrush(DeleteHover);
            graphics.FillRectangle(fill, Rectangle.Inflate(bounds, -Px(4), -Px(5)));
        }

        TextRenderer.DrawText(graphics, "×", _body, bounds, hovered ? Ink : Muted,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }

    private Rectangle DeleteBounds(Rectangle row) => new(row.Right - Px(34), row.Top, Px(34), row.Height);

    private Rectangle TextBounds(Rectangle row) =>
        new(row.Left + Px(33), row.Top, Math.Max(0, row.Width - Px(71)), row.Height);

    private int HitItem(Point location)
    {
        int index = _list.IndexFromPoint(location);
        return index >= 0 && _list.GetItemRectangle(index).Contains(location) ? index : -1;
    }

    private void ClickTodo(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left)
            return;

        int index = HitItem(e.Location);
        if (index < 0)
            return;

        var row = _list.GetItemRectangle(index);
        if (DeleteBounds(row).Contains(e.Location))
            UpdateItem(index, _store.Delete);
        else if (e.X < row.Left + Px(31))
            UpdateItem(index, _store.ToggleCompleted);
    }

    private void UpdateItemHover(int index, bool overDelete)
    {
        if (index == _hoverItem && overDelete == _hoverDelete)
            return;

        _hoverItem = index;
        _hoverDelete = overDelete;
        string text = index >= 0 ? ((TodoItem)_list.Items[index]).Text : "";
        bool truncated = index >= 0 &&
            TextRenderer.MeasureText(text, _body).Width > TextBounds(_list.GetItemRectangle(index)).Width;
        _tip.SetToolTip(_list, overDelete ? "删除待办" : truncated ? text : "");
        _list.Cursor = overDelete ? Cursors.Hand : Cursors.Default;
        _list.Invalidate();
    }

    private void AddItem()
    {
        try
        {
            if (!_store.Add(_input.Text))
                return;
            _input.Clear();
            RefreshItems();
            _list.TopIndex = Math.Max(0, _store.Items.Count - 1);
            _input.Focus();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            ShowSaveError();
        }
    }

    private void UpdateItem(int index, Func<Guid, bool> change)
    {
        try
        {
            if (!change(((TodoItem)_list.Items[index]).Id))
                return;
            int top = _list.TopIndex;
            RefreshItems();
            if (_list.Items.Count > 0)
            {
                _list.SelectedIndex = Math.Min(index, _list.Items.Count - 1);
                _list.TopIndex = Math.Min(top, _list.Items.Count - 1);
            }
            else
            {
                _input.Focus();
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            ShowSaveError();
        }
    }

    private void RefreshItems()
    {
        UpdateItemHover(-1, false);
        _list.BeginUpdate();
        _list.Items.Clear();
        foreach (var item in _store.Items)
            _list.Items.Add(item);
        _list.EndUpdate();
        int pending = _store.Items.Count(item => !item.Completed);
        _count.Text = $"{pending} 项未完成";
        _empty.Visible = _store.Items.Count == 0;
        _list.Visible = _store.Items.Count > 0;
        _error.Visible = false;
        LayoutPanel();
    }

    private void ShowSaveError(string message = "保存失败，请检查数据文件是否可写。")
    {
        _error.Text = message;
        _error.Visible = true;
        LayoutPanel();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _tip.Dispose();
            _menu.Dispose();
            _heading.Dispose();
            _body.Dispose();
            _small.Dispose();
        }
    }
}

