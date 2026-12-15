using System;
using System.Collections.Generic;

namespace SteamWebApiLibTests.TestCases
{
    internal sealed class InvalidReviewsCases : List<Object[]>
    {
        public InvalidReviewsCases()
        {
            Add(new Object[] { @"{""reviews"":[]}" });
            Add(new Object[] { @"{""success"":1}" });
        }
    }
}
