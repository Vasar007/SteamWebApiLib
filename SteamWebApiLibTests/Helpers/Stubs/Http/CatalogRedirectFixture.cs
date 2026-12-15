using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using SteamWebApiLib;

namespace SteamWebApiLibTests.Helpers.Stubs.Http
{
    internal sealed class CatalogRedirectFixture : IAsyncDisposable
    {
        private readonly TcpListener _listener = new TcpListener(IPAddress.Loopback, 0);
        private readonly CancellationTokenSource _timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        private readonly Task _server;

        public HttpClientHandler Handler { get; }
        public HttpClient Client { get; }
        public Uri CatalogUrl { get; }
        public CancellationToken Token => _timeout.Token;
        public Int32 RequestCount { get; private set; }

        public CatalogRedirectFixture()
        {
            try
            {
                _listener.Start();
                CatalogUrl = new Uri($"http://{_listener.LocalEndpoint}/catalog");
                Handler = SteamApiClient.CreateCatalogHandler();
                Handler.UseProxy = false;
                Client = new HttpClient(Handler);
                _server = ServeAsync(Token);
            }
            catch
            {
                if (Client is null)
                {
                    Handler?.Dispose();
                }
                else
                {
                    Client.Dispose();
                }
                _listener.Stop();
                _timeout.Dispose();
                throw;
            }
        }

        public async ValueTask DisposeAsync()
        {
            try
            {
                _timeout.Cancel();
                await _server;
            }
            catch (OperationCanceledException) when (_timeout.IsCancellationRequested)
            {
                // The normal case leaves the listener waiting for a second request.
            }
            finally
            {
                _listener.Stop();
                Client.Dispose();
                _timeout.Dispose();
            }
        }

        private async Task ServeAsync(CancellationToken token)
        {
            // Close each connection so that a redirect must open a second one.
            const String redirect = "HTTP/1.1 302 Found\r\nLocation: /other\r\n";
            const String success = "HTTP/1.1 200 OK\r\n";
            const String headers = "Content-Length: 0\r\nConnection: close\r\n\r\n";
            while (RequestCount < 2)
            {
                using var connection = await _listener.AcceptTcpClientAsync(token);
                using var stream = connection.GetStream();
                using var reader = new StreamReader(stream, Encoding.ASCII);
                while (await reader.ReadLineAsync(token) is { Length: > 0 })
                {
                    // Consume the request headers before closing the connection.
                }

                RequestCount++;
                var response = (RequestCount == 1 ? redirect : success) + headers;
                await stream.WriteAsync(Encoding.ASCII.GetBytes(response), token);
            }
        }
    }
}
