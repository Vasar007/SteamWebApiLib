using System;
using System.Collections.Generic;

namespace SteamWebApiLib.Tests.TestCases
{
    internal sealed class NewsLengthCases : List<Object[]>
    {
        public NewsLengthCases()
        {
            Add(new Object[] { 0 });
            Add(new Object[] { 4 });
        }
    }
}
