using System;
using System.Collections.Generic;
using SteamWebApiLib.Tests.Helpers.Stubs.Http;

namespace SteamWebApiLib.Tests.TestCases
{
    internal sealed class InvalidCatalogPageCases : List<Object[]>
    {
        private const String Apps = @"""apps"":[{""appid"":10,""name"":""Game""}]";
        private const String MoreApps = @"""have_more_results"":true," + Apps;
        private const String Error = @"""error"":""Unavailable""";
        private const Int32 PreviousId = CatalogPages.FirstAppId;

        private static readonly Dictionary<String, String> Pages = new Dictionary<String, String>
        {
            { "Error without response", "{" + Error + "}" },
            { "Error beside response", "{" + Error + @",""response"":{" + Apps + "}}" },
            { "Error inside response", Response(Error + "," + Apps) },
            { "Missing apps", Response(String.Empty) },
            { "Duplicate apps", Response(@"""apps"":[]," + Apps) },
            { "Extra JSON object", Response(Apps) + " {}" },
            { "Truncated JSON with key", @"{""response"":{""" + CatalogFixture.TestKey + @""":" },

            { "Null app", Response(@"""apps"":[null]") },
            { "Missing app ID", App(@"""name"":""Game""") },
            { "String app ID", App(@"""appid"":""10"",""name"":""Game""") },
            // An unchecked Int32 cast turns this ID into the valid next ID 10.
            { "App ID exceeds Int32", App(@"""appid"":4294967306,""name"":""Game""") },
            { "Repeated app ID", App(@"""appid"":" + PreviousId + @",""name"":""Repeated""") },
            { "App ID twice on one page", Response(@"""apps"":[{""appid"":10,""name"":""A""},{""appid"":10,""name"":""B""}]") },
            { "Missing name", App(@"""appid"":10") },
            { "Numeric name", App(@"""appid"":10,""name"":7") },
            { "Date constructor as name", App(@"""appid"":10,""name"":new Date(5)") },

            { "Negative cursor", Response(@"""last_appid"":-1," + Apps) },
            { "Missing cursor", Response(MoreApps) },
            { "Unchanged cursor", Response(@"""last_appid"":" + PreviousId + "," + MoreApps) },
            { "Cursor moves backward", Response(@"""last_appid"":4," + MoreApps) },
            { "Cursor past last app", Response(@"""last_appid"":11," + MoreApps) },
            { "String pagination flag", Response(@"""have_more_results"":""false""," + Apps) },
            { "Empty page with more results", Response(@"""apps"":[],""have_more_results"":true,""last_appid"":" + PreviousId) },
        };

        public InvalidCatalogPageCases()
        {
            foreach (var problem in Pages.Keys)
            {
                Add(new Object[] { problem });
            }
        }

        public static String GetBody(String problem)
        {
            return Pages[problem];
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
