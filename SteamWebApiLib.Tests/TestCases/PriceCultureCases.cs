using System;
using System.Collections.Generic;

namespace SteamWebApiLib.Tests.TestCases
{
    internal sealed class PriceCultureCases : TestCaseSource<String>
    {
        public PriceCultureCases()
        {
        }

        public override IEnumerable<String> GetCases()
        {
            yield return String.Empty;
            yield return "en-US";
            yield return "de-DE";
            yield return "fr-FR";
            yield return "ru-RU";
        }
    }
}
