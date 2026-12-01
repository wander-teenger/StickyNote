using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ScreeTool;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "data", "todos.json"));
        string key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(path.ToUpperInvariant())));
        try
        {
            // The data directory is shared even when Windows has multiple login sessions.
            using var instance = new Mutex(false, @"Global\ScreeTool-" + key, out bool firstInstance);
            if (!firstInstance)
                return;

            var todos = new TodoStore(path);
            var position = new WidgetPositionStore(Path.Combine(Path.GetDirectoryName(path)!, "layout.json"));
            using var desktop = new DesktopContext(todos, position);
            Application.Run(desktop);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            MessageBox.Show($"待办文件无法打开。\n{path}\n\n{error.Message}",
                "桌面待办", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private sealed class DesktopContext : ApplicationContext
    {
        private readonly TodoStore _store;
        private readonly WidgetPositionStore _position;
        private readonly System.Windows.Forms.Timer _timer = new() { Interval = 2000 };
        private WidgetForm? _widget;

        public DesktopContext(TodoStore store, WidgetPositionStore position)
        {
            _store = store;
            _position = position;
            ShowWidget();
            _timer.Tick += (_, _) =>
            {
                if (_widget is null || !_widget.IsHandleCreated)
                    ShowWidget();
                else
                    _widget.KeepInPlace();
            };
            _timer.Start();
        }

        private void ShowWidget()
        {
            _widget?.Dispose();
            var widget = new WidgetForm(_store, _position);
            widget.FormClosed += (_, _) => ExitThread();
            _widget = widget;
            widget.Show();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer.Dispose();
                _widget?.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
