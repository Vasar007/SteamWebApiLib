using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using SteamWebApiLib;

namespace SteamWebApiLib.Tests.Helpers.Stubs.Http;

/// <summary>
/// Answers every request to a loopback store and never closes a connection by itself. It counts the connections.
/// </summary>
internal sealed class ReusableConnectionFixture : IAsyncDisposable
{
    private readonly TcpListener _listener = new TcpListener(IPAddress.Loopback, 0);
    private readonly CancellationTokenSource _timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
    private readonly Byte[] _response;
    private readonly Task _server;

    public SteamApiClient Client { get; }
    public CancellationToken Token => _timeout.Token;
    public Int32 Connections { get; private set; }

    public ReusableConnectionFixture(String body, SteamApiConfig config)
    {
        _response = Encoding.UTF8.GetBytes($"HTTP/1.1 200 OK\r\nContent-Length: {Encoding.UTF8.GetByteCount(body)}\r\n\r\n{body}");
        _listener.Start();
        config.SteamStoreBaseUrl = $"http://{_listener.LocalEndpoint}";
        Client = new SteamApiClient(config);
        _server = ServeAsync();
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        _listener.Stop();
        await _server;
        _timeout.Dispose();
    }

    private async Task ServeAsync()
    {
        while (await AcceptAsync() is { } connection)
        {
            Connections++;
            using (connection)
            {
                await AnswerAsync(connection.GetStream());
            }
        }
    }

    private async Task<TcpClient?> AcceptAsync()
    {
        try
        {
            return await _listener.AcceptTcpClientAsync(Token);
        }
        catch (Exception error) when (error is SocketException or InvalidOperationException)
        {
            // The test stopped the listener.
            return null;
        }
    }

    private async Task AnswerAsync(NetworkStream stream)
    {
        using var reader = new StreamReader(stream, Encoding.ASCII);
        while (await reader.ReadLineAsync(Token) is { } line)
        {
            // An empty line ends the headers of a request.
            if (line.Length == 0) await stream.WriteAsync(_response, Token);
        }
    }
}
