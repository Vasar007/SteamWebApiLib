using System;
using System.Collections.Generic;
using SteamWebApiLib;

namespace SteamWebApiLib.Tests.TestCases
{
    public sealed record StoreLocale(CountryCode Country, Language Language, String Query);

    internal sealed class StoreLocaleCases : TestCaseSource<StoreLocale>
    {
        public StoreLocaleCases()
        {
        }

        public override IEnumerable<StoreLocale> GetCases()
        {
            yield return new StoreLocale(CountryCode.USA, Language.English, "cc=US&l=english");
            yield return new StoreLocale(CountryCode.Germany, Language.German, "cc=DE&l=german");
        }
    }
}
