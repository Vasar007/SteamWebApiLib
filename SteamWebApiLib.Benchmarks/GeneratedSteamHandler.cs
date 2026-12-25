using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;

namespace SteamWebApiLib.Benchmarks;

/// <summary>
/// Answers every request of the benchmarks from memory.
/// </summary>
internal sealed class GeneratedSteamHandler : HttpMessageHandler
{
    private readonly SteamBodies _bodies = new();

    public GeneratedSteamHandler()
    {
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var address = request.RequestUri ?? throw new InvalidOperationException("The request has no address.");
        var content = new ByteArrayContent(_bodies.Find(address));
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json", "utf-8");
        return Task.FromResult(new HttpResponseMessage { Content = content, RequestMessage = request });
    }
}
