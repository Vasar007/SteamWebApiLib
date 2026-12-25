using System;
using System.Collections.Generic;
using SteamWebApiLib.Models.AppDetails;
using SteamWebApiLib.Models.Common;
using SteamWebApiLib.Models.FeaturedCategories;
using SteamWebApiLib.Models.PackageDetails;

namespace SteamWebApiLib.Tests.TestCases
{
    internal sealed class ModelEqualityCases : TestCaseSource<IModelEquality>
    {
        public ModelEqualityCases()
        {
        }

        public override IEnumerable<IModelEquality> GetCases()
        {
            yield return new ModelEquality<SteamApp>(
                "App details",
                new SteamApp { SteamAppId = 1, Type = "game", Name = "A" },
                new SteamApp { SteamAppId = 1, Type = "game", Name = "B" },
                [new SteamApp { SteamAppId = 2, Type = "game" }, new SteamApp { SteamAppId = 1, Type = "dlc" }]
            );
            yield return new ModelEquality<SteamAppInfo>(
                "Featured app",
                new SteamAppInfo { Id = 1, Type = 0, Name = "A" },
                new SteamAppInfo { Id = 1, Type = 0, Name = "B" },
                [new SteamAppInfo { Id = 2, Type = 0 }, new SteamAppInfo { Id = 1, Type = 1 }]
            );
            yield return new ModelEquality<FeaturedCategory>(
                "Featured category",
                new FeaturedCategory { Id = "cat", Name = "A" },
                new FeaturedCategory { Id = "cat", Name = "B" },
                [new FeaturedCategory { Id = "other" }, new FeaturedCategory()]
            );
            yield return new ModelEquality<PackageApp>(
                "Package app",
                new PackageApp { Id = 1, Name = "A" },
                new PackageApp { Id = 1, Name = "B" },
                [new PackageApp { Id = 2, Name = "A" }]
            );
            yield return new ModelEquality<PriceOverview>(
                "Price",
                new PriceOverview { Currency = "USD", Initial = 20, Final = 15, DiscountPercent = 25 },
                new PriceOverview { Currency = "USD", Initial = 20, Final = 15 },
                [
                    new PriceOverview { Currency = "EUR", Initial = 20, Final = 15 },
                    new PriceOverview { Currency = "USD", Initial = 30, Final = 15 },
                    new PriceOverview { Currency = "USD", Initial = 20, Final = 10 },
                ]
            );
        }
    }
}
