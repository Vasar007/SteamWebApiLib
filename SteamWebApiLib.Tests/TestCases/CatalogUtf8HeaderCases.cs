using System;
using System.Collections.Generic;

namespace SteamWebApiLib.Tests.TestCases
{
    internal sealed class CatalogUtf8HeaderCases : List<Object[]>
    {
        public CatalogUtf8HeaderCases()
        {
            Add(new Object[] { "application/json" });
            Add(new Object[] { "application/json; charset=\"utf-8\"" });
        }
    }
}
