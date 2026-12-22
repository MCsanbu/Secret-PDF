using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;

namespace SecretNote.Core.Updates;

/// <summary>下载进度快照。</summary>
public readonly record struct DownloadProgress(long BytesReceived, long? TotalBytes, double BytesPerSecond)
{
    public double? Percent => TotalBytes is { } t && t > 0 ? BytesReceived * 100.0 / t : null;
}

/// <summary>
/// 更新下载器：后台下载、进度/速度/取消、断点续传、SHA-256 与大小校验。
/// 网络相关实现放在共享核心层，供各平台复用；不阻塞 UI。
/// </summary>
public sealed class UpdateDownloader : IDisposable
{
    private readonly HttpClient _http;

    public UpdateDownloader(HttpClient? http = null)
    {
        _http = http ?? new HttpClient();
        _http.Timeout = TimeSpan.FromMinutes(15);
    }

    /// <summary>
    /// 下载文件到 <paramref name="destPath"/>。支持断点续传与 SHA-256 校验。
    /// </summary>
    public async Task DownloadAsync(
        string url,
        string destPath,
        long? expectedSize = null,
        string? expectedSha256 = null,
        bool allowResume = true,
        IProgress<DownloadProgress>? progress = null,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(url);
        ArgumentException.ThrowIfNullOrWhiteSpace(destPath);

        var dir = System.IO.Path.GetDirectoryName(destPath);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

        var tempPath = destPath + ".part";

        // 尝试续传。
        if (allowResume && File.Exists(tempPath))
        {
            var existing = new FileInfo(tempPath).Length;
            if (existing > 0)
            {
                using var resumeReq = new HttpRequestMessage(HttpMethod.Get, url);
                resumeReq.Headers.Range = new RangeHeaderValue(existing, null);
                using var resumeResp = await _http.SendAsync(resumeReq, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);

                if (resumeResp.StatusCode == HttpStatusCode.PartialContent)
                {
                    await WriteBodyAsync(resumeResp, tempPath, existing, expectedSize, progress, ct).ConfigureAwait(false);
                    Finish(tempPath, destPath, expectedSize, expectedSha256);
                    return;
                }

                // 服务器不支持续传：清掉残留片段，从头下载。
                File.Delete(tempPath);
            }
        }

        // 全量下载。
        using var req = new HttpRequestMessage(HttpMethod.Get, url);
        using var resp = await _http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
        await WriteBodyAsync(resp, tempPath, 0, expectedSize, progress, ct).ConfigureAwait(false);
        Finish(tempPath, destPath, expectedSize, expectedSha256);
    }

    private static void Finish(string tempPath, string destPath, long? expectedSize, string? expectedSha256)
    {
        var info = new FileInfo(tempPath);
        if (expectedSize is { } es && es > 0 && info.Length != es)
            throw new InvalidDataException($"下载文件大小 {info.Length} 与预期 {es} 不符。");

        if (!string.IsNullOrWhiteSpace(expectedSha256))
        {
            using var stream = File.OpenRead(tempPath);
            var actual = ManifestValidator.ComputeSha256(stream);
            if (!ManifestValidator.ValidateSha256(actual, expectedSha256))
                throw new InvalidDataException($"SHA-256 校验失败：期望 {expectedSha256}，实际 {actual}。");
        }

        // 原子落盘。
        File.Move(tempPath, destPath, overwrite: true);
    }

    private static async Task WriteBodyAsync(
        HttpResponseMessage response,
        string tempPath,
        long startOffset,
        long? expectedSize,
        IProgress<DownloadProgress>? progress,
        CancellationToken ct)
    {
        response.EnsureSuccessStatusCode();
        var total = expectedSize;
        if (total is null && response.Content.Headers.ContentLength is { } cl && cl > 0)
            total = cl + startOffset;

        await using var src = await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
        var mode = startOffset > 0 ? FileMode.Append : FileMode.Create;
        await using var dst = new FileStream(tempPath, mode, FileAccess.Write, FileShare.None, 81920, useAsync: true);

        var buffer = new byte[81920];
        long received = startOffset;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        long windowBytes = 0;
        double speed = 0;

        while (true)
        {
            var read = await src.ReadAsync(buffer, ct).ConfigureAwait(false);
            if (read == 0) break;
            await dst.WriteAsync(buffer.AsMemory(0, read), ct).ConfigureAwait(false);
            received += read;
            windowBytes += read;
            var elapsed = sw.Elapsed.TotalSeconds;
            if (elapsed >= 0.5)
            {
                speed = windowBytes / elapsed;
                windowBytes = 0;
                sw.Restart();
                progress?.Report(new DownloadProgress(received, total, speed));
            }
        }
        progress?.Report(new DownloadProgress(received, total, speed));
    }

    public void Dispose() => _http.Dispose();
}
