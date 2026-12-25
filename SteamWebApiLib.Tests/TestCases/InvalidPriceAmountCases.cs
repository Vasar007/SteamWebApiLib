using System;
using System.Collections.Generic;

namespace SteamWebApiLib.Tests.TestCases
{
    internal sealed class InvalidPriceAmountCases : TestCaseSource<Double>
    {
        public InvalidPriceAmountCases()
        {
        }

        public override IEnumerable<Double> GetCases()
        {
            yield return -1.0;
            yield return 14.255;
            yield return Double.PositiveInfinity;
            yield return 1e17;
        }
    }
}
