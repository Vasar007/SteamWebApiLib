using System;
using System.Collections.Generic;
using System.Linq;

namespace SteamWebApiLibTests.TestCases
{
    internal sealed class SteamAppDetailsCases : List<Object[]>
    {
        public SteamAppDetailsCases()
        {
            var locales = new StoreLocaleCases();
            foreach (var app in new SteamAppIdCases())
            {
                foreach (var locale in locales)
                {
                    Add(app.Concat(locale).ToArray());
                }
            }
        }
    }
}
