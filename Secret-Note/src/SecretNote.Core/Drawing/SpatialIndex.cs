namespace SecretNote.Core.Drawing;

/// <summary>
/// 网格空间索引：把笔迹按包围盒登记到均匀网格，供橡皮擦命中测试快速定位，
/// 避免对全部笔迹做线性扫描。
/// </summary>
public sealed class SpatialIndex
{
    private readonly Dictionary<long, HashSet<string>> _cells = new();
    private readonly Dictionary<string, (double MinX, double MinY, double MaxX, double MaxY)> _bounds = new();
    private readonly double _cellSize;

    public SpatialIndex(double cellSize = 128.0)
    {
        _cellSize = cellSize <= 0 ? 128.0 : cellSize;
    }

    public void Insert(string id, double minX, double minY, double maxX, double maxY)
    {
        _bounds[id] = (minX, minY, maxX, maxY);
        foreach (var cell in CellsFor(minX, minY, maxX, maxY))
        {
            if (!_cells.TryGetValue(cell, out var set)) _cells[cell] = set = new HashSet<string>();
            set.Add(id);
        }
    }

    public void Remove(string id)
    {
        if (!_bounds.TryGetValue(id, out var b)) return;
        foreach (var cell in CellsFor(b.MinX, b.MinY, b.MaxX, b.MaxY))
        {
            if (_cells.TryGetValue(cell, out var set))
            {
                set.Remove(id);
                if (set.Count == 0) _cells.Remove(cell);
            }
        }
        _bounds.Remove(id);
    }

    public void Clear()
    {
        _cells.Clear();
        _bounds.Clear();
    }

    /// <summary>返回与给定矩形区域可能相交的笔迹 id（不保证精确相交）。</summary>
    public IEnumerable<string> Query(double minX, double minY, double maxX, double maxY)
    {
        var seen = new HashSet<string>();
        foreach (var cell in CellsFor(minX, minY, maxX, maxY))
        {
            if (!_cells.TryGetValue(cell, out var set)) continue;
            foreach (var id in set) seen.Add(id);
        }
        return seen;
    }

    private IEnumerable<long> CellsFor(double minX, double minY, double maxX, double maxY)
    {
        int x0 = (int)Math.Floor(minX / _cellSize);
        int y0 = (int)Math.Floor(minY / _cellSize);
        int x1 = (int)Math.Floor(maxX / _cellSize);
        int y1 = (int)Math.Floor(maxY / _cellSize);
        for (int x = x0; x <= x1; x++)
            for (int y = y0; y <= y1; y++)
                yield return Hash(x, y);
    }

    private static long Hash(int x, int y)
    {
        unchecked
        {
            return ((long)x << 32) ^ (uint)y;
        }
    }
}
