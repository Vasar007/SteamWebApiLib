# Client settings

Create one `SteamApiClient`, set its limits and handle its errors.

- [Share one client](#share-one-client)
- [Limit the time](#limit-the-time)
- [Limit the age of a connection](#limit-the-age-of-a-connection)
- [Set the retries](#set-the-retries)
- [Cancel a call](#cancel-a-call)
- [Handle errors](#handle-errors)
- [Supply a test transport](#supply-a-test-transport)
- [Trimmed and Native AOT applications](#trimmed-and-native-aot-applications)

## Share one client

Create one client and use it for the whole life of the application. Several threads can call it at the same time.
A new client for each call opens new connections each time.

```csharp
using var client = new SteamApiClient(new SteamApiConfig
{
    Timeout = TimeSpan.FromSeconds(30),
    RetryAttempts = 1,
});
```

In an application with dependency injection, register the client as a singleton. The container then disposes of it at the end.

```csharp
builder.Services.AddSingleton(_ => new SteamApiClient(new SteamApiConfig
{
    ApiKey = builder.Configuration["Steam:ApiKey"],
}));
```

`Dispose` cancels the calls that still run. The [`SteamApiConfig`][config] class describes each setting.

## Limit the time

`SteamApiConfig.Timeout` limits two waits: the wait for the headers of each attempt, and then the wait for the body.
The default is 100 seconds. For no limit, set `Timeout.InfiniteTimeSpan`.
The property requires version 2.1.0. The client reads it once, at its creation.

One call can take longer than this limit, because each retry and each page of the catalog starts a new limit.
To limit a whole call, pass a [cancellation token](#cancel-a-call).

## Limit the age of a connection

`SteamApiConfig.ConnectionLifetime` is the longest time that the client reuses one connection. The default is 15 minutes, and most applications can keep it.
A new connection asks DNS for the address of Steam again, so a client that lives long notices a change.

For no limit, set `Timeout.InfiniteTimeSpan`. With `TimeSpan.Zero`, each request opens its own connection, which is slower.
The property requires version 2.1.0. The client reads it once, at its creation.

## Set the retries

The client repeats a request only after an HTTP status of 500 or higher.
It does not repeat a request after a lost connection, a time limit or another status, such as 429.

`RetryAttempts` is the number of repeats. The default is 2, and zero turns them off.
`RetryBackoffExponent` sets the delay before each repeat. With the default of 2, the client waits 2 seconds and then 4 seconds.

## Cancel a call

Each method accepts a cancellation token. It stops the request and the wait before a repeat.

```csharp
using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(20));
var game = await client.GetSteamAppAsync(440, limit.Token);
```

## Handle errors

| Exception | Meaning |
| --- | --- |
| `HttpRequestException` | Steam sent a failed status or the connection failed. Read `StatusCode`. It is null if the connection failed |
| `SteamApiBadRequestException` | Steam does not know the app or package, or the response lacks required data |
| `JsonException` of Newtonsoft.Json | The response is broken JSON, or a field has a wrong value, for example a price without a final amount. The catalog reports `SteamApiBadRequestException` instead |
| `TaskCanceledException` with an inner `TimeoutException` | The time limit passed |
| `OperationCanceledException` without an inner `TimeoutException` | Your token or `Dispose` canceled the call |
| `InvalidOperationException` | The key, the address or the page size for the [catalog](SteamWebApiLib%20-%20Catalog.md) is not valid |
| `ArgumentOutOfRangeException` | The constructor got a `Timeout` or a `ConnectionLifetime` that is not valid |

```csharp
using System.Net;
using SteamWebApiLib.Exceptions;

try
{
    var game = await client.GetSteamAppAsync(440);
    Console.WriteLine(game.Name);
}
catch (HttpRequestException error) when (error.StatusCode == HttpStatusCode.TooManyRequests)
{
    Console.WriteLine("Too many requests. Wait before the next call.");
}
catch (SteamApiBadRequestException)
{
    Console.WriteLine("The store has no such app.");
}
```

The wiki explains the [request limits of Steam][limits].

## Supply a test transport

`SteamApiClient.CreateWithHandlers` creates a client that sends its requests to your handlers.
Use it for tests without a network, for a proxy or for logging.

```csharp
using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using SteamWebApiLib;

using var client = SteamApiClient.CreateWithHandlers(
    new SteamApiConfig(),
    new FixedResponse("""{"440":{"success":true,"data":{"steam_appid":440,"name":"Test game"}}}"""),
    new FixedResponse("{}")
);
var game = await client.GetSteamAppAsync(440);
Console.WriteLine(game.Name); // Test game

internal sealed class FixedResponse(string json) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json) });
    }
}
```

The first handler gets all requests except the catalog. The second handler gets only the catalog requests with the key.

- Pass two separate handlers. They must not share an inner handler.
- Turn off redirects and cookies in the catalog handler. The client rejects an `HttpClientHandler` or a `SocketsHttpHandler` that has them on. It cannot look into other handlers.
- Do not change the address of a catalog request, and do not write its headers to a log. They contain the key.
- To test the catalog, use a made-up key of 32 hexadecimal digits and the default address.
- After the call returns, the client owns both handlers and disposes of them. If the call throws, dispose of them yourself.
- If you want compressed responses, set `AutomaticDecompression` in your handlers. Only the default client turns it on by itself.
- `SteamApiConfig.ConnectionLifetime` has no effect on your handlers. If you keep the client for a long time, set `SocketsHttpHandler.PooledConnectionLifetime`.
- The default client uses `SocketsHttpHandler` on every platform. If an Android application needs the proxy of the device, pass two `HttpClientHandler` objects.

## Trimmed and Native AOT applications

A trimmed application contains only the code that the build finds in use. Native AOT compiles the application to machine code before it runs.
The library does not support either, because Newtonsoft.Json creates the models by reflection.

For a trimmed application, keep the whole library with these lines in the project file. The build still shows the warning IL2104. Test each call that you use.

```xml
<ItemGroup>
  <TrimmerRootAssembly Include="SteamWebApiLib" />
</ItemGroup>
```

[config]: ../SteamWebApiLib/SteamApiConfig.cs
[limits]: https://github.com/Vasar007/SteamWebApiLib/wiki/Working-with-Steam#limits-and-caching
