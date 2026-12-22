using SecretNote.Core.Drawing;
using Xunit;

namespace SecretNote.Tests;

public class DrawingTests
{
    [Fact]
    public void CoordinateTransform_PageScreen_RoundTrip()
    {
        var t = new CoordinateTransform { Zoom = 2.0, PanX = 100, PanY = 50, DpiScale = 1.5 };
        var (sx, sy) = t.PageToScreen(10, 20);
        var (px, py) = t.ScreenToPage(sx, sy);
        Assert.Equal(10, px, 9);
        Assert.Equal(20, py, 9);
    }

    [Fact]
    public void ZoomAt_KeepsAnchorContentStationary()
    {
        var t = new CoordinateTransform { Zoom = 1.0, PanX = 0, PanY = 0, DpiScale = 1.0 };
        double ax = 200, ay = 150;
        var (pageX, pageY) = t.ScreenToPage(ax, ay);

        t.ZoomAt(3.0, ax, ay);
        Assert.Equal(3.0, t.Zoom);

        var (sx, sy) = t.PageToScreen(pageX, pageY);
        Assert.Equal(ax, sx, 9);
        Assert.Equal(ay, sy, 9);
    }

    [Fact]
    public void SetZoom_ClampsToRange()
    {
        var t = new CoordinateTransform();
        t.SetZoom(0.001);
        Assert.Equal(CoordinateTransform.MinZoom, t.Zoom);
        t.SetZoom(9999);
        Assert.Equal(CoordinateTransform.MaxZoom, t.Zoom);
    }

    [Fact]
    public void SpatialIndex_Query_ReturnsIntersectingIds()
    {
        var idx = new SpatialIndex(cellSize: 100);
        idx.Insert("a", 0, 0, 50, 50);
        idx.Insert("b", 500, 500, 600, 600);

        var hits = idx.Query(25, 25, 75, 75).ToList();
        Assert.Contains("a", hits);
        Assert.DoesNotContain("b", hits);
    }

    [Fact]
    public void SpatialIndex_Remove_StopsMatching()
    {
        var idx = new SpatialIndex(cellSize: 100);
        idx.Insert("a", 0, 0, 50, 50);
        idx.Remove("a");
        Assert.Empty(idx.Query(0, 0, 50, 50));
    }

    [Fact]
    public void PenParameters_Clone_IsIndependent()
    {
        var p = new PenParameters { ColorArgb = 1, Thickness = 5 };
        var c = p.Clone();
        c.Thickness = 9;
        Assert.Equal(5, p.Thickness);
        Assert.Equal(9, c.Thickness);
    }
}
