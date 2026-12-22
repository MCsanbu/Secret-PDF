namespace SecretNote.Core.Drawing;

/// <summary>
/// 坐标变换工具：统一处理 文档坐标 / 页面坐标 / 屏幕坐标 与缩放、平移、DPI 比例。
/// 保证缩放与滚动不导致笔迹坐标错位。
/// </summary>
public sealed class CoordinateTransform
{
    /// <summary>缩放比例（1.0 = 100%）。</summary>
    public double Zoom { get; set; } = 1.0;

    /// <summary>视口相对文档原点的平移（屏幕像素）。</summary>
    public double PanX { get; set; }
    public double PanY { get; set; }

    /// <summary>屏幕 DPI 比例（物理像素 / 逻辑像素）。</summary>
    public double DpiScale { get; set; } = 1.0;

    public const double MinZoom = 0.125;   // 12.5%
    public const double MaxZoom = 64.0;    // 6400%

    public void SetZoom(double zoom) => Zoom = Math.Clamp(zoom, MinZoom, MaxZoom);

    /// <summary>页面坐标 → 屏幕坐标。</summary>
    public (double X, double Y) PageToScreen(double pageX, double pageY)
        => (pageX * Zoom * DpiScale + PanX, pageY * Zoom * DpiScale + PanY);

    /// <summary>屏幕坐标 → 页面坐标。</summary>
    public (double X, double Y) ScreenToPage(double screenX, double screenY)
        => ((screenX - PanX) / (Zoom * DpiScale), (screenY - PanY) / (Zoom * DpiScale));

    /// <summary>以指定屏幕锚点为缩放中心进行缩放，尽量保持锚点对应的页面内容不动。</summary>
    public void ZoomAt(double newZoom, double anchorScreenX, double anchorScreenY)
    {
        newZoom = Math.Clamp(newZoom, MinZoom, MaxZoom);
        var (pageX, pageY) = ScreenToPage(anchorScreenX, anchorScreenY);
        Zoom = newZoom;
        var (sx, sy) = PageToScreen(pageX, pageY);
        PanX += anchorScreenX - sx;
        PanY += anchorScreenY - sy;
    }
}
