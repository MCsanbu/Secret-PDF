using System.Text.Json;

namespace SecretNote.Core.Settings;

/// <summary>设置持久化。默认值即新对象，无需模板文件；保存为 JSON。</summary>
public static class SettingsStore
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    public static AppSettings CreateDefault() => new();

    public static async Task<AppSettings> LoadAsync(string path)
    {
        if (!File.Exists(path)) return CreateDefault();

        var json = await File.ReadAllTextAsync(path).ConfigureAwait(false);
        try
        {
            return JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? CreateDefault();
        }
        catch (JsonException)
        {
            // 配置损坏时回退默认值，不崩溃。
            return CreateDefault();
        }
    }

    public static async Task SaveAsync(string path, AppSettings settings)
    {
        var json = JsonSerializer.Serialize(settings, JsonOptions);
        var dir = System.IO.Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        await File.WriteAllTextAsync(path, json).ConfigureAwait(false);
    }
}
