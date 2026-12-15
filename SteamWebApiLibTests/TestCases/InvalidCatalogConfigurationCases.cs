using System;
using System.Collections.Generic;

namespace SteamWebApiLibTests.TestCases
{
    internal sealed class InvalidCatalogConfigurationCases : List<Object[]>
    {
        public InvalidCatalogConfigurationCases()
        {
            AddInvalidKey(null);
            AddInvalidKey(String.Empty);
            AddInvalidKey(" ");
            AddInvalidKey("short");
            AddInvalidKey(new String('z', 32));
            AddInvalidKey(new String('a', 33));
            AddInvalidKey(new String('a', 30) + "\r\n");

            AddInvalidOrigin("http://api.steampowered.com");
            AddInvalidOrigin(StoreCatalogTests.Origin + ".invalid");
            AddInvalidOrigin(StoreCatalogTests.Origin + ":444");
            AddInvalidOrigin("https://user@api.steampowered.com");
        }

        private void AddInvalidKey(String key)
        {
            Add(new Object[] { key, StoreCatalogTests.Origin });
        }

        private void AddInvalidOrigin(String origin)
        {
            Add(new Object[] { StoreCatalogTests.TestKey, origin });
        }
    }
}
