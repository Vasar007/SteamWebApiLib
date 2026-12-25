using System;
using System.Threading.Tasks;
using BenchmarkDotNet.Attributes;
using SteamWebApiLib;
using SteamWebApiLib.Models.AppDetails;
using SteamWebApiLib.Models.BriefInfo;
using SteamWebApiLib.Models.FeaturedCategories;
using SteamWebApiLib.Models.News;
using SteamWebApiLib.Models.Requests;
using SteamWebApiLib.Models.Reviews;

namespace SteamWebApiLib.Benchmarks;

/// <summary>
/// Measures the client alone. The transport returns generated bodies from memory, so no network time is included.
/// </summary>
[MemoryDiagnoser]
public class ClientBenchmarks
{
    private readonly SteamApiClient _client = SteamApiClient.CreateWithHandlers(
        new SteamApiConfig { ApiKey = "0123456789abcdef0123456789abcdef" },
        new GeneratedSteamHandler(),
        new GeneratedSteamHandler()
    );

    public ClientBenchmarks()
    {
    }

    /// <summary>
    /// Fails before any measurement if a call does not read the generated body.
    /// </summary>
    [GlobalSetup]
    public async Task Check()
    {
        Require((await App()).Name == "Generated app");
        Require((await Categories()).TopSellers?.Items?.Length == SteamBodies.FeaturedItems);
        Require((await News()).NewsItems?.Length == SteamBodies.NewsItems);
        Require((await Reviews()).Reviews?.Count == SteamBodies.Reviews);
        Require((await Catalog()).Apps?.Length == SteamBodies.CatalogApps);
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        _client.Dispose();
    }

    [Benchmark]
    public Task<SteamApp> App()
    {
        return _client.GetSteamAppAsync(SteamBodies.AppId);
    }

    [Benchmark]
    public Task<FeaturedCategories> Categories()
    {
        return _client.GetFeaturedCategoriesAsync();
    }

    [Benchmark]
    public Task<SteamAppNews> News()
    {
        return _client.GetAppNewsAsync(new GetNewsRequest(SteamBodies.AppId));
    }

    [Benchmark]
    public Task<ReviewsResponse> Reviews()
    {
        return _client.GetReviewsAsync(new GetReviewsRequest(SteamBodies.AppId));
    }

    [Benchmark]
    public Task<SteamAppBriefInfoList> Catalog()
    {
        return _client.GetAppListAsync();
    }

    private static void Require(bool condition)
    {
        if (!condition) throw new InvalidOperationException("A call returned other data than the generated body has.");
    }
}
