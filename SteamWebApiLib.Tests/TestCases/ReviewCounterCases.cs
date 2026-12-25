using System;
using System.Collections.Generic;

namespace SteamWebApiLib.Tests.TestCases
{
    public sealed record ReviewCounter(String Json, Int32 Expected);

    internal sealed class ReviewCounterCases : TestCaseSource<ReviewCounter>
    {
        public ReviewCounterCases()
        {
        }

        public override IEnumerable<ReviewCounter> GetCases()
        {
            yield return new ReviewCounter("2147483647", Int32.MaxValue);
            yield return new ReviewCounter("2147483648", 0);
            yield return new ReviewCounter("4294967295", 0);
            yield return new ReviewCounter("18446744073709551615", 0);
        }
    }
}
