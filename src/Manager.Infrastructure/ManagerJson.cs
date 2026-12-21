using System.Text.Json;
using System.Text.Json.Serialization;

namespace Manager.Infrastructure;

public static class ManagerJson
{
    public static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new ImmutableArrayJsonConverterFactory(), new JsonStringEnumConverter() }
    };

    // Đọc tệp JSON bằng cấu hình chuyển đổi dữ liệu của phân hệ quản lý.
    public static async Task<T?> ReadAsync<T>(string path, CancellationToken token = default)
    {
        FileStream stream;
        try { stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read); }
        catch (FileNotFoundException) { return default; }
        catch (DirectoryNotFoundException) { return default; }
        await using var ownedStream = stream;
        return await JsonSerializer.DeserializeAsync<T>(stream, Options, token);
    }

    // Ghi dữ liệu vào tệp tạm rồi thay thế tệp đích để tránh đọc phải tệp ghi dở.
    public static async Task WriteAtomicAsync<T>(string path, T value, bool overwrite, CancellationToken token = default)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(path))!;
        Directory.CreateDirectory(directory);
        var temporary = Path.Combine(directory, ".mgr-writing-" + Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            await using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                await JsonSerializer.SerializeAsync(stream, value, Options, token);
                await stream.FlushAsync(token);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temporary, path, overwrite);
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }
}

