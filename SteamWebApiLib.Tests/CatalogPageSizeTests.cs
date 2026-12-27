using System;
using System.Threading.Tasks;
using SteamWebApiLib.Tests.Helpers.Stubs.Http;
using Xunit;

namespace SteamWebApiLib.Tests;

public sealed class CatalogPageSizeTests
{
    public CatalogPageSizeTests()
    {
    }

    [Theory]
    [InlineData(1)]
    [InlineData(10_000)]
    [InlineData(50_000)]
    public async Task GetAppListAsync_PageSize_AppliesToEveryPage(Int32 pageSize)
    {
        // Arrange.
        using var fixture = CatalogFixture.WithPageSize(pageSize);

        // Act.
        var catalog = await fixture.Client.GetAppListAsync();

        // Assert.
        Assert.Equal(2, catalog.Apps!.Length);
        Assert.Equal(2, fixture.Requests.Count);
        Assert.All(fixture.Requests, request => Assert.Contains($"max_results={pageSize}", request.RequestUri!.Query.TrimStart('?').Split('&')));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(50_001)]
    public async Task GetAppListAsync_PageSizeOutOfRange_FailsBeforeTheFirstRequest(Int32 pageSize)
    {
        // Arrange.
        using var fixture = CatalogFixture.WithPageSize(pageSize);

        // Act.
        await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Client.GetAppListAsync());

        // Assert.
        Assert.Empty(fixture.Requests);
    }
}
