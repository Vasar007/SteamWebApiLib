using System;
using System.Collections.Generic;

namespace SteamWebApiLib.Tests.TestCases
{
    internal sealed class InvalidReviewsCases : List<Object[]>
    {
        private static readonly Dictionary<String, String> Responses = new Dictionary<String, String>
        {
            { "Missing response object", @"{""reviews"":[]}" },
            { "Unknown app", @"{""response"":{}}" },
            { "Count without a list", @"{""response"":{""query_summary"":{""num_reviews"":1},""cursor"":""next""}}" },
            { "Count with an empty list", @"{""response"":{""query_summary"":{""num_reviews"":1},""reviews"":[],""cursor"":""next""}}" },
            { "Neither count nor list", @"{""response"":{""query_summary"":{},""cursor"":""next""}}" },
            { "Array response", @"{""response"":[]}" },
        };

        public InvalidReviewsCases()
        {
            foreach (var problem in Responses.Keys)
            {
                Add(new Object[] { problem });
            }
        }

        public static String GetBody(String problem)
        {
            return Responses[problem];
        }
    }
}
