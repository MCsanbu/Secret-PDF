using System.Security.Cryptography;

namespace SecretNote.Core.Updates;

/// <summary>更新校验：渠道/平台/版本/大小/SHA-256。不能仅凭 HTTPS 下载地址就认为文件可信。</summary>
public static class ManifestValidator
{
    public static bool MatchesChannel(UpdateManifest manifest, UpdateChannel channel)
        => string.Equals(manifest.Channel, channel.ToString(), StringComparison.OrdinalIgnoreCase);

    public static bool MatchesPlatform(UpdateManifest manifest, string platform)
        => string.Equals(manifest.Platform, platform, StringComparison.OrdinalIgnoreCase);

    /// <summary>候选版本是否高于当前版本。当前版本无法解析时保守返回 false。</summary>
    public static bool IsNewer(UpdateManifest manifest, string currentVersion)
    {
        if (!manifest.TryGetVersion(out var candidate)) return false;
        return SemanticVersion.TryParse(currentVersion, out var current) && candidate > current;
    }

    /// <summary>是否满足最低支持版本（候选版本 &gt;= 最低版本）。</summary>
    public static bool MeetsMinimum(UpdateManifest manifest, string currentVersion)
    {
        if (!SemanticVersion.TryParse(manifest.MinimumSupportedVersion, out var min)) return true;
        if (!SemanticVersion.TryParse(currentVersion, out var current)) return false;
        return current >= min;
    }

    public static bool ValidateFileSize(long actualSize, long expectedSize)
        => expectedSize > 0 && actualSize == expectedSize;

    public static string ComputeSha256(Stream stream)
    {
        using var sha = SHA256.Create();
        return Convert.ToHexString(sha.ComputeHash(stream)).ToLowerInvariant();
    }

    public static string ComputeSha256(byte[] data)
    {
        using var sha = SHA256.Create();
        return Convert.ToHexString(sha.ComputeHash(data)).ToLowerInvariant();
    }

    public static bool ValidateSha256(string actualSha256, string expectedSha256)
    {
        if (string.IsNullOrWhiteSpace(expectedSha256)) return false;
        return string.Equals(actualSha256.Trim(), expectedSha256.Trim(), StringComparison.OrdinalIgnoreCase);
    }
}
