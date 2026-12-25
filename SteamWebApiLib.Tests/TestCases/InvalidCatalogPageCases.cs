using System;
using System.Collections.Generic;
using SteamWebApiLib.Tests.Helpers.Stubs.Http;

namespace SteamWebApiLib.Tests.TestCases
{
    internal sealed class InvalidCatalogPageCases : TestCaseSource<InvalidResponse>
    {
        private const String Apps = @"""apps"":[{""appid"":10,""name"":""Game""}]";
        private const String MoreApps = @"""have_more_results"":true," + Apps;
        private const String Error = @"""error"":""Unavailable""";
        private const Int32 PreviousId = CatalogPages.FirstAppId;

        public InvalidCatalogPageCases()
        {
        }

        public override IEnumerable<InvalidResponse> GetCases()
        {
            yield return new InvalidResponse("Error without response", "{" + Error + "}");
            yield return new InvalidResponse("Error beside response", "{" + Error + @",""response"":{" + Apps + "}}");
            yield return new InvalidResponse("Error inside response", Response(Error + "," + Apps));
            yield return new InvalidResponse("Missing apps", Response(String.Empty));
            yield return new InvalidResponse("Duplicate apps", Response(@"""apps"":[]," + Apps));
            yield return new InvalidResponse("Extra JSON object", Response(Apps) + " {}");
            yield return new InvalidResponse("Truncated JSON with key", @"{""response"":{""" + CatalogFixture.TestKey + @""":");

            yield return new InvalidResponse("Null app", Response(@"""apps"":[null]"));
            yield return new InvalidResponse("Missing app ID", App(@"""name"":""Game"""));
            yield return new InvalidResponse("String app ID", App(@"""appid"":""10"",""name"":""Game"""));
            // An unchecked Int32 cast turns this ID into the valid next ID 10.
            yield return new InvalidResponse("App ID exceeds Int32", App(@"""appid"":4294967306,""name"":""Game"""));
            yield return new InvalidResponse("Repeated app ID", App(@"""appid"":" + PreviousId + @",""name"":""Repeated"""));
            yield return new InvalidResponse("App ID twice on one page", Response(@"""apps"":[{""appid"":10,""name"":""A""},{""appid"":10,""name"":""B""}]"));
            yield return new InvalidResponse("Missing name", App(@"""appid"":10"));
            yield return new InvalidResponse("Numeric name", App(@"""appid"":10,""name"":7"));
            yield return new InvalidResponse("Date constructor as name", App(@"""appid"":10,""name"":new Date(5)"));

            yield return new InvalidResponse("Negative cursor", Response(@"""last_appid"":-1," + Apps));
            yield return new InvalidResponse("Missing cursor", Response(MoreApps));
            yield return new InvalidResponse("Unchanged cursor", Response(@"""last_appid"":" + PreviousId + "," + MoreApps));
            yield return new InvalidResponse("Cursor moves backward", Response(@"""last_appid"":4," + MoreApps));
            yield return new InvalidResponse("Cursor past last app", Response(@"""last_appid"":11," + MoreApps));
            yield return new InvalidResponse("String pagination flag", Response(@"""have_more_results"":""false""," + Apps));
            yield return new InvalidResponse("Empty page with more results", Response(@"""apps"":[],""have_more_results"":true,""last_appid"":" + PreviousId));
        }

        private static String Response(String fields)
        {
            return @"{""response"":{" + fields + "}}";
        }

        private static String App(String fields)
        {
            return Response(@"""apps"":[{" + fields + "}]");
        }
    }
}
