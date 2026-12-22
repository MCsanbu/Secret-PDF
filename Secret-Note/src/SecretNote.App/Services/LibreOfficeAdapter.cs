using System.Diagnostics;

namespace SecretNote.App.Services;

/// <summary>
/// LibreOffice 命令行集成：通过独立 `soffice` 进程做文档格式转换（Office → PDF）。
/// 正确管理进程生命周期、超时与残留进程清理；转换结果交给 PDF 渲染管线。
/// </summary>
public sealed class LibreOfficeAdapter
{
    public string? ExecutablePath { get; }
    public bool IsAvailable => ExecutablePath is not null;

    private LibreOfficeAdapter(string? executablePath) => ExecutablePath = executablePath;

    /// <summary>在系统 PATH 与常见安装位置探测 soffice / libreoffice。</summary>
    public static LibreOfficeAdapter Detect()
    {
        foreach (var name in new[] { "soffice", "libreoffice" })
        {
            var full = FindInPath(name);
            if (full is not null) return new LibreOfficeAdapter(full);
        }

        // 常见安装位置（Windows / Linux / macOS）
        foreach (var candidate in new[]
                 {
                     "/usr/bin/soffice",
                     "/usr/bin/libreoffice",
                     "/snap/bin/libreoffice",
                     @"C:\Program Files\LibreOffice\program\soffice.exe",
                     "/Applications/LibreOffice.app/Contents/MacOS/soffice",
                 })
        {
            if (File.Exists(candidate)) return new LibreOfficeAdapter(candidate);
        }

        return new LibreOfficeAdapter(null);
    }

    /// <summary>把 Office 文档转换为 PDF。返回输出 PDF 路径；失败抛出异常。</summary>
    public async Task<string> ConvertToPdfAsync(string inputPath, string outputDirectory, CancellationToken ct = default)
    {
        if (ExecutablePath is null)
            throw new InvalidOperationException("未找到 LibreOffice。请安装 LibreOffice 或在设置中指定其路径。");

        Directory.CreateDirectory(outputDirectory);

        var psi = new ProcessStartInfo
        {
            FileName = ExecutablePath,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        psi.ArgumentList.Add("--headless");
        psi.ArgumentList.Add("--convert-to");
        psi.ArgumentList.Add("pdf");
        psi.ArgumentList.Add("--outdir");
        psi.ArgumentList.Add(outputDirectory);
        psi.ArgumentList.Add(inputPath);

        using var process = new Process { StartInfo = psi };
        try
        {
            if (!process.Start())
                throw new InvalidOperationException("无法启动 LibreOffice 进程。");

            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(TimeSpan.FromMinutes(3)); // 大型文档转换超时

            await process.WaitForExitAsync(timeoutCts.Token).ConfigureAwait(false);
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                throw new TimeoutException("LibreOffice 转换超时。");
            }

            if (process.ExitCode != 0)
            {
                var err = await process.StandardError.ReadToEndAsync().ConfigureAwait(false);
                throw new InvalidOperationException($"LibreOffice 转换失败（退出码 {process.ExitCode}）：{err.Trim()}");
            }

            var outputName = System.IO.Path.GetFileNameWithoutExtension(inputPath) + ".pdf";
            var outputPath = System.IO.Path.Combine(outputDirectory, outputName);
            return File.Exists(outputPath)
                ? outputPath
                : throw new InvalidOperationException("LibreOffice 未生成预期输出文件。");
        }
        finally
        {
            // 避免残留进程：确保已退出。
            if (!process.HasExited)
            {
                try { process.Kill(entireProcessTree: true); } catch { /* 忽略清理失败 */ }
            }
        }
    }

    private static string? FindInPath(string name)
    {
        var pathVar = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
        foreach (var dir in pathVar.Split(System.IO.Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            var full = System.IO.Path.Combine(dir, name);
            if (File.Exists(full)) return full;
            var withExt = full + ".exe";
            if (File.Exists(withExt)) return withExt;
        }
        return null;
    }
}
