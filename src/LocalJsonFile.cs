using System.Text.Json;

namespace ScreeTool;

internal static class LocalJsonFile
{
    private static readonly int[] RetryDelaysMs = [15, 35, 70, 140];

    public static void Save<T>(string path, T value, JsonSerializerOptions options)
    {
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write))
            {
                JsonSerializer.Serialize(stream, value, options);
                stream.Flush(flushToDisk: true);
            }

            Commit(temporary, path);
        }
        catch
        {
            TryDelete(temporary);
            throw;
        }
    }

    // Called on startup after validating the committed file, while the instance mutex is held.
    public static void ClearAbandonedWrites(string path)
    {
        string directory = Path.GetDirectoryName(path)!;
        string prefix = Path.GetFileName(path) + ".";
        try
        {
            foreach (string candidate in Directory.EnumerateFiles(directory, prefix + "*.tmp"))
            {
                string name = Path.GetFileName(candidate);
                if (name.Length == prefix.Length + 36 &&
                    name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) &&
                    name.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase) &&
                    Guid.TryParseExact(name.AsSpan(prefix.Length, 32), "N", out _))
                {
                    TryDelete(candidate);
                }
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // Cleanup is best effort. A locked file may be retried at the next launch.
        }
    }

    private static void Commit(string temporary, string path)
    {
        for (int attempt = 0; ; attempt++)
        {
            try
            {
                File.Move(temporary, path, overwrite: true);
                return;
            }
            catch (Exception error) when (attempt < RetryDelaysMs.Length && IsFileConflict(error))
            {
                Thread.Sleep(RetryDelaysMs[attempt]);
            }
        }
    }

    private static bool IsFileConflict(Exception error) =>
        (error is IOException or UnauthorizedAccessException) &&
        error.HResult is unchecked((int)0x80070005) // ERROR_ACCESS_DENIED
            or unchecked((int)0x80070020)           // ERROR_SHARING_VIOLATION
            or unchecked((int)0x80070021);          // ERROR_LOCK_VIOLATION

    private static void TryDelete(string path)
    {
        try
        {
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) == 0)
                File.Delete(path);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // Cleanup must not mask a save error or prevent startup.
        }
    }
}
