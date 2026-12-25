using System;
using System.Collections.Generic;
using System.Linq;
using SteamWebApiLib.Models.Requests;
using SteamWebApiLib.Tests.Helpers.Stubs.Http;

namespace SteamWebApiLib.Tests.TestCases
{
    /// <summary>
    /// Every request except the catalog, with one text field of its response.
    /// </summary>
    internal sealed class TextRouteCases : TestCaseSource<TextRoute>
    {
        private const Int32 Id = 42;

        public TextRouteCases()
        {
        }

        public override IEnumerable<TextRoute> GetCases()
        {
            yield return new TextRoute(
                "App details",
                SteamClientFixture.StoreUrl + "$base/api/appdetails",
                @"{""42"":{""success"":true,""data"":{""new_field"":{""a"":1},""steam_appid"":42,""name"":""$text""}}}",
                async client => (await client.GetSteamAppAsync(Id).ConfigureAwait(false)).Name
            );
            yield return new TextRoute(
                "Package details",
                SteamClientFixture.StoreUrl + "$base/api/packagedetails",
                @"{""42"":{""success"":true,""data"":{""new_field"":{""a"":1},""name"":""$text""}}}",
                async client => (await client.GetPackageInfoAsync(Id).ConfigureAwait(false)).Name
            );
            yield return new TextRoute(
                "News",
                SteamClientFixture.ApiUrl + "$base/ISteamNews/GetNewsForApp/v0002/",
                @"{""appnews"":{""new_field"":{""a"":1},""appid"":42,""newsitems"":[{""title"":""$text""}]}}",
                async client => (await client.GetAppNewsAsync(new GetNewsRequest(Id)).ConfigureAwait(false)).NewsItems?.Single().Title
            );
            yield return new TextRoute(
                "Reviews",
                SteamClientFixture.ApiUrl + "$base/IUserReviewsService/GetAppReviews/v1/",
                @"{""response"":{""new_field"":{""a"":1},""reviews"":[{""review"":""$text""}]}}",
                async client => (await client.GetReviewsAsync(new GetReviewsRequest(Id)).ConfigureAwait(false)).Reviews?.Single().Comment
            );
            yield return new TextRoute(
                "Featured apps",
                SteamClientFixture.StoreUrl + "$base/api/featured",
                @"{""new_field"":{""a"":1},""featured_win"":[{""id"":42,""name"":""$text""}],""status"":1}",
                async client => (await client.GetFeaturedAppsAsync().ConfigureAwait(false)).FeaturedWin?.Single()?.Name
            );
            yield return new TextRoute(
                "Featured categories",
                SteamClientFixture.StoreUrl + "$base/api/featuredcategories",
                @"{""new_field"":{""a"":1},""top_sellers"":{""items"":[{""id"":42,""name"":""$text""}]},""status"":1}",
                async client => (await client.GetFeaturedCategoriesAsync().ConfigureAwait(false)).TopSellers?.Items?.Single()?.Name
            );
        }
    }
}
