using System;
using System.Collections.Generic;

namespace SteamWebApiLib.Tests.TestCases
{
    internal sealed class InvalidReviewsCases : TestCaseSource<InvalidResponse>
    {
        public InvalidReviewsCases()
        {
        }

        public override IEnumerable<InvalidResponse> GetCases()
        {
            yield return new InvalidResponse("Missing response object", @"{""reviews"":[]}");
            yield return new InvalidResponse("Unknown app", @"{""response"":{}}");
            yield return new InvalidResponse("Count without a list", @"{""response"":{""query_summary"":{""num_reviews"":1},""cursor"":""next""}}");
            yield return new InvalidResponse("Count with an empty list", @"{""response"":{""query_summary"":{""num_reviews"":1},""reviews"":[],""cursor"":""next""}}");
            yield return new InvalidResponse("Neither count nor list", @"{""response"":{""query_summary"":{},""cursor"":""next""}}");
            yield return new InvalidResponse("Array response", @"{""response"":[]}");
        }
    }
}
