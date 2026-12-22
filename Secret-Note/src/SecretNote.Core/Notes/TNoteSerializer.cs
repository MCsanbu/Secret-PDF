using System.Text.Json;
using SecretNote.Core.Annotations;

namespace SecretNote.Core.Notes;

/// <summary>.tnote 临时笔记文件根文档，带版本号便于未来升级与跨平台读取。</summary>
public sealed class TNoteDocument
{
    public const int CurrentFormatVersion = 1;
    public int FormatVersion { get; set; } = CurrentFormatVersion;
    public TemporaryNote Note { get; set; } = new();
}

/// <summary>.tnote 格式序列化。</summary>
public static class TNoteSerializer
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    public static async Task SaveAsync(string path, TemporaryNote note)
    {
        note.UpdatedAt = DateTimeOffset.UtcNow;
        var doc = new TNoteDocument { Note = note };
        var json = JsonSerializer.Serialize(doc, JsonOptions);
        await File.WriteAllTextAsync(path, json).ConfigureAwait(false);
    }

    public static async Task<TemporaryNote> LoadAsync(string path)
    {
        var json = await File.ReadAllTextAsync(path).ConfigureAwait(false);
        var doc = JsonSerializer.Deserialize<TNoteDocument>(json, JsonOptions)
            ?? throw new InvalidDataException("临时笔记文件解析失败。");

        if (doc.FormatVersion > TNoteDocument.CurrentFormatVersion)
            throw new InvalidDataException($"临时笔记版本 {doc.FormatVersion} 高于当前支持版本 {TNoteDocument.CurrentFormatVersion}，请升级软件。");

        return doc.Note;
    }
}
