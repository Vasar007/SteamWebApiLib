using System;
using System.Collections.Generic;

namespace SteamWebApiLib.Tests.TestCases
{
    internal sealed class NewsLengthCases : TestCaseSource<Int32>
    {
        public NewsLengthCases()
        {
        }

        public override IEnumerable<Int32> GetCases()
        {
            yield return 0;
            yield return 4;
        }
    }
}
