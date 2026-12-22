using System.Text;
using SecretNote.Core.Updates;
using Xunit;

namespace SecretNote.Tests;

public class UpdateTests
{
    [Theory]
    [InlineData("1.0.0", 1, 0, 0)]
    [InlineData("v2.3.4", 2, 3, 4)]
    [InlineData("0.1.0-beta.1", 0, 1, 0)]
    [InlineData("1.2", 1, 2, 0)]
    public void SemanticVersion_Parses(string input, int major, int minor, int patch)
    {
        Assert.True(SemanticVersion.TryParse(input, out var v));
        Assert.Equal(major, v.Major);
        Assert.Equal(minor, v.Minor);
        Assert.Equal(patch, v.Patch);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("")]
    [InlineData(null)]
    public void SemanticVersion_Invalid_ReturnsFalse(string? input)
    {
        Assert.False(SemanticVersion.TryParse(input, out _));
    }

    [Fact]
    public void SemanticVersion_ComparesAndOrders()
    {
        Assert.True(SemanticVersion.TryParse("1.0.0", out var a));
        Assert.True(SemanticVersion.TryParse("1.0.1", out var b));
        Assert.True(SemanticVersion.TryParse("2.0.0", out var c));
        Assert.True(SemanticVersion.TryParse("2.0.0-beta", out var d));

        Assert.True(a < b);
        Assert.True(b < c);
        Assert.True(d < c); // 预发布低于正式版
        Assert.Equal("1.0.0", a.ToString());
    }

    [Fact]
    public void ManifestValidator_IsNewer_And_ChannelPlatform()
    {
        var m = new UpdateManifest { Version = "1.1.0", Channel = "Stable", Platform = UpdatePlatform.WindowsX64 };
        Assert.True(ManifestValidator.IsNewer(m, "1.0.0"));
        Assert.False(ManifestValidator.IsNewer(m, "1.1.0"));
        Assert.True(ManifestValidator.MatchesChannel(m, UpdateChannel.Stable));
        Assert.False(ManifestValidator.MatchesChannel(m, UpdateChannel.Beta));
        Assert.True(ManifestValidator.MatchesPlatform(m, UpdatePlatform.WindowsX64));
        Assert.False(ManifestValidator.MatchesPlatform(m, UpdatePlatform.LinuxX64));
    }

    [Fact]
    public void Sha256_ComputesAndValidates()
    {
        var data = Encoding.UTF8.GetBytes("Secret-Note");
        var hash = ManifestValidator.ComputeSha256(data);
        Assert.Equal(64, hash.Length);
        Assert.True(ManifestValidator.ValidateSha256(hash, hash.ToUpperInvariant()));
        Assert.False(ManifestValidator.ValidateSha256(hash, new string('0', 64)));
    }

    [Fact]
    public void FileSize_Validation()
    {
        Assert.True(ManifestValidator.ValidateFileSize(1024, 1024));
        Assert.False(ManifestValidator.ValidateFileSize(1024, 2048));
        Assert.False(ManifestValidator.ValidateFileSize(1024, 0));
    }
}
