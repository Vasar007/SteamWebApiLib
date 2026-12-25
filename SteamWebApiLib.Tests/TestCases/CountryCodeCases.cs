using System;
using System.Collections.Generic;
using SteamWebApiLib;

namespace SteamWebApiLib.Tests.TestCases
{
    public sealed record CountryIsoCode(CountryCode Country, String Code);

    internal sealed class CountryCodeCases : TestCaseSource<CountryIsoCode>
    {
        public CountryCodeCases()
        {
        }

        public override IEnumerable<CountryIsoCode> GetCases()
        {
            yield return new CountryIsoCode(CountryCode.Brazil, "BR");
            yield return new CountryIsoCode(CountryCode.Bulgaria, "BG");
            yield return new CountryIsoCode(CountryCode.China, "CN");
            yield return new CountryIsoCode(CountryCode.Czechia, "CZ");
            yield return new CountryIsoCode(CountryCode.Denmark, "DK");
            yield return new CountryIsoCode(CountryCode.Finland, "FI");
            yield return new CountryIsoCode(CountryCode.France, "FR");
            yield return new CountryIsoCode(CountryCode.Germany, "DE");
            yield return new CountryIsoCode(CountryCode.GreatBritain, "GB");
            yield return new CountryIsoCode(CountryCode.Greece, "GR");
            yield return new CountryIsoCode(CountryCode.Hungary, "HU");
            yield return new CountryIsoCode(CountryCode.Italy, "IT");
            yield return new CountryIsoCode(CountryCode.Japan, "JP");
            yield return new CountryIsoCode(CountryCode.Korea, "KR");
            yield return new CountryIsoCode(CountryCode.Netherlands, "NL");
            yield return new CountryIsoCode(CountryCode.Norway, "NO");
            yield return new CountryIsoCode(CountryCode.Poland, "PL");
            yield return new CountryIsoCode(CountryCode.Portugal, "PT");
            yield return new CountryIsoCode(CountryCode.Romania, "RO");
            yield return new CountryIsoCode(CountryCode.Russia, "RU");
            yield return new CountryIsoCode(CountryCode.Spain, "ES");
            yield return new CountryIsoCode(CountryCode.Sweden, "SE");
            yield return new CountryIsoCode(CountryCode.Thailand, "TH");
            yield return new CountryIsoCode(CountryCode.Turkey, "TR");
            yield return new CountryIsoCode(CountryCode.Ukraine, "UA");
            yield return new CountryIsoCode(CountryCode.USA, "US");
        }
    }
}
