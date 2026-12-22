using SecretNote.Core.Drawing;

namespace SecretNote.Core.Annotations;

/// <summary>某文档的批注集合：维护批注列表、Id 索引与空间索引，供命中测试与绘制使用。</summary>
public sealed class AnnotationLayer
{
    private readonly List<Annotation> _annotations = new();
    private readonly Dictionary<string, Annotation> _byId = new(StringComparer.Ordinal);
    private readonly SpatialIndex _index = new();

    public IReadOnlyList<Annotation> Items => _annotations;
    public int Count => _annotations.Count;

    public void Add(Annotation annotation)
    {
        ArgumentNullException.ThrowIfNull(annotation);
        if (_byId.ContainsKey(annotation.Id))
            throw new InvalidOperationException($"批注 Id 重复：{annotation.Id}");
        _annotations.Add(annotation);
        _byId[annotation.Id] = annotation;
        Index(annotation);
    }

    public bool Remove(string id)
    {
        if (!_byId.TryGetValue(id, out var a)) return false;
        _index.Remove(id);
        _byId.Remove(id);
        _annotations.Remove(a);
        return true;
    }

    public Annotation? Find(string id) => _byId.TryGetValue(id, out var a) ? a : null;

    public IEnumerable<Annotation> OnPage(int pageIndex)
    {
        foreach (var a in _annotations)
            if (a.PageIndex == pageIndex) yield return a;
    }

    /// <summary>返回与指定矩形（页面坐标）可能相交的批注 Id。</summary>
    public IEnumerable<string> Query(double minX, double minY, double maxX, double maxY)
        => _index.Query(minX, minY, maxX, maxY);

    public void Clear()
    {
        _annotations.Clear();
        _byId.Clear();
        _index.Clear();
    }

    private void Index(Annotation a)
    {
        var (minX, minY, maxX, maxY) = a.GetBounds();
        if (maxX > minX || maxY > minY) _index.Insert(a.Id, minX, minY, maxX, maxY);
    }
}
