using System;
using System.Threading.Tasks;
using Xunit.Abstractions;
using Xunit.Sdk;

namespace SteamWebApiLib.IntegrationTests.Infrastructure;

/// <summary>
/// Keeps one client for the whole run and reports the number of requests at the end.
/// </summary>
public sealed class SteamFixture : IDisposable
{
    // Steam limits the number of requests in a period and answers with HTTP 429 above it.
    private static readonly TimeSpan Pause = TimeSpan.FromSeconds(1.5);

    private readonly IMessageSink _messages;
    private readonly RequestCounter _requests = new();

    public SteamApiClient Client { get; } = new(new SteamApiConfig { ApiKey = LiveSettings.ApiKey });

    public SteamFixture(IMessageSink messages)
    {
        _messages = messages;
    }

    public Task PauseAsync() => Task.Delay(Pause);

    public SteamApiClient CreateGamesOnlyClient()
    {
        return new SteamApiClient(new SteamApiConfig { ApiKey = LiveSettings.ApiKey, CatalogGamesOnly = true });
    }

    public SteamApiClient CreateClientWithKey(String key)
    {
        return new SteamApiClient(new SteamApiConfig { ApiKey = key });
    }

    public void Dispose()
    {
        Client.Dispose();
        _messages.OnMessage(new DiagnosticMessage($"Requests to Steam: {_requests.Count}"));
        _requests.Dispose();
    }
}
