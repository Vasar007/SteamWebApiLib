using System;
using System.Collections.Generic;

namespace SteamWebApiLibTests.TestCases
{
    internal sealed class InvalidReviewsCases : List<Object[]>
    {
        private static readonly Dictionary<String, String> Responses = new Dictionary<String, String>
        {
            { "Missing success flag", @"{""reviews"":[]}" },
            { "Missing review list", @"{""success"":1}" },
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
