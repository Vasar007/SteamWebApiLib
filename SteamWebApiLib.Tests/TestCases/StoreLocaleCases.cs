using System;
using System.Collections.Generic;
using SteamWebApiLib;

namespace SteamWebApiLib.Tests.TestCases
{
    internal sealed class StoreLocaleCases : List<Object[]>
    {
        public StoreLocaleCases()
        {
            Add(new Object[] { CountryCode.USA, Language.English, "cc=US&l=english" });
            Add(new Object[] { CountryCode.Germany, Language.German, "cc=DE&l=german" });
        }
    }
}
