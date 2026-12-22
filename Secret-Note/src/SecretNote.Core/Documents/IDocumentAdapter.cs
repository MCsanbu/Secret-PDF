namespace SecretNote.Core.Documents;

/// <summary>
/// 文档适配器契约。Core 层只依赖此抽象，不依赖任何平台/渲染实现。
/// 具体渲染（PDFium / LibreOffice / 图片）由 App 或平台层实现。
/// </summary>
public interface IDocumentAdapter
{
    DocumentKind Kind { get; }

    /// <summary>支持的扩展名（含点，小写），如 ".pdf"。</summary>
    IReadOnlyList<string> Extensions { get; }

    /// <summary>是否可处理该文件。</summary>
    bool CanOpen(string filePath);

    /// <summary>读取文档元信息（标题、大小、页数）。</summary>
    Task<DocumentInfo> ProbeAsync(string filePath, CancellationToken ct = default);

    /// <summary>加载页面几何信息。</summary>
    Task<IReadOnlyList<PageInfo>> LoadPagesAsync(string filePath, CancellationToken ct = default);

    /// <summary>
    /// 渲染指定页面为位图。scale 为「页面坐标点 → 像素」的放大倍率（1.0 = 100%）。
    /// 返回 BGRA8888 像素缓冲，供 UI 层显示。
    /// </summary>
    Task<RenderedPage> RenderPageAsync(string filePath, int pageIndex, double scale, CancellationToken ct = default);
}
