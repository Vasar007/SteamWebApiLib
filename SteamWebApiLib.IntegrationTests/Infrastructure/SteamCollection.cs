using System;
using Xunit;

namespace SteamWebApiLib.IntegrationTests.Infrastructure;

/// <summary>
/// Puts all live tests in one collection, so they share a client and never run in parallel.
/// </summary>
[CollectionDefinition(Name)]
public sealed class SteamCollection : ICollectionFixture<SteamFixture>
{
    public const String Name = "Live Steam service";

    public SteamCollection()
    {
    }
}
