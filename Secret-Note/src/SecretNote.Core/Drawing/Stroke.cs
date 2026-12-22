namespace SecretNote.Core.Drawing;

/// <summary>完整笔迹：一串采样点 + 笔参数。</summary>
public sealed class Stroke
{
    public required string Id { get; init; }
    public required int PageIndex { get; init; }
    public required ToolType Tool { get; init; }
    public required PenParameters Pen { get; init; }
    public List<StrokePoint> Points { get; } = new();

    /// <summary>笔迹包围盒（页面坐标）。</summary>
    public (double MinX, double MinY, double MaxX, double MaxY) Bounds
    {
        get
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
            return (minX, minY, maxX, maxY);
        }
    }
}
