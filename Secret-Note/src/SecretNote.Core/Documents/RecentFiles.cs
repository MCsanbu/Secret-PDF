using System.Text.Json;

namespace SecretNote.Core.Documents;

/// <summary>最近打开文件条目。</summary>
public sealed class RecentFileEntry
{
    public string Path { get; set; } = string.Empty;
    public DocumentKind Kind { get; set; } = DocumentKind.Unknown;
    public DateTimeOffset LastOpenedAt { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>
/// 最近打开文件列表。容量可配置，持久化为 JSON（文件路径由调用方指定，保持 Core 无平台依赖）。
/// </summary>
public sealed class RecentFiles
{
    private readonly List<RecentFileEntry> _entries = new();
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public RecentFiles(int capacity = 10)
    {
        Capacity = Math.Max(1, capacity);
    }

    public int Capacity { get; }
    public IReadOnlyList<RecentFileEntry> Entries => _entries;

    public void Add(string path, DocumentKind kind)
    {
        var existing = _entries.FirstOrDefault(e => string.Equals(e.Path, path, StringComparison.OrdinalIgnoreCase));
        if (existing is not null) _entries.Remove(existing);

        _entries.Insert(0, new RecentFileEntry { Path = path, Kind = kind, LastOpenedAt = DateTimeOffset.UtcNow });
        while (_entries.Count > Capacity) _entries.RemoveAt(_entries.Count - 1);
    }

    public bool Remove(string path)
    {
        var existing = _entries.FirstOrDefault(e => string.Equals(e.Path, path, StringComparison.OrdinalIgnoreCase));
        return existing is not null && _entries.Remove(existing);
    }

    public void Clear() => _entries.Clear();

    public string ToJson() => JsonSerializer.Serialize(_entries, JsonOptions);

    public void LoadFromJson(string json)
    {
        _entries.Clear();
        if (string.IsNullOrWhiteSpace(json)) return;
        var items = JsonSerializer.Deserialize<List<RecentFileEntry>>(json, JsonOptions);
        if (items is null) return;
        foreach (var item in items.Take(Capacity)) _entries.Add(item);
    }
}
