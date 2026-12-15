using System;
using System.Collections.Generic;

namespace SteamWebApiLibTests.TestCases
{
    internal sealed class InvalidDetailsCases : List<Object[]>
    {
        public InvalidDetailsCases()
        {
            Add(new Object[] { @"{""7"":{""success"":true,""data"":{""steam_appid"":$id,""name"":""Other""}}}" });
            Add(new Object[] { @"{""$id"":{""data"":{""steam_appid"":$id,""name"":""Requested""}}}" });
            Add(new Object[] { @"{""$id"":{""success"":true}}" });
            Add(new Object[] { @"{""$id"":{""success"":true,""data"":null}}" });
            Add(new Object[] { @"{""$id"":{""success"":false,""data"":[]}}" });
            Add(new Object[] { @"{""$id"":{""success"":2,""data"":{""steam_appid"":$id}}}" });
        }
    }
}
