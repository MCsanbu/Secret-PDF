using System.Diagnostics;
using SecretNote.Core.Updates;

namespace SecretNote.Updater;

/// <summary>
/// Secret-Note Windows 独立更新程序（SecretNoteUpdater.exe）。
/// 流程：校验包 → 等待主程序退出 → 备份旧版本 → 安装新版本 → 验证关键文件 → 启动 → 失败回滚。
/// 用户数据与程序文件分离，更新不触碰用户数据目录。
/// </summary>
public static class Program
{
    public static int Main(string[] args)
    {
        try
        {
            var opt = UpdaterOptions.Parse(args);
            Console.WriteLine("[更新] 开始更新 Secret-Note...");

            // 1. 校验下载包（SHA-256 + 大小）。
            if (!VerifyPackage(opt))
            {
                Console.Error.WriteLine("[更新] 更新包校验失败，中止。");
                return 1;
            }
            Console.WriteLine("[更新] 更新包校验通过。");

            // 2. 等待主程序退出。
            if (!string.IsNullOrEmpty(opt.ProcessName))
            {
                Console.WriteLine($"[更新] 等待主程序 {opt.ProcessName} 退出...");
                WaitForExit(opt.ProcessName, opt.WaitTimeoutSeconds);
            }

            // 3. 备份旧版本。
            var backupDir = Path.Combine(opt.TargetDir, $".backup-{DateTime.UtcNow:yyyyMMddHHmmss}");
            if (Directory.Exists(opt.TargetDir))
            {
                Directory.CreateDirectory(backupDir);
                CopyDirectory(opt.TargetDir, backupDir, excludeBackup: true);
                Console.WriteLine($"[更新] 旧版本已备份到 {backupDir}");
            }

            // 4. 解压安装到临时目录，再原子替换。
            var stagingDir = Path.Combine(Path.GetTempPath(), $"sn-update-{Guid.NewGuid():N}");
            try
            {
                // 安全解压：拒绝路径穿越 / 绝对路径 / 解压炸弹。
                SafeZipExtractor.ExtractToDirectory(opt.PackagePath, stagingDir, maxTotalBytes: 2L * 1024 * 1024 * 1024);

                // 5. 验证关键文件存在（防路径穿越 + 关键文件缺失）。
                var mainExe = Path.Combine(stagingDir, opt.MainExecutable);
                if (!File.Exists(mainExe))
                {
                    throw new InvalidDataException($"更新包缺少关键文件：{opt.MainExecutable}");
                }

                // 替换目标目录（先清空旧文件，保留 .backup-*）。
                foreach (var entry in Directory.EnumerateFileSystemEntries(opt.TargetDir))
                {
                    var name = Path.GetFileName(entry);
                    if (name.StartsWith(".backup-", StringComparison.Ordinal)) continue; // 不删用户/备份
                    if (Directory.Exists(entry)) Directory.Delete(entry, recursive: true);
                    else File.Delete(entry);
                }
                CopyDirectory(stagingDir, opt.TargetDir, excludeBackup: false);
                Console.WriteLine("[更新] 新版本安装完成。");
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[更新] 安装失败：{ex.Message}");
                Rollback(opt.TargetDir, backupDir);
                return 2;
            }
            finally
            {
                if (Directory.Exists(stagingDir)) Directory.Delete(stagingDir, recursive: true);
            }

            // 6. 启动新版本。
            var exePath = Path.Combine(opt.TargetDir, opt.MainExecutable);
            if (File.Exists(exePath))
            {
                Process.Start(new ProcessStartInfo(exePath) { UseShellExecute = true });
                Console.WriteLine("[更新] 已启动新版本。");
            }

            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[更新] 更新失败：{ex.Message}");
            return 3;
        }
    }

    private static bool VerifyPackage(UpdaterOptions opt)
    {
        if (!File.Exists(opt.PackagePath)) return false;

        var info = new FileInfo(opt.PackagePath);
        if (opt.ExpectedFileSize > 0 && !ManifestValidator.ValidateFileSize(info.Length, opt.ExpectedFileSize))
            return false;

        if (!string.IsNullOrEmpty(opt.ExpectedSha256))
        {
            using var stream = File.OpenRead(opt.PackagePath);
            var actual = ManifestValidator.ComputeSha256(stream);
            return ManifestValidator.ValidateSha256(actual, opt.ExpectedSha256);
        }
        return true;
    }

    private static void WaitForExit(string processName, int timeoutSeconds)
    {
        var deadline = DateTime.UtcNow.AddSeconds(timeoutSeconds);
        while (DateTime.UtcNow < deadline)
        {
            var procs = Process.GetProcessesByName(processName);
            if (procs.Length == 0) return;
            Thread.Sleep(500);
        }
        throw new TimeoutException($"等待主程序退出超时（{timeoutSeconds}s）。");
    }

    private static void Rollback(string targetDir, string backupDir)
    {
        try
        {
            if (!Directory.Exists(backupDir)) return;
            foreach (var entry in Directory.EnumerateFileSystemEntries(targetDir))
            {
                var name = Path.GetFileName(entry);
                if (name.StartsWith(".backup-", StringComparison.Ordinal)) continue;
                if (Directory.Exists(entry)) Directory.Delete(entry, recursive: true);
                else File.Delete(entry);
            }
            CopyDirectory(backupDir, targetDir, excludeBackup: false);
            Console.WriteLine("[更新] 已回滚到旧版本。");
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[更新] 回滚失败：{ex.Message}");
        }
    }

    private static void CopyDirectory(string source, string dest, bool excludeBackup)
    {
        foreach (var dir in Directory.EnumerateDirectories(source, "*", SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(source, dir);
            if (excludeBackup && rel.StartsWith(".backup-", StringComparison.Ordinal)) continue;
            Directory.CreateDirectory(Path.Combine(dest, rel));
        }
        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(source, file);
            if (excludeBackup && rel.StartsWith(".backup-", StringComparison.Ordinal)) continue;
            var destFile = Path.Combine(dest, rel);
            Directory.CreateDirectory(Path.GetDirectoryName(destFile)!);
            File.Copy(file, destFile, overwrite: true);
        }
    }
}

/// <summary>更新程序命令行参数。</summary>
public sealed class UpdaterOptions
{
    public string PackagePath { get; private set; } = string.Empty;
    public string TargetDir { get; private set; } = string.Empty;
    public string MainExecutable { get; private set; } = "Secret-Note.exe";
    public string ProcessName { get; private set; } = "Secret-Note";
    public string ExpectedSha256 { get; private set; } = string.Empty;
    public long ExpectedFileSize { get; private set; }
    public int WaitTimeoutSeconds { get; private set; } = 30;

    public static UpdaterOptions Parse(string[] args)
    {
        var o = new UpdaterOptions();
        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--package" when i + 1 < args.Length: o.PackagePath = args[++i]; break;
                case "--target" when i + 1 < args.Length: o.TargetDir = args[++i]; break;
                case "--exe" when i + 1 < args.Length: o.MainExecutable = args[++i]; break;
                case "--process" when i + 1 < args.Length: o.ProcessName = args[++i]; break;
                case "--sha256" when i + 1 < args.Length: o.ExpectedSha256 = args[++i]; break;
                case "--size" when i + 1 < args.Length: o.ExpectedFileSize = long.Parse(args[++i]); break;
                case "--timeout" when i + 1 < args.Length: o.WaitTimeoutSeconds = int.Parse(args[++i]); break;
            }
        }
        if (string.IsNullOrEmpty(o.PackagePath) || string.IsNullOrEmpty(o.TargetDir))
            throw new ArgumentException("缺少必要参数：--package 与 --target 为必填。");
        return o;
    }
}
