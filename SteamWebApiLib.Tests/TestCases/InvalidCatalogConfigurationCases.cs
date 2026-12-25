using System;
using System.Collections.Generic;
using SteamWebApiLib.Tests.Helpers.Stubs.Http;

namespace SteamWebApiLib.Tests.TestCases
{
    public sealed record CatalogConfiguration(String Name, String? Key, String Origin) : NamedCase(Name);

    internal sealed class InvalidCatalogConfigurationCases : TestCaseSource<CatalogConfiguration>
    {
        public InvalidCatalogConfigurationCases()
        {
        }

        public override IEnumerable<CatalogConfiguration> GetCases()
        {
            yield return WithKey("Null key", null);
            yield return WithKey("Empty key", String.Empty);
            yield return WithKey("Blank key", " ");
            yield return WithKey("Short key", "short");
            yield return WithKey("Key with nonhex digits", new String('z', 32));
            yield return WithKey("Long key", new String('a', 33));
            yield return WithKey("Key with line break", new String('a', 30) + "\r\n");

            yield return WithOrigin("Plain HTTP", "http://api.steampowered.com");
            yield return WithOrigin("Different host", CatalogFixture.Origin + ".invalid");
            yield return WithOrigin("Different port", CatalogFixture.Origin + ":444");
            yield return WithOrigin("User in URL", "https://user@api.steampowered.com");
        }

        private static CatalogConfiguration WithKey(String name, String? key)
        {
            return new CatalogConfiguration(name, key, CatalogFixture.Origin);
        }

        private static CatalogConfiguration WithOrigin(String name, String origin)
        {
            return new CatalogConfiguration(name, CatalogFixture.TestKey, origin);
        }
    }
}
