using System;
using System.Collections.Generic;

namespace SteamWebApiLibTests.TestCases
{
    internal sealed class InvalidNewsCases : List<Object[]>
    {
        public InvalidNewsCases()
        {
            Add(new Object[] { @"{""other"":{""appid"":$id,""newsitems"":[]}}" });
            Add(new Object[] { @"{""appnews"":{""appid"":7,""newsitems"":[]}}" });
            Add(new Object[] { @"{""appnews"":{""appid"":$id}}" });
        }
    }
}
