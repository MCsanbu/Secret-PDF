namespace SecretNote.Core.AI;

/// <summary>AI 提供方抽象：本地模型与云端模型统一接口。</summary>
public interface IAIProvider
{
    string Id { get; }
    string DisplayName { get; }
    bool IsLocal { get; }
    bool RequiresNetwork { get; }

    /// <summary>声明支持的能力（不含未实现的能力）。</summary>
    IReadOnlyList<AIFeature> SupportedFeatures { get; }

    /// <summary>调用 AI。输入为待处理内容（文本或已识别的文本），返回结果文本。</summary>
    Task<string> InvokeAsync(AIFeature feature, string input, CancellationToken ct = default);
}
