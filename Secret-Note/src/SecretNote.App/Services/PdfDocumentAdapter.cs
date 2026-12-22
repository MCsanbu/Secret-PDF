using Docnet.Core;
using Docnet.Core.Models;
using Docnet.Core.Readers;
using SecretNote.Core.Documents;

namespace SecretNote.App.Services;

/// <summary>
/// PDF 文档适配器：基于 PDFium（Docnet.Core 绑定）真实渲染。
/// 页面几何单位采用 PDF 点（1/72 英寸）；渲染按 scale 放大得到像素。
/// </summary>
public sealed class PdfDocumentAdapter : IDocumentAdapter
{
    // 页面尺寸探测时的放大倍率：除以该倍率还原为浮点 pt，提高精度。
    private const double SizeProbeScale = 10.0;

    public DocumentKind Kind => DocumentKind.Pdf;
    public IReadOnlyList<string> Extensions { get; } = new[] { ".pdf" };

    public bool CanOpen(string filePath)
        => string.Equals(System.IO.Path.GetExtension(filePath), ".pdf", StringComparison.OrdinalIgnoreCase);

    public Task<DocumentInfo> ProbeAsync(string filePath, CancellationToken ct = default)
    {
        var fi = new FileInfo(filePath);
        if (!fi.Exists) throw new FileNotFoundException("文件不存在。", filePath);

        using var reader = Open(filePath, SizeProbeScale);
        var info = new DocumentInfo
        {
            FilePath = filePath,
            Kind = DocumentKind.Pdf,
            Title = System.IO.Path.GetFileName(filePath),
            FileSizeBytes = fi.Length,
            PageCount = reader.GetPageCount(),
        };
        return Task.FromResult(info);
    }

    public Task<IReadOnlyList<PageInfo>> LoadPagesAsync(string filePath, CancellationToken ct = default)
    {
        using var reader = Open(filePath, SizeProbeScale);
        var pages = new List<PageInfo>(reader.GetPageCount());
        for (int i = 0; i < reader.GetPageCount(); i++)
        {
            using var page = reader.GetPageReader(i);
            pages.Add(new PageInfo(i, page.GetPageWidth() / SizeProbeScale, page.GetPageHeight() / SizeProbeScale));
        }
        return Task.FromResult<IReadOnlyList<PageInfo>>(pages);
    }

    public Task<RenderedPage> RenderPageAsync(string filePath, int pageIndex, double scale, CancellationToken ct = default)
    {
        if (scale <= 0) scale = 1.0;
        using var reader = Open(filePath, scale);
        if (pageIndex < 0 || pageIndex >= reader.GetPageCount())
            throw new ArgumentOutOfRangeException(nameof(pageIndex), $"页码越界：{pageIndex} / {reader.GetPageCount()}");

        using var page = reader.GetPageReader(pageIndex);
        var width = page.GetPageWidth();
        var height = page.GetPageHeight();
        var pixels = page.GetImage();
        return Task.FromResult(new RenderedPage(width, height, pixels));
    }

    private static IDocReader Open(string filePath, double scale)
    {
        try
        {
            return DocLib.Instance.GetDocReader(filePath, new PageDimensions(scale));
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"PDF 打开失败：{ex.Message}", ex);
        }
    }
}
