using System.Runtime.InteropServices;

namespace ScreeTool;

internal static class DesktopLayer
{
    private const uint NoActivate = 0x0010;
    private const uint NoZOrder = 0x0004;
    private const uint PreviousWindow = 3;
    private const int ShowWithoutActivating = 4;

    public static void Place(nint widget, Rectangle bounds)
    {
        if (IsIconic(widget))
            ShowWindow(widget, ShowWithoutActivating);

        // Keep the panel just above the desktop and out of Explorer's input queue.
        nint desktop = FindDesktopAnchor();
        nint previous = desktop != 0 ? GetWindow(desktop, PreviousWindow) : widget;
        bool ordered = previous == widget;

        if (ordered && GetWindowRect(widget, out Rect old) && old.Left == bounds.Left &&
            old.Top == bounds.Top && old.Right == bounds.Right && old.Bottom == bounds.Bottom)
            return;

        SetWindowPos(widget, previous, bounds.Left, bounds.Top, bounds.Width, bounds.Height,
            NoActivate | (ordered ? NoZOrder : 0));
    }

    private static nint FindDesktopAnchor()
    {
        nint shell = GetShellWindow();
        if (shell == 0 || FindWindowEx(shell, 0, "SHELLDLL_DefView", null) != 0)
            return shell;

        nint worker = 0;
        while ((worker = FindWindowEx(0, worker, "WorkerW", null)) != 0)
        {
            if (FindWindowEx(worker, 0, "SHELLDLL_DefView", null) != 0)
                return worker;
        }
        return shell;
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
    private static extern nint GetWindow(nint window, uint command);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(nint window, out Rect rect);

    [DllImport("user32.dll")]
    private static extern bool IsIconic(nint window);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(nint window, int command);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);
}
