namespace SecretNote.Core.Updates;

/// <summary>更新渠道。</summary>
public enum UpdateChannel
{
    Stable = 0,
    Beta = 1,
}

/// <summary>目标平台标识（与 Manifest 的 platform 字段对应）。</summary>
public static class UpdatePlatform
{
    public const string WindowsX64 = "Windows-x64";
    public const string LinuxX64 = "Linux-x64";
    public const string Android = "Android";
    public const string IPadOS = "iPadOS";
}
