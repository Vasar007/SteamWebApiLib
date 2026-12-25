using System;
using System.Collections.Generic;

namespace SteamWebApiLib.Tests.TestCases
{
    internal sealed class CatalogUtf8HeaderCases : TestCaseSource<String>
    {
        public CatalogUtf8HeaderCases()
        {
        }

        public override IEnumerable<String> GetCases()
        {
            yield return "application/json";
            yield return "application/json; charset=\"utf-8\"";
        }
    }
}
