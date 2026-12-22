namespace SecretNote.Core.Drawing;

/// <summary>笔工具参数。每种笔类型独立保存一份，切换工具时互不覆盖。</summary>
public sealed class PenParameters
{
    /// <summary>颜色，ARGB（0xAARRGGBB）。默认墨黑。</summary>
    public uint ColorArgb { get; set; } = 0xFF242B34;

    /// <summary>笔迹粗细（pt），范围 0.5–40。</summary>
    public double Thickness { get; set; } = 3.0;

    /// <summary>不透明度 0–1。</summary>
    public double Opacity { get; set; } = 1.0;

    /// <summary>是否启用压力感应（无压感设备自动退化为普通书写）。</summary>
    public bool PressureEnabled { get; set; } = true;

    public PenParameters Clone() => new()
    {
        ColorArgb = ColorArgb,
        Thickness = Thickness,
        Opacity = Opacity,
        PressureEnabled = PressureEnabled,
    };
}
