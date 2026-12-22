using System.Security.Cryptography;
using System.Text;
using SecretNote.Core.Documents;

namespace SecretNote.App.Services;

/// <summary>
/// Office 文档适配器（Word / Excel / PowerPoint）。
/// 策略：经 LibreOffice 无头进程把 Office 文档转换为 PDF，再复用 PDFium 渲染管线。
/// 转换结果按输入文件哈希缓存，避免重复转换。
/// </summary>
public sealed class OfficeDocumentAdapter : IDocumentAdapter
{
    private readonly LibreOfficeAdapter _libreOffice;
    private readonly PdfDocumentAdapter _pdf = new();
    private readonly string _cacheDir;
    private readonly Dictionary<string, string> _convertedCache = new(StringComparer.Ordinal);

    public OfficeDocumentAdapter(LibreOfficeAdapter libreOffice)
    {
        _libreOffice = libreOffice;
        _cacheDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "secret-note", "converted");
    }

    public DocumentKind Kind => DocumentKind.Word;

    public IReadOnlyList<string> Extensions { get; } = new[]
        { ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx" };

    public bool CanOpen(string filePath) => Extensions.Contains(System.IO.Path.GetExtension(filePath).ToLowerInvariant());

    private static DocumentKind KindFor(string filePath) => System.IO.Path.GetExtension(filePath).ToLowerInvariant() switch
    {
        ".doc" or ".docx" => DocumentKind.Word,
        ".xls" or ".xlsx" => DocumentKind.Excel,
        ".ppt" or ".pptx" => DocumentKind.PowerPoint,
        _ => DocumentKind.Unknown,
    };

    private async Task<string> EnsureConvertedAsync(string filePath, CancellationToken ct)
    {
        if (_convertedCache.TryGetValue(filePath, out var cached) && File.Exists(cached))
            return cached;

        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(System.IO.Path.GetFullPath(filePath)))).ToLowerInvariant()[..16];
        var outDir = System.IO.Path.Combine(_cacheDir, hash);
        var pdfPath = await _libreOffice.ConvertToPdfAsync(filePath, outDir, ct).ConfigureAwait(false);
        _convertedCache[filePath] = pdfPath;
        return pdfPath;
    }

    public async Task<DocumentInfo> ProbeAsync(string filePath, CancellationToken ct = default)
    {
        var fi = new FileInfo(filePath);
        if (!fi.Exists) throw new FileNotFoundException("文件不存在。", filePath);

        var pdfPath = await EnsureConvertedAsync(filePath, ct).ConfigureAwait(false);
        var pdfInfo = await _pdf.ProbeAsync(pdfPath, ct).ConfigureAwait(false);
        return new DocumentInfo
        {
            FilePath = filePath,
            Kind = KindFor(filePath),
            Title = System.IO.Path.GetFileName(filePath),
            FileSizeBytes = fi.Length,
            PageCount = pdfInfo.PageCount,
        };
    }

    public async Task<IReadOnlyList<PageInfo>> LoadPagesAsync(string filePath, CancellationToken ct = default)
    {
        var pdfPath = await EnsureConvertedAsync(filePath, ct).ConfigureAwait(false);
        return await _pdf.LoadPagesAsync(pdfPath, ct).ConfigureAwait(false);
    }

    public async Task<RenderedPage> RenderPageAsync(string filePath, int pageIndex, double scale, CancellationToken ct = default)
    {
        var pdfPath = await EnsureConvertedAsync(filePath, ct).ConfigureAwait(false);
        return await _pdf.RenderPageAsync(pdfPath, pageIndex, scale, ct).ConfigureAwait(false);
    }
}
