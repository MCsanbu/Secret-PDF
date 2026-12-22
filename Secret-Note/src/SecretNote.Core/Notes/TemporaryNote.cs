using SecretNote.Core.Annotations;

namespace SecretNote.Core.Notes;

/// <summary>临时笔记生命周期策略。</summary>
public enum NoteLifecycle
{
    /// <summary>关闭时保留。</summary>
    Keep = 0,
    /// <summary>关闭时清理。</summary>
    CleanupOnClose = 1,
    /// <summary>自动清理（按策略定时清理未保存笔记）。</summary>
    AutoCleanup = 2,
}

/// <summary>
/// 临时笔记。内容复用批注模型（手写/文本/图形），锚定在文档的某个页面位置。
/// 撤销/重做历史属于运行时状态，不序列化。
/// </summary>
public sealed class TemporaryNote
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string? SourceDocument { get; set; }
    public int PageIndex { get; set; }
    public double AnchorX { get; set; }
    public double AnchorY { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>是否用户已正式保存（区别于临时草稿）。</summary>
    public bool IsSaved { get; set; }

    /// <summary>笔记内容（笔迹/文本/图形等批注）。PageIndex 统一为 0。</summary>
    public List<Annotation> Content { get; set; } = new();
}
