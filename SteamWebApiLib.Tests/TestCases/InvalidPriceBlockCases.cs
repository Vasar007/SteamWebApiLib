using System;
using System.Collections.Generic;

namespace SteamWebApiLib.Tests.TestCases
{
    internal sealed class InvalidPriceBlockCases : List<Object[]>
    {
        public InvalidPriceBlockCases()
        {
            Add(new Object[] { @"{""initial"":1900}" });
            Add(new Object[] { @"{""final"":null}" });
            Add(new Object[] { @"{""final"":""14.25""}" });
            Add(new Object[] { @"{""final"":""14,25""}" });
            Add(new Object[] { @"{""final"":14.25}" });
            Add(new Object[] { @"{""final"":""bad""}" });
            Add(new Object[] { @"{""final"":-1}" });
            Add(new Object[] { @"{""final"":""-1""}" });
            Add(new Object[] { @"{""final"":"" 1""}" });
            Add(new Object[] { @"{""initial"":null,""final"":1425}" });
        }
    }
}
