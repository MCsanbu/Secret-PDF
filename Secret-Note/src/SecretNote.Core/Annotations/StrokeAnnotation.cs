using SecretNote.Core.Drawing;

namespace SecretNote.Core.Annotations;

/// <summary>手写笔迹批注。保留矢量采样点，导出时可写入矢量 PDF。</summary>
public sealed class StrokeAnnotation : Annotation
{
    public StrokeAnnotation() => Kind = AnnotationKind.Stroke;

    public ToolType Tool { get; set; } = ToolType.Pen;
    public PenParameters Pen { get; set; } = new();
    public List<StrokePoint> Points { get; set; } = new();

    public override (double MinX, double MinY, double MaxX, double MaxY) GetBounds()
    {
        if (Points.Count == 0) return (0, 0, 0, 0);
        double minX = double.MaxValue, minY = double.MaxValue, maxX = double.MinValue, maxY = double.MinValue;
        foreach (var p in Points)
        {
            if (p.X < minX) minX = p.X;
            if (p.Y < minY) minY = p.Y;
            if (p.X > maxX) maxX = p.X;
            if (p.Y > maxY) maxY = p.Y;
        }
        // 考虑笔迹粗细，外扩半个笔宽。
        var r = Pen.Thickness / 2.0;
        return (minX - r, minY - r, maxX + r, maxY + r);
    }
}
