namespace SecretNote.Core.Documents;

/// <summary>文档元数据（打开前后可用的信息）。</summary>
public sealed class DocumentInfo
{
    public required string FilePath { get; init; }
    public DocumentKind Kind { get; init; } = DocumentKind.Unknown;
    public string Title { get; init; } = string.Empty;
    public long FileSizeBytes { get; init; }
    public int PageCount { get; init; }
    public DateTimeOffset LastOpenedAt { get; init; } = DateTimeOffset.UtcNow;

    /// <summary>路径唯一标识，用于批注侧车文件与最近文件记录。</summary>
    public string StableId
    {
        get
        {
            var full = System.IO.Path.GetFullPath(FilePath);
            return full.ToLowerInvariant();
        }
    }
}
