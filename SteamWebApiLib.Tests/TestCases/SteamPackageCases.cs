using System;
using System.Collections.Generic;
using System.Linq;

namespace SteamWebApiLib.Tests.TestCases
{
    internal sealed class SteamPackageCases : List<Object[]>
    {
        public SteamPackageCases()
        {
            const Int32 dontStarvePackage = 68179;
            foreach (var locale in new StoreLocaleCases())
            {
                Add(new Object[] { dontStarvePackage }.Concat(locale).ToArray());
            }
        }
    }
}
