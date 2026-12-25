using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using SteamWebApiLib;

namespace SteamWebApiLib.Tests.Helpers.Stubs.Http
{
    internal enum CatalogReply
    {
        FirstPage,
        FirstPageAndSwitchToGames,
        LastPage,
        Redirect,
        Unavailable,
        BrokenErrorBody,
        CancelBody,
        Cancel,
    }

    internal sealed class CatalogDeliveryFixture : IDisposable
    {
        public const String Key = "abcdef0123456789abcdef0123456789";
        public const String PrivateBody = "catalog error details";

        private const String FirstPage =
            """{"response":{"apps":[{"appid":10,"name":"First"}],"last_appid":10,"have_more_results":true}}""";
        private const String LastPage =
            """{"response":{"apps":[{"appid":20,"name":"Second"}],"have_more_results":false}}""";

        private readonly SteamApiConfig _config = new() { ApiKey = Key, RetryAttempts = 1, RetryBackoffExponent = 0 };
        private readonly CancellationTokenSource _caller = new();
        private readonly Queue<CatalogReply> _replies;

        public SteamApiClient Client { get; }
        public List<HttpRequestMessage> Requests { get; } = new();
        public CancellationToken Token => _caller.Token;
        public Boolean TransportCanceled { get; private set; }

        public CatalogDeliveryFixture(params CatalogReply[] replies)
        {
            _replies = new Queue<CatalogReply>(replies);
            var other = new StubHttpMessageHandler(_ => throw new InvalidOperationException("Unexpected store request."));
            var catalog = new StubHttpMessageHandler(Respond);
            try
            {
                Client = SteamApiClient.CreateWithHandlers(_config, other, catalog);
            }
            catch
            {
                other.Dispose();
                catalog.Dispose();
                _caller.Dispose();
                throw;
            }
        }

        private HttpResponseMessage Respond(HttpRequestMessage request, CancellationToken token)
        {
            Requests.Add(request);
            switch (_replies.Dequeue())
            {
                case CatalogReply.FirstPageAndSwitchToGames:
                    _config.CatalogGamesOnly = true;
                    goto case CatalogReply.FirstPage;
                case CatalogReply.FirstPage:
                    return StubHttpMessageHandler.Json(FirstPage);
                case CatalogReply.LastPage:
                    return StubHttpMessageHandler.Json(LastPage);
                case CatalogReply.Redirect:
                    var redirect = Error(HttpStatusCode.Redirect);
                    redirect.Headers.Location = new Uri("https://redirect.invalid/");
                    return redirect;
                case CatalogReply.Unavailable:
                    return Error(HttpStatusCode.ServiceUnavailable);
                case CatalogReply.BrokenErrorBody:
                    return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
                    {
                        Content = new BrokenContent(),
                    };
                case CatalogReply.CancelBody:
                    return new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new CancelingContent(_caller),
                    };
                case CatalogReply.Cancel:
                    _caller.Cancel();
                    TransportCanceled = token.IsCancellationRequested;
                    token.ThrowIfCancellationRequested();
                    return StubHttpMessageHandler.Json(LastPage);
                default:
                    throw new InvalidOperationException("Unknown catalog response.");
            }
        }

        private static HttpResponseMessage Error(HttpStatusCode status)
        {
            return new HttpResponseMessage(status)
            {
                ReasonPhrase = Key,
                Content = new StringContent(PrivateBody),
            };
        }

        public void Dispose()
        {
            Client.Dispose();
            _caller.Dispose();
        }
    }

    internal sealed class CancelingContent(CancellationTokenSource caller) : HttpContent
    {
        protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context)
        {
            throw new InvalidOperationException("The read did not supply a cancellation token.");
        }

        protected override Task SerializeToStreamAsync(
            Stream stream,
            TransportContext? context,
            CancellationToken cancellationToken
        )
        {
            caller.Cancel();
            cancellationToken.ThrowIfCancellationRequested();
            throw new InvalidOperationException("The body read ignored caller cancellation.");
        }

        protected override Boolean TryComputeLength(out Int64 length)
        {
            length = 0;
            return false;
        }
    }

    internal sealed class BrokenContent : HttpContent
    {
        protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context)
        {
            throw new IOException("The server closed the connection after the headers.");
        }

        protected override Boolean TryComputeLength(out Int64 length)
        {
            length = 0;
            return false;
        }
    }
}
