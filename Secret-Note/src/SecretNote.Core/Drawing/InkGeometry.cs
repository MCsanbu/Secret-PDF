namespace SecretNote.Core.Drawing;

/// <summary>
/// 笔迹几何构建：把一串带压力的采样点构造成「可变宽度描边多边形（ribbon）」。
/// 宽度随压力变化；不支持压感的输入自动退化为基础宽度。
/// 返回的顶点序列可直接作为填充多边形（左轮廓 + 右轮廓反向）。
/// </summary>
public static class InkGeometry
{
    /// <summary>笔迹末端圆弧的细分段数（用于圆头端点）。</summary>
    private const int CapSegments = 8;

    /// <summary>
    /// 构建描边多边形。
    /// </summary>
    /// <param name="points">采样点（页面坐标）。</param>
    /// <param name="baseThickness">基础笔宽（pt）。</param>
    /// <param name="pressureEnabled">是否启用压感。禁用时按 0.5 倍基准压力处理。</param>
    /// <returns>按顺序排列的多边形顶点（页面坐标）。少于 2 个有效点时返回空。</returns>
    public static IReadOnlyList<(double X, double Y)> BuildRibbon(
        IReadOnlyList<StrokePoint> points,
        double baseThickness,
        bool pressureEnabled)
    {
        if (points is null || points.Count == 0) return Array.Empty<(double, double)>();
        if (baseThickness <= 0) baseThickness = 1.0;

        // 单个点：退化为一个圆。
        if (points.Count == 1)
        {
            var p = points[0];
            return BuildCircle(p.X, p.Y, HalfWidth(p, baseThickness, pressureEnabled));
        }

        // 两点：构造一根带圆头的短棒。
        if (points.Count == 2)
        {
            return BuildTwoPointSegment(points[0], points[1], baseThickness, pressureEnabled);
        }

        var left = new List<(double X, double Y)>(points.Count);
        var right = new List<(double X, double Y)>(points.Count);

        for (int i = 0; i < points.Count; i++)
        {
            var (nx, ny) = NormalAt(points, i);
            var hw = HalfWidth(points[i], baseThickness, pressureEnabled);
            left.Add((points[i].X + nx * hw, points[i].Y + ny * hw));
            right.Add((points[i].X - nx * hw, points[i].Y - ny * hw));
        }

        var result = new List<(double X, double Y)>(left.Count + right.Count + CapSegments * 2 + 2);
        result.AddRange(left);
        // 末端圆头：从最后一个左顶点绕到第一个右顶点。
        result.AddRange(ArcBetween(left[^1], right[^1], points[^1], CapSegments));
        result.AddRange(Enumerable.Reverse(right));
        // 起始圆头。
        result.AddRange(ArcBetween(right[0], left[0], points[0], CapSegments));
        return result;
    }

    private static double HalfWidth(StrokePoint p, double baseThickness, bool pressureEnabled)
    {
        // 压力归一化到 [0.2, 1.0] 范围，避免零宽。
        var factor = pressureEnabled
            ? 0.2 + 0.8 * Math.Clamp(p.Pressure, 0.0, 1.0)
            : 0.2 + 0.8 * 0.5;
        return baseThickness / 2.0 * factor;
    }

    private static (double X, double Y) NormalAt(IReadOnlyList<StrokePoint> points, int i)
    {
        // 用前后相邻点求切向；端点退化为单边差分。
        var a = points[Math.Max(0, i - 1)];
        var b = points[Math.Min(points.Count - 1, i + 1)];
        double dx = b.X - a.X, dy = b.Y - a.Y;
        var len = Math.Sqrt(dx * dx + dy * dy);
        if (len < 1e-9)
        {
            // 切向退化时使用固定方向，保证不产生 NaN。
            return (1.0, 0.0);
        }
        // 切向单位向量 (tx, ty) → 法向 (-ty, tx)。
        return (-dy / len, dx / len);
    }

    private static IReadOnlyList<(double X, double Y)> BuildTwoPointSegment(
        StrokePoint a, StrokePoint b, double baseThickness, bool pressureEnabled)
    {
        double dx = b.X - a.X, dy = b.Y - a.Y;
        var len = Math.Sqrt(dx * dx + dy * dy);
        double nx, ny;
        if (len < 1e-9) { nx = 1.0; ny = 0.0; }
        else { nx = -dy / len; ny = dx / len; }

        var hwa = HalfWidth(a, baseThickness, pressureEnabled);
        var hwb = HalfWidth(b, baseThickness, pressureEnabled);

        var leftA = (a.X + nx * hwa, a.Y + ny * hwa);
        var rightA = (a.X - nx * hwa, a.Y - ny * hwa);
        var leftB = (b.X + nx * hwb, b.Y + ny * hwb);
        var rightB = (b.X - nx * hwb, b.Y - ny * hwb);

        var result = new List<(double X, double Y)>();
        result.Add(leftA);
        result.Add(leftB);
        result.AddRange(ArcBetween(leftB, rightB, b, CapSegments));
        result.Add(rightB);
        result.Add(rightA);
        result.AddRange(ArcBetween(rightA, leftA, a, CapSegments));
        return result;
    }

    private static IReadOnlyList<(double X, double Y)> BuildCircle(double cx, double cy, double r)
    {
        var list = new List<(double X, double Y)>(CapSegments * 4);
        for (int i = 0; i < CapSegments * 4; i++)
        {
            var ang = Math.PI * 2.0 * i / (CapSegments * 4);
            list.Add((cx + Math.Cos(ang) * r, cy + Math.Sin(ang) * r));
        }
        return list;
    }

    /// <summary>从 from 顶点绕圆心 center 顺时针/逆时针插值到 to 顶点（用于圆头）。</summary>
    private static IReadOnlyList<(double X, double Y)> ArcBetween(
        (double X, double Y) from, (double X, double Y) to, StrokePoint center, int segments)
    {
        var a0 = Math.Atan2(from.Y - center.Y, from.X - center.X);
        var a1 = Math.Atan2(to.Y - center.Y, to.X - center.X);
        // 保证沿较短方向前进（多边形沿轮廓方向连贯）。
        var delta = a1 - a0;
        while (delta < 0) delta += Math.PI * 2;
        if (delta > Math.PI) delta -= Math.PI * 2;

        var list = new List<(double X, double Y)>(segments + 1);
        for (int i = 1; i <= segments; i++)
        {
            var t = (double)i / segments;
            var ang = a0 + delta * t;
            list.Add((center.X + Math.Cos(ang) * Distance(center, from), center.Y + Math.Sin(ang) * Distance(center, from)));
        }
        return list;
    }

    private static double Distance(StrokePoint c, (double X, double Y) p)
    {
        var dx = p.X - c.X;
        var dy = p.Y - c.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }
}
