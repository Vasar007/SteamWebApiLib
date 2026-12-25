using System;
using System.Linq;
using SteamWebApiLib.Models.AppDetails;
using SteamWebApiLib.Models.BriefInfo;
using SteamWebApiLib.Models.Common;
using SteamWebApiLib.Models.FeaturedCategories;
using SteamWebApiLib.Models.PackageDetails;
using SteamWebApiLib.Tests.Helpers;
using Xunit;

namespace SteamWebApiLib.Tests.Models;

public sealed class ModelContractTests
{
    public ModelContractTests()
    {
    }

    [Fact]
    public void GetHashCode_SameIdWithManyTypes_SpreadsOverManyValues()
    {
        // Arrange.
        const Int32 count = 100;
        var types = Enumerable.Range(1, count).ToArray();

        // Act.
        var apps = types.Select(type => new SteamApp { SteamAppId = 1, Type = $"type {type}" }.GetHashCode()).Distinct();
        var items = types.Select(type => new SteamAppInfo { Id = 1, Type = type }.GetHashCode()).Distinct();

        // Assert.
        Assert.InRange(apps.Count(), count / 2, count);
        Assert.InRange(items.Count(), count / 2, count);
    }

    [Fact]
    public void ToString_MissingName_ReturnsEmptyText()
    {
        // Arrange.
        var models = new Object[]
        {
            new Category(),
            new FeaturedCategory(),
            new FeaturedCategoryShort(),
            new FullGame(),
            new Genre(),
            new Highlighted(),
            new Movie(),
            new PackageApp(),
            new PackageGroup(),
            new PackageInfo(),
            new SteamApp(),
            new SteamAppBriefInfo(),
            new SteamAppInfo(),
            new StoreSpecials(),
        };

        // Act & Assert.
        Assert.All(models, model => Assert.Equal(String.Empty, model.ToString()));
    }

    [Fact]
    public void ToString_CatalogEntryOrParentGame_ReturnsTheName()
    {
        // Arrange.
        const String name = "Portal 2";

        // Act & Assert.
        Assert.Equal(name, new SteamAppBriefInfo { AppId = 620, Name = name }.ToString());
        Assert.Equal(name, new FullGame { AppId = 620, Name = name }.ToString());
    }

    [Fact]
    public void ToString_PriceWithoutCurrency_ShowsOnlyTheAmount()
    {
        // Arrange.
        var price = new PriceOverview { Final = 14.25 };

        // Act & Assert.
        using (new CultureScope("en-US"))
        {
            Assert.Equal("14.25", price.ToString());
        }
    }
}
