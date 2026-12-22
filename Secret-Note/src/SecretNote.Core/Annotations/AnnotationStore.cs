using System.Text.Json;
using SecretNote.Core.Documents;

namespace SecretNote.Core.Annotations;

/// <summary>批注侧车文件（.snote）根文档，带格式版本号以便未来升级与跨平台读取。</summary>
public sealed class AnnotationDocument
{
    public const int CurrentFormatVersion = 1;

    public int FormatVersion { get; set; } = CurrentFormatVersion;
    public string SourceDocument { get; set; } = string.Empty;
    public long SourceFileSize { get; set; }
    public DateTimeOffset SavedAt { get; set; } = DateTimeOffset.UtcNow;
    public List<Annotation> Annotations { get; set; } = new();
}

/// <summary>
/// 批注持久化：负责把 <see cref="AnnotationLayer"/> 序列化到 .snote JSON 侧车文件，
/// 或从侧车文件恢复。批注与原文档分层保存，避免混淆。
/// </summary>
public static class AnnotationStore
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    /// <summary>保存批注到侧车文件。默认路径为「原文件同名 + .snote」。</summary>
    public static async Task SaveAsync(string path, AnnotationLayer layer, DocumentInfo info)
    {
        var doc = new AnnotationDocument
        {
            SourceDocument = info.FilePath,
            SourceFileSize = info.FileSizeBytes,
            SavedAt = DateTimeOffset.UtcNow,
            Annotations = layer.Items.ToList(),
        };
        var json = JsonSerializer.Serialize(doc, JsonOptions);
        await File.WriteAllTextAsync(path, json).ConfigureAwait(false);
    }

    /// <summary>从侧车文件加载批注，返回新图层。文件不存在时返回空图层。</summary>
    public static async Task<AnnotationLayer> LoadAsync(string path)
    {
        var layer = new AnnotationLayer();
        if (!File.Exists(path)) return layer;

        var json = await File.ReadAllTextAsync(path).ConfigureAwait(false);
        var doc = JsonSerializer.Deserialize<AnnotationDocument>(json, JsonOptions);
        if (doc is null) throw new InvalidDataException("批注文件解析失败。");

        if (doc.FormatVersion > AnnotationDocument.CurrentFormatVersion)
            throw new InvalidDataException($"批注文件版本 {doc.FormatVersion} 高于当前支持版本 {AnnotationDocument.CurrentFormatVersion}，请升级软件。");

        foreach (var a in doc.Annotations)
        {
            if (!string.IsNullOrEmpty(a.Id)) layer.Add(a);
        }
        return layer;
    }

    /// <summary>计算某文档的默认侧车文件路径。</summary>
    public static string DefaultPathFor(string documentPath) => documentPath + ".snote";
}
