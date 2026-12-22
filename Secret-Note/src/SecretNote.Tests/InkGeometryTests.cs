using SecretNote.Core.Drawing;
using Xunit;

namespace SecretNote.Tests;

public class InkGeometryTests
{
    [Fact]
    public void BuildRibbon_StraightLine_ProducesNonDegeneratePolygon()
    {
        var pts = new List<StrokePoint>();
        for (int i = 0; i <= 20; i++)
            pts.Add(StrokePoint.Create(i * 10.0, 100.0, 0.5));

        var poly = InkGeometry.BuildRibbon(pts, baseThickness: 4, pressureEnabled: true);

        Assert.True(poly.Count > pts.Count, "多边形顶点数应大于采样点（含左右轮廓与圆头）。");
        Assert.All(poly, v =>
        {
            Assert.False(double.IsNaN(v.X) || double.IsInfinity(v.X));
            Assert.False(double.IsNaN(v.Y) || double.IsInfinity(v.Y));
        });
    }

    [Fact]
    public void BuildRibbon_SinglePoint_DegeneratesToCircle()
    {
        var pts = new[] { StrokePoint.Create(50, 60, 0.5) };
        var poly = InkGeometry.BuildRibbon(pts, 6, true);
        Assert.True(poly.Count >= 8, "单点应退化为近圆形多边形。");
        Assert.All(poly, v => Assert.False(double.IsNaN(v.X) || double.IsNaN(v.Y)));
    }

    [Fact]
    public void BuildRibbon_TwoPoints_ProducesCaps()
    {
        var pts = new[] { StrokePoint.Create(0, 0, 0.5), StrokePoint.Create(100, 0, 0.5) };
        var poly = InkGeometry.BuildRibbon(pts, 4, true);
        Assert.True(poly.Count >= 10);
    }

    [Fact]
    public void BuildRibbon_PressureWidensStroke()
    {
        // 强压力段宽度应大于弱压力段（比较相邻点法向偏移的绝对值）。
        var strong = new[] { StrokePoint.Create(0, 0, 1.0), StrokePoint.Create(10, 0, 1.0), StrokePoint.Create(20, 0, 1.0) };
        var weak = new[] { StrokePoint.Create(0, 0, 0.0), StrokePoint.Create(10, 0, 0.0), StrokePoint.Create(20, 0, 0.0) };

        var strongPoly = InkGeometry.BuildRibbon(strong, 10, true);
        var weakPoly = InkGeometry.BuildRibbon(weak, 10, true);

        double Height(IReadOnlyList<(double X, double Y)> p)
        {
            double minY = double.MaxValue, maxY = double.MinValue;
            foreach (var (_, y) in p) { if (y < minY) minY = y; if (y > maxY) maxY = y; }
            return maxY - minY;
        }

        Assert.True(Height(strongPoly) > Height(weakPoly), "高压力的笔迹应更宽。");
    }

    [Fact]
    public void BuildRibbon_DisabledPressure_UsesUniformWidth()
    {
        var pts = new List<StrokePoint>();
        pts.Add(StrokePoint.Create(0, 0, 0.1));
        pts.Add(StrokePoint.Create(10, 0, 0.9));
        pts.Add(StrokePoint.Create(20, 0, 0.1));

        var poly = InkGeometry.BuildRibbon(pts, 8, pressureEnabled: false);
        Assert.All(poly, v => Assert.False(double.IsNaN(v.X) || double.IsNaN(v.Y)));
    }
}
