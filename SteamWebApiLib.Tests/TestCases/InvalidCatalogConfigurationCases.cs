using System;
using System.Collections.Generic;
using SteamWebApiLib.Tests.Helpers.Stubs.Http;

namespace SteamWebApiLib.Tests.TestCases
{
    internal sealed class InvalidCatalogConfigurationCases : List<Object[]>
    {
        private static readonly Dictionary<String, String?> InvalidKeys = new Dictionary<String, String?>
        {
            { "Null key", null },
            { "Empty key", String.Empty },
            { "Blank key", " " },
            { "Short key", "short" },
            { "Key with nonhex digits", new String('z', 32) },
            { "Long key", new String('a', 33) },
            { "Key with line break", new String('a', 30) + "\r\n" },
        };

        private static readonly Dictionary<String, String> InvalidOrigins = new Dictionary<String, String>
        {
            { "Plain HTTP", "http://api.steampowered.com" },
            { "Different host", CatalogFixture.Origin + ".invalid" },
            { "Different port", CatalogFixture.Origin + ":444" },
            { "User in URL", "https://user@api.steampowered.com" },
        };

        public InvalidCatalogConfigurationCases()
        {
            foreach (var problem in InvalidKeys.Keys)
            {
                Add(new Object[] { problem });
            }

            foreach (var problem in InvalidOrigins.Keys)
            {
                Add(new Object[] { problem });
            }
        }

        public static String? GetKey(String problem)
        {
            return InvalidKeys.TryGetValue(problem, out var key) ? key : CatalogFixture.TestKey;
        }

        public static String GetOrigin(String problem)
        {
            return InvalidOrigins.TryGetValue(problem, out var origin) ? origin : CatalogFixture.Origin;
        }
    }
}
