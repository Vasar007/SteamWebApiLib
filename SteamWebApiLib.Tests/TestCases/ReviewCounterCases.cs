using System;
using System.Collections.Generic;

namespace SteamWebApiLib.Tests.TestCases
{
    internal sealed class ReviewCounterCases : List<Object[]>
    {
        public ReviewCounterCases()
        {
            Add(new Object[] { "2147483647", Int32.MaxValue });
            Add(new Object[] { "2147483648", 0 });
            Add(new Object[] { "4294967295", 0 });
            Add(new Object[] { "18446744073709551615", 0 });
        }
    }
}
