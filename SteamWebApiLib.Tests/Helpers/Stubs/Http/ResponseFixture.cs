using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using SteamWebApiLib;
using SteamWebApiLib.Models.Requests;

namespace SteamWebApiLib.Tests.Helpers.Stubs.Http
{
    internal static class ResponseFixture
    {
        public static SteamClientFixture ForJson(
            String expectedUrl,
            String response,
            Int32? id = null,
            String? name = null
        )
        {
            var body = FormatResponse(response, id, name);
            return new SteamClientFixture(new StubHttpMessageHandler(expectedUrl, body), config: null);
        }

        public static SteamClientFixture ForContent(HttpContent content)
        {
            return ForReplies(new HttpResponseMessage { Content = content });
        }

        public static SteamClientFixture ForLateHeaders(String body, Task headersReady)
        {
            var handler = new StubHttpMessageHandler(request => StubHttpMessageHandler.Json(body))
            {
                HeadersReady = headersReady,
            };
            return new SteamClientFixture(handler, config: null);
        }

        public static SteamClientFixture ForReplies(params HttpResponseMessage[] replies)
        {
            var pending = new Queue<HttpResponseMessage>(replies);
            var config = new SteamApiConfig { RetryAttempts = 1, RetryBackoffExponent = 0 };
            return new SteamClientFixture(new StubHttpMessageHandler(request => pending.Dequeue()), config);
        }

        public static SteamClientFixture ForNewsWithAppIdChange(
            String expectedUrl,
            GetNewsRequest request,
            Int32 newAppId
        )
        {
            var body = SteamResponses.WithId(SteamResponses.News, request.AppId);
            var handler = new StubHttpMessageHandler(message =>
            {
                StubHttpMessageHandler.AssertUrl(expectedUrl, message);
                request.AppId = newAppId;
                return StubHttpMessageHandler.Json(body);
            });
            return new SteamClientFixture(handler, config: null);
        }

        public static SteamClientFixture ForAppAndPackage(
            String appUrl,
            String packageUrl,
            String response,
            Int32 id,
            String name
        )
        {
            var body = FormatResponse(response, id, name);
            var urls = new Queue<String>(new[] { appUrl, packageUrl });
            var handler = new StubHttpMessageHandler(message =>
            {
                StubHttpMessageHandler.AssertUrl(urls.Dequeue(), message);
                return StubHttpMessageHandler.Json(body);
            });
            return new SteamClientFixture(handler, config: null);
        }

        private static String FormatResponse(String response, Int32? id, String? name)
        {
            var body = id.HasValue ? SteamResponses.WithId(response, id.Value) : response;
            return name == null ? body : body.Replace("$name", name);
        }
    }
}
