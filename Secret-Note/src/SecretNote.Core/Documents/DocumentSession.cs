using SecretNote.Core.Annotations;
using SecretNote.Core.Commands;

namespace SecretNote.Core.Documents;

/// <summary>一个已打开文档的运行时会话：文档信息 + 页面 + 批注层 + 独立撤销历史。</summary>
public sealed class DocumentSession
{
    public DocumentSession(DocumentInfo info)
    {
        Info = info;
    }

    public DocumentInfo Info { get; }

    /// <summary>页面几何信息（可延迟加载）。</summary>
    public IReadOnlyList<PageInfo> Pages { get; set; } = Array.Empty<PageInfo>();

    public AnnotationLayer Annotations { get; } = new();

    /// <summary>本文档独立的撤销/重做历史（默认 100 步）。</summary>
    public UndoRedoManager History { get; } = new(capacity: 100);

    public int PageCount => Pages.Count > 0 ? Pages.Count : Info.PageCount;
}
