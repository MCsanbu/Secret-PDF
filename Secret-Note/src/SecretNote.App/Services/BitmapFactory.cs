using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using SecretNote.Core.Documents;

namespace SecretNote.App.Services;

/// <summary>把平台无关的渲染结果（BGRA 像素）转换为 Avalonia 位图。</summary>
public static class BitmapFactory
{
    public static Bitmap FromBgra(RenderedPage page)
    {
        var wb = new WriteableBitmap(
            new PixelSize(page.Width, page.Height),
            new Vector(96, 96),
            PixelFormats.Bgra8888,
            AlphaFormat.Unpremul);

        using (var fb = wb.Lock())
        {
            Marshal.Copy(page.PixelsBgra, 0, fb.Address, page.PixelsBgra.Length);
        }
        return wb;
    }
}
