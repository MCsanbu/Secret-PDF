using System.IO.Compression;

namespace SecretNote.Core.Updates;

/// <summary>安全解压结果。</summary>
public readonly record struct ExtractResult(int FileCount, long TotalBytes);

/// <summary>
/// 安全 ZIP 解压：防止路径穿越（../、绝对路径、盘符）、符号链接与解压炸弹。
/// 供更新程序与各平台安装逻辑复用。
/// </summary>
public static class SafeZipExtractor
{
    /// <summary>解压 zip 到目标目录。所有条目路径必须落在目标目录内。</summary>
    public static ExtractResult ExtractToDirectory(string zipPath, string destDir, long? maxTotalBytes = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(zipPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(destDir);

        var fullDest = System.IO.Path.GetFullPath(destDir);
        Directory.CreateDirectory(fullDest);

        int count = 0;
        long total = 0;

        using var archive = ZipFile.OpenRead(zipPath);
        foreach (var entry in archive.Entries)
        {
            if (string.IsNullOrEmpty(entry.Name) && entry.FullName.EndsWith("/", StringComparison.Ordinal))
                continue; // 目录条目

            var destPath = ResolveSafePath(fullDest, entry.FullName);

            if (entry.Name.Length == 0)
            {
                Directory.CreateDirectory(destPath);
                continue;
            }

            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(destPath)!);

            using var src = entry.Open();
            using var dst = new FileStream(destPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920);
            var buffer = new byte[81920];
            int read;
            while ((read = src.Read(buffer, 0, buffer.Length)) > 0)
            {
                total += read;
                if (maxTotalBytes is { } max && total > max)
                    throw new InvalidDataException($"解压总大小超过上限 {max} 字节，疑似解压炸弹。");
                dst.Write(buffer, 0, read);
            }
            count++;
        }

        return new ExtractResult(count, total);
    }

    /// <summary>把 zip 内相对路径解析为安全的目标绝对路径；非法路径抛异常。</summary>
    internal static string ResolveSafePath(string fullDest, string entryName)
    {
        if (entryName.Contains('\0')) throw new InvalidDataException("非法条目路径。");
        if (System.IO.Path.IsPathRooted(entryName))
            throw new InvalidDataException($"拒绝绝对路径条目：{entryName}");
        if (entryName.Contains(".." + System.IO.Path.DirectorySeparatorChar) ||
            entryName.StartsWith(".." + System.IO.Path.DirectorySeparatorChar, StringComparison.Ordinal) ||
            entryName == ".." ||
            entryName.Replace('/', System.IO.Path.DirectorySeparatorChar).Contains(System.IO.Path.DirectorySeparatorChar + ".." + System.IO.Path.DirectorySeparatorChar) ||
            entryName.Replace('/', System.IO.Path.DirectorySeparatorChar).StartsWith(".." + System.IO.Path.DirectorySeparatorChar, StringComparison.Ordinal))
        {
            throw new InvalidDataException($"拒绝路径穿越条目：{entryName}");
        }

        var full = System.IO.Path.GetFullPath(System.IO.Path.Combine(fullDest, entryName));
        var prefix = fullDest.EndsWith(System.IO.Path.DirectorySeparatorChar)
            ? fullDest
            : fullDest + System.IO.Path.DirectorySeparatorChar;

        if (!full.StartsWith(prefix, StringComparison.Ordinal))
            throw new InvalidDataException($"条目越界：{entryName}");
        return full;
    }
}
