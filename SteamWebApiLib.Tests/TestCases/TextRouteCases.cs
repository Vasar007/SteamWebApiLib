using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SteamWebApiLib;
using SteamWebApiLib.Models.Requests;
using SteamWebApiLib.Tests.Helpers.Stubs.Http;

namespace SteamWebApiLib.Tests.TestCases
{
    /// <summary>
    /// Every request except the catalog, with one text field of its response.
    /// </summary>
    internal sealed class TextRouteCases : List<Object[]>
    {
        private const Int32 Id = 42;

        private static readonly Dictionary<String, (String Address, String Body, Func<SteamApiClient, Task<String?>> Read)> Routes = new()
        {
            {
                "App details",
                (
                    SteamClientFixture.StoreUrl + "$base/api/appdetails",
                    @"{""42"":{""success"":true,""data"":{""new_field"":{""a"":1},""steam_appid"":42,""name"":""$text""}}}",
                    async client => (await client.GetSteamAppAsync(Id).ConfigureAwait(false)).Name
                )
            },
            {
                "Package details",
                (
                    SteamClientFixture.StoreUrl + "$base/api/packagedetails",
                    @"{""42"":{""success"":true,""data"":{""new_field"":{""a"":1},""name"":""$text""}}}",
                    async client => (await client.GetPackageInfoAsync(Id).ConfigureAwait(false)).Name
                )
            },
            {
                "News",
                (
                    SteamClientFixture.ApiUrl + "$base/ISteamNews/GetNewsForApp/v0002/",
                    @"{""appnews"":{""new_field"":{""a"":1},""appid"":42,""newsitems"":[{""title"":""$text""}]}}",
                    async client => (await client.GetAppNewsAsync(new GetNewsRequest(Id)).ConfigureAwait(false)).NewsItems?.Single().Title
                )
            },
            {
                "Reviews",
                (
                    SteamClientFixture.ApiUrl + "$base/IUserReviewsService/GetAppReviews/v1/",
                    @"{""response"":{""new_field"":{""a"":1},""reviews"":[{""review"":""$text""}]}}",
                    async client => (await client.GetReviewsAsync(new GetReviewsRequest(Id)).ConfigureAwait(false)).Reviews?.Single().Comment
                )
            },
            {
                "Featured apps",
                (
                    SteamClientFixture.StoreUrl + "$base/api/featured",
                    @"{""new_field"":{""a"":1},""featured_win"":[{""id"":42,""name"":""$text""}],""status"":1}",
                    async client => (await client.GetFeaturedAppsAsync().ConfigureAwait(false)).FeaturedWin?.Single()?.Name
                )
            },
            {
                "Featured categories",
                (
                    SteamClientFixture.StoreUrl + "$base/api/featuredcategories",
                    @"{""new_field"":{""a"":1},""top_sellers"":{""items"":[{""id"":42,""name"":""$text""}]},""status"":1}",
                    async client => (await client.GetFeaturedCategoriesAsync().ConfigureAwait(false)).TopSellers?.Items?.Single()?.Name
                )
            },
        };

        public TextRouteCases()
        {
            foreach (var route in Routes.Keys)
            {
                Add(new Object[] { route });
            }
        }

        public static String GetAddress(String route, String basePath)
        {
            return Routes[route].Address.Replace("$base", basePath);
        }

        public static String GetBody(String route, String text)
        {
            return Routes[route].Body.Replace("$text", text);
        }

        public static Task<String?> ReadTextAsync(String route, SteamApiClient client)
        {
            return Routes[route].Read(client);
        }
    }
}
