using System.Net;
using System.Net.Sockets;
using System.Text;
using SecretNote.Core.Updates;
using Xunit;

namespace SecretNote.Tests;

public class UpdateDownloaderTests
{
    [Fact]
    public async Task Download_VerifiesSha256AndContent()
    {
        var payload = RandomBytes(256 * 1024);
        var sha = ManifestValidator.ComputeSha256(payload);
        using var server = new TestServer(payload);
        var dest = TempPath(".bin");

        using var downloader = new UpdateDownloader();
        var progress = new List<DownloadProgress>();
        var pr = new Progress<DownloadProgress>(progress.Add);
        await downloader.DownloadAsync(server.Url, dest, payload.Length, sha, allowResume: false, progress: pr);

        Assert.True(File.Exists(dest));
        Assert.Equal(payload, File.ReadAllBytes(dest));
        Assert.NotEmpty(progress);
        Assert.Equal(payload.Length, progress[^1].BytesReceived);
        File.Delete(dest);
    }

    [Fact]
    public async Task Download_WrongSha256_Throws()
    {
        var payload = RandomBytes(1024);
        using var server = new TestServer(payload);
        var dest = TempPath(".bin");

        using var downloader = new UpdateDownloader();
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            downloader.DownloadAsync(server.Url, dest, payload.Length, new string('0', 64), allowResume: false));
        File.Delete(dest);
    }

    [Fact]
    public async Task Download_ResumesFromPartialFile()
    {
        var payload = RandomBytes(200 * 1024);
        var sha = ManifestValidator.ComputeSha256(payload);
        using var server = new TestServer(payload);
        var dest = TempPath(".bin");

        // 预写前 100KB 作为“中断残留”。
        var part = dest + ".part";
        File.WriteAllBytes(part, payload[..(100 * 1024)]);

        using var downloader = new UpdateDownloader();
        await downloader.DownloadAsync(server.Url, dest, payload.Length, sha, allowResume: true);

        Assert.Equal(payload, File.ReadAllBytes(dest));
        Assert.False(File.Exists(part)); // 完成后清理 .part
        File.Delete(dest);
    }

    private static byte[] RandomBytes(int count)
    {
        var data = new byte[count];
        Random.Shared.NextBytes(data);
        return data;
    }

    private static string TempPath(string ext)
        => System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"sndl-{Guid.NewGuid():N}{ext}");

    private sealed class TestServer : IDisposable
    {
        private readonly HttpListener _listener = new();
        private readonly byte[] _payload;
        public string Url { get; }

        public TestServer(byte[] payload)
        {
            _payload = payload;
            Url = $"http://127.0.0.1:{FreePort()}/";
            _listener.Prefixes.Add(Url);
            _listener.Start();
            _ = Task.Run(ServeLoop);
        }

        private async Task ServeLoop()
        {
            while (_listener.IsListening)
            {
                HttpListenerContext ctx;
                try { ctx = await _listener.GetContextAsync(); }
                catch { break; }

                try
                {
                    var range = ctx.Request.Headers["Range"];
                    if (!string.IsNullOrEmpty(range) && range.StartsWith("bytes=", StringComparison.Ordinal))
                    {
                        var start = long.Parse(range.Substring(6).Split('-')[0]);
                        var len = _payload.Length - start;
                        ctx.Response.StatusCode = 206;
                        ctx.Response.AddHeader("Content-Range", $"bytes {start}-{_payload.Length - 1}/{_payload.Length}");
                        ctx.Response.ContentLength64 = len;
                        await ctx.Response.OutputStream.WriteAsync(_payload, (int)start, (int)len);
                    }
                    else
                    {
                        ctx.Response.StatusCode = 200;
                        ctx.Response.ContentLength64 = _payload.Length;
                        await ctx.Response.OutputStream.WriteAsync(_payload, 0, _payload.Length);
                    }
                    ctx.Response.OutputStream.Close();
                }
                catch { /* 忽略单个请求错误 */ }
            }
        }

        public void Dispose()
        {
            try { _listener.Stop(); } catch { }
            try { _listener.Close(); } catch { }
        }

        private static int FreePort()
        {
            var l = new TcpListener(IPAddress.Loopback, 0);
            l.Start();
            int port = ((IPEndPoint)l.LocalEndpoint).Port;
            l.Stop();
            return port;
        }
    }
}
