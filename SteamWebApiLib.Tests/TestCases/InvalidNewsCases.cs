using System;
using System.Collections.Generic;

namespace SteamWebApiLib.Tests.TestCases
{
    internal sealed class InvalidNewsCases : TestCaseSource<InvalidResponse>
    {
        public InvalidNewsCases()
        {
        }

        public override IEnumerable<InvalidResponse> GetCases()
        {
            yield return new InvalidResponse("Missing news object", @"{""other"":{""appid"":$id,""newsitems"":[]}}");
            yield return new InvalidResponse("Wrong news app ID", @"{""appnews"":{""appid"":7,""newsitems"":[]}}");
            yield return new InvalidResponse("Missing news items", @"{""appnews"":{""appid"":$id}}");
        }
    }
}
