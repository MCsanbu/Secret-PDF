using System.IO.Compression;
using System.Text;
using SecretNote.Core.Updates;
using Xunit;

namespace SecretNote.Tests;

public class SafeZipExtractorTests
{
    private static string MakeZip(params (string Name, string Content)[] entries)
    {
        var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"snzip-{Guid.NewGuid():N}.zip");
        using (var fs = File.Create(path))
        using (var zip = new ZipArchive(fs, ZipArchiveMode.Create))
        {
            foreach (var (name, content) in entries)
            {
                var e = zip.CreateEntry(name);
                using var w = new StreamWriter(e.Open(), new UTF8Encoding(false));
                w.Write(content);
            }
        }
        return path;
    }

    [Fact]
    public void Extract_NormalEntries_Succeeds()
    {
        var zip = MakeZip(("a.txt", "hello"), ("sub/b.txt", "world"));
        var dest = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"snout-{Guid.NewGuid():N}");
        try
        {
            var result = SafeZipExtractor.ExtractToDirectory(zip, dest);
            Assert.Equal(2, result.FileCount);
            Assert.True(File.Exists(System.IO.Path.Combine(dest, "a.txt")));
            Assert.True(File.Exists(System.IO.Path.Combine(dest, "sub", "b.txt")));
        }
        finally
        {
            File.Delete(zip);
            if (Directory.Exists(dest)) Directory.Delete(dest, true);
        }
    }

    [Fact]
    public void Extract_PathTraversal_Throws()
    {
        var zip = MakeZip(("safe.txt", "ok"), ("../evil.txt", "bad"));
        var dest = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"snout-{Guid.NewGuid():N}");
        try
        {
            Assert.ThrowsAny<InvalidDataException>(() => SafeZipExtractor.ExtractToDirectory(zip, dest));
            // 目标目录外不应产生文件。
            Assert.False(File.Exists(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(dest)!, "evil.txt")));
        }
        finally
        {
            File.Delete(zip);
            if (Directory.Exists(dest)) Directory.Delete(dest, true);
        }
    }

    [Fact]
    public void Extract_AbsolutePath_Throws()
    {
        var zip = MakeZip(("/tmp/evil.txt", "bad"));
        var dest = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"snout-{Guid.NewGuid():N}");
        try
        {
            Assert.ThrowsAny<InvalidDataException>(() => SafeZipExtractor.ExtractToDirectory(zip, dest));
        }
        finally
        {
            File.Delete(zip);
            if (Directory.Exists(dest)) Directory.Delete(dest, true);
        }
    }
}
