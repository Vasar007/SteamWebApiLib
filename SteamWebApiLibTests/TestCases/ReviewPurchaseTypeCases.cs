using System;
using System.Collections.Generic;
using SteamWebApiLib.Models.Reviews;

namespace SteamWebApiLibTests.TestCases
{
    internal sealed class ReviewPurchaseTypeCases : List<Object[]>
    {
        public ReviewPurchaseTypeCases()
        {
            Add(new Object[] { ReviewPurchaseType.SteamPurchase, "steam" });
            Add(new Object[] { ReviewPurchaseType.NonSteamPurchase, "non_steam_purchase" });
        }
    }
}
