namespace SecretNote.Core.Documents;

/// <summary>
/// 一页文档的渲染结果：像素尺寸 + BGRA8888 像素缓冲。
/// 平台无关——App 层负责将其转换为各 UI 框架的位图对象。
/// </summary>
public sealed class RenderedPage
{
    public RenderedPage(int width, int height, byte[] pixelsBgra)
    {
        if (width < 0 || height < 0) throw new ArgumentOutOfRangeException(nameof(width));
        ArgumentNullException.ThrowIfNull(pixelsBgra);
        var expected = width * height * 4;
        if (pixelsBgra.Length != expected)
            throw new ArgumentException($"像素缓冲长度 {pixelsBgra.Length} 与尺寸 {width}x{height} 不匹配（期望 {expected}）。");
        Width = width;
        Height = height;
        PixelsBgra = pixelsBgra;
    }

    public int Width { get; }
    public int Height { get; }
    public byte[] PixelsBgra { get; }
}
