using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using SteamWebApiLib;

namespace SteamWebApiLibTests.Helpers.Stubs.Http
{
    internal sealed class CatalogFixture : IDisposable
    {
        public const String Origin = "https://api.steampowered.com";
        public const String CatalogUrl = Origin + "/IStoreService/GetAppList/v1/" +
            "?max_results=50000&include_games=true&include_dlc=true&include_software=true&include_videos=true&include_hardware=true";
        public const String TestKey = "0123456789abcdef0123456789ABCDEF";

        private readonly Queue<HttpResponseMessage> _pages = new Queue<HttpResponseMessage>();
        private readonly Queue<HttpResponseMessage> _otherReplies = new Queue<HttpResponseMessage>();
        private readonly List<HttpRequestMessage> _requests = new List<HttpRequestMessage>();
        private readonly List<HttpResponseMessage> _responses = new List<HttpResponseMessage>();
        private CancellationTokenSource? _cancellation;

        public SteamApiClient Client { get; }
        public StubHttpMessageHandler CatalogHandler { get; }
        public StubHttpMessageHandler OtherHandler { get; }
        public IReadOnlyList<HttpRequestMessage> Requests => _requests;
        public IReadOnlyList<HttpResponseMessage> Responses => _responses;
        public Int32 RemainingPages => _pages.Count;
        public CancellationToken Token => _cancellation?.Token ?? CancellationToken.None;

        private CatalogFixture(SteamApiConfig config, Action<CatalogFixture> prepare)
        {
            try
            {
                prepare(this);
                CatalogHandler = new StubHttpMessageHandler(request =>
                {
                    _cancellation?.Cancel();
                    _requests.Add(request);
                    return _pages.Dequeue();
                });
                if (_otherReplies.Count == 0)
                {
                    Client = new SteamApiClient(config, CatalogHandler);
                    OtherHandler = CatalogHandler;
                }
                else
                {
                    OtherHandler = new StubHttpMessageHandler(request =>
                    {
                        _requests.Add(request);
                        return _otherReplies.Dequeue();
                    });
                    Client = new SteamApiClient(config, OtherHandler, CatalogHandler);
                }
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public static CatalogFixture WithMiddlePageRetry(
            String origin,
            Int32 retries,
            HttpStatusCode failure,
            String retryBody
        )
        {
            var config = CreateConfig(TestKey, origin, retries);
            return new CatalogFixture(
                config,
                fixture =>
                {
                    fixture.AddPage(CatalogPages.First);
                    fixture.AddPage().StatusCode = failure;
                    fixture.AddPage(retryBody);
                    fixture.AddPage(CatalogPages.Last);
                }
            );
        }

        public static CatalogFixture WithNewsAndStore(Int32 appId)
        {
            var config = new SteamApiConfig { ApiKey = TestKey };
            return new CatalogFixture(
                config,
                fixture =>
                {
                    fixture.AddPage(SteamResponses.AppList);
                    fixture.AddOtherReply(SteamResponses.WithId(SteamResponses.News, appId));
                    fixture.AddOtherReply(SteamResponses.FeaturedCategories);
                }
            );
        }

        public static CatalogFixture WithConfiguration(String? key, String origin)
        {
            return new CatalogFixture(CreateConfig(key, origin), fixture => fixture.AddPage(SteamResponses.AppList));
        }

        public static CatalogFixture WithSecondPage(String body, HttpStatusCode status = HttpStatusCode.OK)
        {
            return new CatalogFixture(
                CreateConfig(),
                fixture =>
                {
                    fixture.AddPage(CatalogPages.First);
                    fixture.AddPage(body).StatusCode = status;
                }
            );
        }

        public static CatalogFixture WithSecondPageRedirect(String location, String reasonPhrase)
        {
            return new CatalogFixture(
                CreateConfig(),
                fixture =>
                {
                    fixture.AddPage(CatalogPages.First);
                    var redirect = fixture.AddPage();
                    redirect.StatusCode = HttpStatusCode.Redirect;
                    redirect.Headers.Location = new Uri(location);
                    redirect.ReasonPhrase = reasonPhrase;
                }
            );
        }

        public static CatalogFixture WithUtf16Name(String name)
        {
            return new CatalogFixture(
                CreateConfig(),
                fixture =>
                {
                    var body = CatalogPages.SingleApp(name);
                    fixture.AddPage().Content = new StringContent(body, Encoding.Unicode, "application/json");
                }
            );
        }

        public static CatalogFixture WithUtf8Names(String contentType, String firstName, String secondName)
        {
            return new CatalogFixture(
                CreateConfig(),
                fixture =>
                {
                    var body = CatalogPages.TwoApps(firstName, secondName);
                    var page = fixture.AddPage();
                    page.Content = new ByteArrayContent(Encoding.UTF8.GetBytes(body));
                    page.Content.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);
                }
            );
        }

        public static CatalogFixture CancelDuringFirstRequest()
        {
            return new CatalogFixture(
                CreateConfig(),
                fixture =>
                {
                    fixture._cancellation = new CancellationTokenSource();
                    fixture.AddPage(CatalogPages.First);
                }
            );
        }

        public static CatalogFixture WithSeparateHandlers()
        {
            var config = new SteamApiConfig { ApiKey = TestKey };
            return new CatalogFixture(
                config,
                fixture =>
                {
                    fixture.AddPage(SteamResponses.AppList);
                    fixture.AddOtherReply(SteamResponses.AppList);
                }
            );
        }

        public void Dispose()
        {
            if (Client != null)
            {
                Client.Dispose();
            }
            else
            {
                CatalogHandler?.Dispose();
                OtherHandler?.Dispose();
            }
            _cancellation?.Dispose();
            foreach (var response in _responses)
            {
                response.Dispose();
            }
        }

        private static SteamApiConfig CreateConfig(String? key = TestKey, String origin = Origin, Int32 retries = 0)
        {
            return new SteamApiConfig
            {
                ApiKey = key,
                SteamPoweredBaseUrl = origin,
                RetryAttempts = retries,
                RetryBackoffExponent = 0,
            };
        }

        private HttpResponseMessage AddPage(String? body = null)
        {
            var page = body == null ? new HttpResponseMessage() : StubHttpMessageHandler.Json(body);
            _responses.Add(page);
            _pages.Enqueue(page);
            return page;
        }

        private void AddOtherReply(String body)
        {
            var reply = StubHttpMessageHandler.Json(body);
            _responses.Add(reply);
            _otherReplies.Enqueue(reply);
        }
    }
}
