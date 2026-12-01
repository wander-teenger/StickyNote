using System.Runtime.InteropServices;

namespace ScreeTool;

internal static class DesktopLayer
{
    private const int Style = -16;
    private const int ExStyle = -20;
    private const int Layered = 0x00080000;
    private const int NoRedirectionBitmap = 0x00200000;
    private const uint LayeredAlpha = 0x00000002;
    private const int Child = 0x40000000;
    private const int Popup = unchecked((int)0x80000000);
    private const uint NoActivate = 0x0010;
    private const uint NoZOrder = 0x0004;
    private const uint FrameChanged = 0x0020;

    public static void Place(nint widget, Rectangle screenBounds)
    {
        nint parent = (GetWindowLong(widget, Style) & Child) != 0 ? GetParent(widget) : 0;
        if (parent == 0)
        {
            nint desktop = FindHost();
            if (desktop != 0)
            {
                int style = GetWindowLong(widget, Style);
                SetWindowLong(widget, Style, (style & ~Popup) | Child);
                SetParent(widget, desktop);
                parent = GetParent(widget);
                if (parent == 0)
                    SetWindowLong(widget, Style, style);
                else
                {
                    // Windows 11 can host the desktop without a GDI redirection surface.
                    // Give the panel its own surface so the compositor can display it.
                    if ((GetWindowLong(parent, ExStyle) & NoRedirectionBitmap) != 0)
                    {
                        SetWindowLong(widget, ExStyle, GetWindowLong(widget, ExStyle) | Layered);
                        SetLayeredWindowAttributes(widget, 0, byte.MaxValue, LayeredAlpha);
                    }
                    Move(widget, parent, screenBounds, NoActivate | FrameChanged);
                }
            }
        }

        bool raise = parent != 0 && GetTopWindow(parent) != widget;
        GetWindowRect(widget, out Rect current);
        if (raise || current.Left != screenBounds.Left || current.Top != screenBounds.Top ||
            current.Right != screenBounds.Right || current.Bottom != screenBounds.Bottom)
        {
            Move(widget, parent, screenBounds, NoActivate | (raise ? 0 : NoZOrder));
        }
    }

    private static nint FindHost()
    {
        // DefView lives under Progman on some builds and under a WorkerW on others.
        nint shell = GetShellWindow();
        if (shell == 0)
            return 0;
        nint view = FindWindowEx(shell, 0, "SHELLDLL_DefView", null);
        if (view != 0)
            return view;

        nint worker = 0;
        while ((worker = FindWindowEx(0, worker, "WorkerW", null)) != 0)
        {
            view = FindWindowEx(worker, 0, "SHELLDLL_DefView", null);
            if (view != 0)
                return view;
        }
        return 0;
    }

    private static void Move(nint widget, nint parent, Rectangle bounds, uint flags)
    {
        var location = new Point(bounds.X, bounds.Y);
        if (parent != 0)
            ScreenToClient(parent, ref location);
        SetWindowPos(widget, 0, location.X, location.Y, bounds.Width, bounds.Height, flags);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left, Top, Right, Bottom;
    }

    [DllImport("user32.dll")]
    private static extern nint GetShellWindow();

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern nint FindWindowEx(nint parent, nint after, string className, string? title);

    [DllImport("user32.dll")]
    private static extern nint GetParent(nint window);

    [DllImport("user32.dll")]
    private static extern nint GetTopWindow(nint window);

    [DllImport("user32.dll")]
    private static extern nint SetParent(nint window, nint parent);

    [DllImport("user32.dll")]
    private static extern bool SetLayeredWindowAttributes(nint window, uint colorKey, byte alpha, uint flags);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(nint window, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
    private static extern int SetWindowLong(nint window, int index, int value);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(nint window, out Rect rect);

    [DllImport("user32.dll")]
    private static extern bool ScreenToClient(nint window, ref Point point);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);
}

