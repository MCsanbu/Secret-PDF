namespace SecretNote.Core.Documents;

/// <summary>
/// 文档管理器：注册格式适配器、按扩展名分发、打开文档会话。
/// 所有格式（PDF / 图片 / Office）通过统一接口接入。
/// </summary>
public sealed class DocumentManager
{
    private readonly List<IDocumentAdapter> _adapters = new();

    public IReadOnlyList<IDocumentAdapter> Adapters => _adapters;

    public RecentFiles RecentFiles { get; } = new(capacity: 10);

    public void RegisterAdapter(IDocumentAdapter adapter)
    {
        ArgumentNullException.ThrowIfNull(adapter);
        if (!_adapters.Contains(adapter)) _adapters.Add(adapter);
    }

    public IDocumentAdapter? FindAdapter(string filePath)
    {
        var ext = System.IO.Path.GetExtension(filePath).ToLowerInvariant();
        return _adapters.FirstOrDefault(a => a.Extensions.Contains(ext));
    }

    public bool IsSupported(string filePath) => FindAdapter(filePath) is not null;

    /// <summary>打开文档，返回会话（含页面信息与空批注层）。批注恢复由调用方负责。</summary>
    public async Task<DocumentSession> OpenAsync(string filePath, CancellationToken ct = default)
    {
        var adapter = FindAdapter(filePath)
            ?? throw new NotSupportedException($"不支持的文件格式：{System.IO.Path.GetExtension(filePath)}");

        var info = await adapter.ProbeAsync(filePath, ct).ConfigureAwait(false);
        var pages = await adapter.LoadPagesAsync(filePath, ct).ConfigureAwait(false);
        return new DocumentSession(info) { Pages = pages };
    }
}
