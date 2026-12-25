using System;
using System.Collections.Generic;

namespace SteamWebApiLib.Tests.TestCases
{
    internal sealed class PriceCultureCases : List<Object[]>
    {
        public PriceCultureCases()
        {
            Add(new Object[] { String.Empty });
            Add(new Object[] { "en-US" });
            Add(new Object[] { "de-DE" });
            Add(new Object[] { "fr-FR" });
            Add(new Object[] { "ru-RU" });
        }
    }
}
