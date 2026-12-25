using System;
using System.Collections.Generic;

namespace SteamWebApiLib.Tests.TestCases
{
    internal sealed class InvalidPriceAmountCases : List<Object[]>
    {
        public InvalidPriceAmountCases()
        {
            Add(new Object[] { -1.0 });
            Add(new Object[] { 14.255 });
            Add(new Object[] { Double.PositiveInfinity });
            Add(new Object[] { 1e17 });
        }
    }
}
