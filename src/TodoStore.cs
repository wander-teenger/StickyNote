using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;

namespace ScreeTool;

internal sealed record TodoItem(Guid Id, string Text, bool Completed = false);

internal sealed class TodoStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
    };

    private readonly string _path;
    private List<TodoItem> _items = [];

    public IReadOnlyList<TodoItem> Items => _items;

    public TodoStore(string path)
    {
        _path = path;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        try
        {
            using var stream = File.OpenRead(path);
            _items = JsonSerializer.Deserialize<List<TodoItem>>(stream, Options)
                ?? throw new JsonException("待办文件内容为空。");
            var ids = new HashSet<Guid>();
            if (_items.Any(item => item is null || string.IsNullOrWhiteSpace(item.Text) ||
                                   item.Id == Guid.Empty || !ids.Add(item.Id)))
                throw new JsonException("待办文件中存在无效记录。");
            LocalJsonFile.ClearAbandonedWrites(path);
        }
        catch (FileNotFoundException)
        {
            Save([]);
        }
    }

    public bool Add(string text)
    {
        text = text.Trim();
        if (text.Length == 0)
            return false;

        Save([.. _items, new TodoItem(Guid.NewGuid(), text)]);
        return true;
    }

    public bool ToggleCompleted(Guid id)
    {
        int index = _items.FindIndex(item => item.Id == id);
        if (index < 0)
            return false;

        List<TodoItem> updated = [.. _items];
        var item = updated[index];
        updated[index] = item with { Completed = !item.Completed };
        Save(updated);
        return true;
    }

    public bool Delete(Guid id)
    {
        int index = _items.FindIndex(item => item.Id == id);
        if (index < 0 || !_items[index].Completed)
            return false;

        List<TodoItem> updated = [.. _items];
        updated.RemoveAt(index);
        Save(updated);
        return true;
    }

    private void Save(List<TodoItem> items)
    {
        LocalJsonFile.Save(_path, items, Options);
        _items = items;
    }
}
