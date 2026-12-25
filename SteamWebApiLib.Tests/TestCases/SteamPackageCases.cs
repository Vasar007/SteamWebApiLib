using System;
using System.Collections.Generic;

namespace SteamWebApiLib.Tests.TestCases
{
    internal sealed class SteamPackageCases : TestCaseSource<LocalizedRequest>
    {
        public SteamPackageCases()
        {
        }

        public override IEnumerable<LocalizedRequest> GetCases()
        {
            const Int32 dontStarvePackage = 68179;
            foreach (var locale in new StoreLocaleCases().GetCases())
            {
                yield return new LocalizedRequest(dontStarvePackage, locale);
            }
        }
    }
}
