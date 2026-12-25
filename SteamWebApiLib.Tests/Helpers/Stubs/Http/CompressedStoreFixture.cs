using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using SteamWebApiLib;

namespace SteamWebApiLib.Tests.Helpers.Stubs.Http
{
    /// <summary>
    /// Answers one request to a loopback store. It compresses the body only if the client accepts gzip.
    /// </summary>
    internal sealed class CompressedStoreFixture : IAsyncDisposable
    {
        private readonly TcpListener _listener = new TcpListener(IPAddress.Loopback, 0);
        private readonly CancellationTokenSource _timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        private readonly Task _server;

        public SteamApiClient Client { get; }
        public CancellationToken Token => _timeout.Token;
        public Boolean SentCompressed { get; private set; }

        public CompressedStoreFixture(String body)
        {
            _listener.Start();
            _server = ServeAsync(body);
            Client = new SteamApiClient(new SteamApiConfig { SteamStoreBaseUrl = $"http://{_listener.LocalEndpoint}" });
        }

        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            _listener.Stop();
            await _server;
            _timeout.Dispose();
        }

        private async Task ServeAsync(String body)
        {
            using var connection = await _listener.AcceptTcpClientAsync(Token);
            using var stream = connection.GetStream();
            using var reader = new StreamReader(stream, Encoding.ASCII);
            while (await reader.ReadLineAsync(Token) is { Length: > 0 } header)
            {
                SentCompressed |= header.StartsWith("Accept-Encoding:", StringComparison.OrdinalIgnoreCase)
                    && header.Contains("gzip", StringComparison.Ordinal);
            }

            var bytes = Encoding.UTF8.GetBytes(body);
            var encoding = String.Empty;
            if (SentCompressed)
            {
                bytes = Compress(bytes);
                encoding = "Content-Encoding: gzip\r\n";
            }
            var head = $"HTTP/1.1 200 OK\r\n{encoding}Content-Length: {bytes.Length}\r\nConnection: close\r\n\r\n";
            await stream.WriteAsync(Encoding.ASCII.GetBytes(head), Token);
            await stream.WriteAsync(bytes, Token);
        }

        private static Byte[] Compress(Byte[] bytes)
        {
            using var output = new MemoryStream();
            using (var gzip = new GZipStream(output, CompressionLevel.Fastest))
            {
                gzip.Write(bytes);
            }
            return output.ToArray();
        }
    }
}
