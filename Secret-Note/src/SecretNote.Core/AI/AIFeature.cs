namespace SecretNote.Core.AI;

/// <summary>AI 能力（候选方向，仅实现有真实处理能力的功能，不得堆砌空壳）。</summary>
public enum AIFeature
{
    /// <summary>文档摘要。</summary>
    Summarize = 0,
    /// <summary>选中文本解释。</summary>
    ExplainSelection = 1,
    /// <summary>手写内容识别（OCR）。</summary>
    HandwritingRecognition = 2,
    /// <summary>笔记整理。</summary>
    NoteOrganize = 3,
}

/// <summary>
/// AI 能力说明：某项功能需要本地还是云端、是否联网、是否上传用户数据。
/// 供 UI 与隐私提示使用。
/// </summary>
public sealed record AIFeatureCapability(
    AIFeature Feature,
    bool RequiresNetwork,
    bool UploadsUserData,
    bool LocalOnly);
