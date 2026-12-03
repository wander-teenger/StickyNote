using System.Drawing;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ScreeTool;

[Flags]
internal enum ResizeEdges
{
    None = 0,
    Left = 1,
    Top = 2,
    Right = 4,
    Bottom = 8
}

internal sealed record WidgetPosition(bool Locked = true, int? X = null, int? Y = null)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? TextColorArgb { get; init; }

    // Dimensions are saved at 96 DPI so they scale when moved to another display.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Width { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Height { get; init; }

    [JsonIgnore]
    public Point? Location => X is int x && Y is int y ? new Point(x, y) : null;

    public WidgetPosition WithLocation(Point location) => this with { X = location.X, Y = location.Y };

    public static Rectangle Resize(Rectangle start, Size delta, Rectangle workArea, Size minimum, ResizeEdges edges)
    {
        int minWidth = Math.Min(minimum.Width, start.Width);
        int minHeight = Math.Min(minimum.Height, start.Height);
        int left = (edges & ResizeEdges.Left) != 0
            ? Math.Clamp(start.Left + delta.Width, workArea.Left, start.Right - minWidth) : start.Left;
        int top = (edges & ResizeEdges.Top) != 0
            ? Math.Clamp(start.Top + delta.Height, workArea.Top, start.Bottom - minHeight) : start.Top;
        int right = (edges & ResizeEdges.Right) != 0
            ? Math.Clamp(start.Right + delta.Width, start.Left + minWidth, workArea.Right) : start.Right;
        int bottom = (edges & ResizeEdges.Bottom) != 0
            ? Math.Clamp(start.Bottom + delta.Height, start.Top + minHeight, workArea.Bottom) : start.Bottom;
        return Rectangle.FromLTRB(left, top, right, bottom);
    }

    public static Rectangle Fit(Rectangle workArea, Size size, int margin, Point? preferred)
    {
        if (workArea.Width <= 0 || workArea.Height <= 0)
            return new Rectangle(workArea.Location, size);

        int width = Math.Min(size.Width, workArea.Width);
        int height = Math.Min(size.Height, workArea.Height);
        var anchor = preferred ?? new Point(workArea.Right - width - margin, workArea.Top + margin);
        int x = Math.Clamp(anchor.X, workArea.Left, workArea.Right - width);
        int y = Math.Clamp(anchor.Y, workArea.Top, workArea.Bottom - height);
        return new Rectangle(x, y, width, height);
    }
}

internal sealed class WidgetPositionStore
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };
    private readonly string _path;

    public WidgetPosition Current { get; private set; }

    public WidgetPositionStore(string path)
    {
        _path = path;
        try
        {
            using var stream = File.OpenRead(path);
            var position = JsonSerializer.Deserialize<WidgetPosition>(stream, Options);
            Current = position ?? new WidgetPosition();
            if (position is not null)
                LocalJsonFile.ClearAbandonedWrites(path);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            Current = new WidgetPosition();
        }
    }

    public void Update(WidgetPosition position)
    {
        LocalJsonFile.Save(_path, position, Options);
        Current = position;
    }
}
