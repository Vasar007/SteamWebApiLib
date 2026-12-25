using System;
using System.Collections.Generic;
using SteamWebApiLib.Models.AppDetails;
using SteamWebApiLib.Models.Common;
using SteamWebApiLib.Models.FeaturedCategories;
using SteamWebApiLib.Models.PackageDetails;

namespace SteamWebApiLib.Tests.TestCases
{
    /// <summary>
    /// A model, a copy that must be equal although other fields differ, and models with another key.
    /// </summary>
    internal sealed class ModelEqualityCases : List<Object[]>
    {
        private static readonly Dictionary<String, (Object Model, Object Same, Object[] Different)> Models = new()
        {
            {
                "App details",
                (
                    new SteamApp { SteamAppId = 1, Type = "game", Name = "A" },
                    new SteamApp { SteamAppId = 1, Type = "game", Name = "B" },
                    new Object[] { new SteamApp { SteamAppId = 2, Type = "game" }, new SteamApp { SteamAppId = 1, Type = "dlc" } }
                )
            },
            {
                "Featured app",
                (
                    new SteamAppInfo { Id = 1, Type = 0, Name = "A" },
                    new SteamAppInfo { Id = 1, Type = 0, Name = "B" },
                    new Object[] { new SteamAppInfo { Id = 2, Type = 0 }, new SteamAppInfo { Id = 1, Type = 1 } }
                )
            },
            {
                "Featured category",
                (
                    new FeaturedCategory { Id = "cat", Name = "A" },
                    new FeaturedCategory { Id = "cat", Name = "B" },
                    new Object[] { new FeaturedCategory { Id = "other" }, new FeaturedCategory() }
                )
            },
            {
                "Package app",
                (
                    new PackageApp { Id = 1, Name = "A" },
                    new PackageApp { Id = 1, Name = "B" },
                    new Object[] { new PackageApp { Id = 2, Name = "A" } }
                )
            },
            {
                "Price",
                (
                    new PriceOverview { Currency = "USD", Initial = 20, Final = 15, DiscountPercent = 25 },
                    new PriceOverview { Currency = "USD", Initial = 20, Final = 15 },
                    new Object[]
                    {
                        new PriceOverview { Currency = "EUR", Initial = 20, Final = 15 },
                        new PriceOverview { Currency = "USD", Initial = 30, Final = 15 },
                        new PriceOverview { Currency = "USD", Initial = 20, Final = 10 },
                    }
                )
            },
        };

        public ModelEqualityCases()
        {
            foreach (var name in Models.Keys)
            {
                Add(new Object[] { name });
            }
        }

        public static (Object Model, Object Same, Object[] Different) Get(String name)
        {
            return Models[name];
        }
    }
}
