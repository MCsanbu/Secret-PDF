using SecretNote.Core.Drawing;

namespace SecretNote.Core.Annotations;

/// <summary>
/// 图形批注：直线 / 矩形 / 圆形 / 箭头。作为独立矢量对象保存，
/// 可拖动、选择、删除、撤销，而不是绘制成不可编辑的位图。
/// </summary>
public sealed class ShapeAnnotation : Annotation
{
    public ShapeAnnotation() => Kind = AnnotationKind.Shape;

    public ShapeType Shape { get; set; } = ShapeType.Line;
    public PenParameters Pen { get; set; } = new();
    public double StartX { get; set; }
    public double StartY { get; set; }
    public double EndX { get; set; }
    public double EndY { get; set; }

    public override (double MinX, double MinY, double MaxX, double MaxY) GetBounds()
    {
        var r = Pen.Thickness / 2.0;
        return (Math.Min(StartX, EndX) - r, Math.Min(StartY, EndY) - r,
                Math.Max(StartX, EndX) + r, Math.Max(StartY, EndY) + r);
    }
}
