namespace SecretNote.Core.AI;

/// <summary>AI 服务：注册与调度多个提供方。未注册/不支持的能力应明确失败，而不是假装成功。</summary>
public sealed class AIService
{
    private readonly Dictionary<string, IAIProvider> _providers = new(StringComparer.Ordinal);

    public IReadOnlyList<IAIProvider> Providers => _providers.Values.ToList();

    public void Register(IAIProvider provider)
    {
        ArgumentNullException.ThrowIfNull(provider);
        _providers[provider.Id] = provider;
    }

    public IAIProvider? Find(string id) => _providers.TryGetValue(id, out var p) ? p : null;

    public async Task<string> InvokeAsync(string providerId, AIFeature feature, string input, CancellationToken ct = default)
    {
        var provider = Find(providerId) ?? throw new InvalidOperationException($"未找到 AI 提供方：{providerId}");
        if (!provider.SupportedFeatures.Contains(feature))
            throw new NotSupportedException($"提供方 {provider.DisplayName} 不支持能力 {feature}。");
        return await provider.InvokeAsync(feature, input, ct).ConfigureAwait(false);
    }
}
