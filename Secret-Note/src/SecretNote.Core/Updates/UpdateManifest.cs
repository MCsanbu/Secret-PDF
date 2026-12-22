namespace SecretNote.Core.Updates;

/// <summary>
/// 更新清单（Manifest）。字段与发布流程约定一致；
/// 示例值不得当作真实发布信息，真实构建时由 GitHub Actions 生成。
/// </summary>
public sealed class UpdateManifest
{
    public string Version { get; set; } = "0.0.0";
    public string Channel { get; set; } = nameof(Updates.UpdateChannel.Stable);
    public DateTimeOffset ReleaseDate { get; set; }
    public string MinimumSupportedVersion { get; set; } = "0.0.0";
    public string Platform { get; set; } = string.Empty;
    public string DownloadUrl { get; set; } = string.Empty;
    public string Sha256 { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public string ReleaseNotes { get; set; } = string.Empty;
    public bool Mandatory { get; set; }

    public bool TryGetVersion(out SemanticVersion version) => SemanticVersion.TryParse(Version, out version);
}
