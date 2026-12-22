using SecretNote.Core.Drawing;
using SecretNote.Core.Notes;
using SecretNote.Core.Updates;

namespace SecretNote.Core.Settings;

/// <summary>应用设置根对象（分组）。持久化为 JSON。</summary>
public sealed class AppSettings
{
    public AppearanceSettings Appearance { get; set; } = new();
    public WritingSettings Writing { get; set; } = new();
    public DocumentSettings Document { get; set; } = new();
    public NoteSettings Notes { get; set; } = new();
    public AISettings AI { get; set; } = new();
    public UpdateSettings Updates { get; set; } = new();
}

public sealed class AppearanceSettings
{
    public ThemeMode Theme { get; set; } = ThemeMode.System;
    public string FontFamily { get; set; } = string.Empty; // 空 = 系统默认
    public double FontSize { get; set; } = 0;              // 0 = 系统默认
    public RibbonDisplay RibbonDisplay { get; set; } = RibbonDisplay.Auto;
    public PenBoxPosition PenBoxPosition { get; set; } = PenBoxPosition.Right;
    public bool AnimationsEnabled { get; set; } = true;
}

public sealed class WritingSettings
{
    public ToolType DefaultTool { get; set; } = ToolType.Pen;
    public uint DefaultColorArgb { get; set; } = 0xFF242B34;
    public double DefaultThickness { get; set; } = 3.0;
    public double DefaultOpacity { get; set; } = 1.0;
    public bool PressureEnabled { get; set; } = true;
    public bool PalmRejection { get; set; } = true;
    public FingerMode FingerMode { get; set; } = FingerMode.PanCanvas;
    public EraserMode EraserMode { get; set; } = EraserMode.PartialErase;
}

public sealed class DocumentSettings
{
    public double DefaultZoom { get; set; } = 1.0;
    public PageDisplayMode PageDisplayMode { get; set; } = PageDisplayMode.Continuous;
    public int RecentFileCount { get; set; } = 10;
    public bool AutoRecovery { get; set; } = true;
    public AnnotationSaveMode AnnotationSaveMode { get; set; } = AnnotationSaveMode.Sidecar;
    public string LibreOfficePath { get; set; } = string.Empty; // 空 = 自动探测
}

public sealed class NoteSettings
{
    public string SaveLocation { get; set; } = string.Empty; // 空 = 默认（文档旁/用户目录）
    public NoteLifecycle Lifecycle { get; set; } = NoteLifecycle.Keep;
    public int AutoCleanupDays { get; set; } = 7;
}

public sealed class AISettings
{
    public AIMode Mode { get; set; } = AIMode.Disabled;
    public bool AllowUpload { get; set; } = false; // 是否允许把内容发送到云端
    public string ApiBaseUrl { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty; // 敏感信息，保存时建议加密/系统凭据
}

public sealed class UpdateSettings
{
    public bool AutoCheck { get; set; } = true;
    public bool AutoDownload { get; set; } = false;
    public UpdateChannel Channel { get; set; } = UpdateChannel.Stable;
    public string UpdateOwner { get; set; } = "MCsanbu";
    public string UpdateRepository { get; set; } = "Secret-Note";
}
