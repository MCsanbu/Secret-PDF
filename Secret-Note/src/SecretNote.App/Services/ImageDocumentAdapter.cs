using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using SecretNote.Core.Documents;

namespace SecretNote.App.Services;

/// <summary>图片文档适配器：加载 png/jpg/jpeg，读取像素尺寸作为页面几何信息。</summary>
public sealed class ImageDocumentAdapter : IDocumentAdapter
{
    public DocumentKind Kind => DocumentKind.Image;

    public IReadOnlyList<string> Extensions { get; } = new[] { ".png", ".jpg", ".jpeg" };

    public bool CanOpen(string filePath)
        => Extensions.Contains(System.IO.Path.GetExtension(filePath).ToLowerInvariant());

    public Task<DocumentInfo> ProbeAsync(string filePath, CancellationToken ct = default)
    {
        var fi = new FileInfo(filePath);
        if (!fi.Exists) throw new FileNotFoundException("文件不存在。", filePath);

        using var bmp = new Bitmap(filePath);
        var info = new DocumentInfo
        {
            FilePath = filePath,
            Kind = DocumentKind.Image,
            Title = System.IO.Path.GetFileName(filePath),
            FileSizeBytes = fi.Length,
            PageCount = 1,
        };
        return Task.FromResult(info);
    }

    public Task<IReadOnlyList<PageInfo>> LoadPagesAsync(string filePath, CancellationToken ct = default)
    {
        using var bmp = new Bitmap(filePath);
        var page = new PageInfo(0, bmp.PixelSize.Width, bmp.PixelSize.Height);
        return Task.FromResult<IReadOnlyList<PageInfo>>(new[] { page });
    }

    /// <summary>图片按原生分辨率返回像素（缩放由 UI 显示层负责）。</summary>
    public Task<RenderedPage> RenderPageAsync(string filePath, int pageIndex, double scale, CancellationToken ct = default)
    {
        using var bmp = new Bitmap(filePath);
        int w = bmp.PixelSize.Width, h = bmp.PixelSize.Height;
        var bgra = new byte[w * h * 4];
        var handle = System.Runtime.InteropServices.GCHandle.Alloc(bgra, System.Runtime.InteropServices.GCHandleType.Pinned);
        try
        {
            // Skia 后端解码得到的位图为 Bgra8888，直接拷贝即为 BGRA 顺序。
            bmp.CopyPixels(new PixelRect(0, 0, w, h), handle.AddrOfPinnedObject(), bgra.Length, w * 4);
        }
        finally
        {
            handle.Free();
        }
        return Task.FromResult(new RenderedPage(w, h, bgra));
    }
}
