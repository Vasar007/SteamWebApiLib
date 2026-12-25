using System;
using System.Collections.Generic;

namespace SteamWebApiLib.Tests.TestCases
{
    internal sealed class InvalidNewsCases : List<Object[]>
    {
        private static readonly Dictionary<String, String> Responses = new Dictionary<String, String>
        {
            { "Missing news object", @"{""other"":{""appid"":$id,""newsitems"":[]}}" },
            { "Wrong news app ID", @"{""appnews"":{""appid"":7,""newsitems"":[]}}" },
            { "Missing news items", @"{""appnews"":{""appid"":$id}}" },
        };

        public InvalidNewsCases()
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
