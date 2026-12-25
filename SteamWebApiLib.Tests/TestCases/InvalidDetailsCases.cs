using System;
using System.Collections.Generic;

namespace SteamWebApiLib.Tests.TestCases
{
    internal sealed class InvalidDetailsCases : TestCaseSource<InvalidResponse>
    {
        public InvalidDetailsCases()
        {
        }

        public override IEnumerable<InvalidResponse> GetCases()
        {
            yield return new InvalidResponse("Wrong response ID", @"{""7"":{""success"":true,""data"":{""steam_appid"":$id,""name"":""Other""}}}");
            yield return new InvalidResponse("Missing success flag", @"{""$id"":{""data"":{""steam_appid"":$id,""name"":""Requested""}}}");
            yield return new InvalidResponse("Missing data", @"{""$id"":{""success"":true}}");
            yield return new InvalidResponse("Null data", @"{""$id"":{""success"":true,""data"":null}}");
            // Without a type check the reader would take the outer fields for the fields of the entry.
            yield return new InvalidResponse("Number instead of the entry", @"{""$id"":5,""success"":true,""data"":{""steam_appid"":$id}}");
            yield return new InvalidResponse("Failure with unreadable data", @"{""$id"":{""success"":false,""data"":{""steam_appid"":[]}}}");
            yield return new InvalidResponse("Failure with array data", @"{""$id"":{""success"":false,""data"":[]}}");
            yield return new InvalidResponse("Numeric success flag", @"{""$id"":{""success"":2,""data"":{""steam_appid"":$id}}}");
        }
    }
}
