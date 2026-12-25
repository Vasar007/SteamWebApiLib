using System;
using System.Collections.Generic;

namespace SteamWebApiLib.Tests.TestCases
{
    internal sealed class InvalidPriceBlockCases : TestCaseSource<String>
    {
        public InvalidPriceBlockCases()
        {
        }

        public override IEnumerable<String> GetCases()
        {
            yield return @"{""initial"":1900}";
            yield return @"{""final"":null}";
            yield return @"{""final"":""14.25""}";
            yield return @"{""final"":""14,25""}";
            yield return @"{""final"":14.25}";
            yield return @"{""final"":""bad""}";
            yield return @"{""final"":-1}";
            yield return @"{""final"":""-1""}";
            yield return @"{""final"":"" 1""}";
            yield return @"{""initial"":null,""final"":1425}";
        }
    }
}
