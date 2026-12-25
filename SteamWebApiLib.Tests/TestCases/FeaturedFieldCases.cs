using System;
using System.Collections.Generic;
using SteamWebApiLib.Models.Featured;

namespace SteamWebApiLib.Tests.TestCases
{
    public sealed record FeaturedField(String Name, String PropertyName);

    internal sealed class FeaturedFieldCases : TestCaseSource<FeaturedField>
    {
        public FeaturedFieldCases()
        {
        }

        public override IEnumerable<FeaturedField> GetCases()
        {
            yield return new FeaturedField("featured_win", nameof(FeaturedApps.FeaturedWin));
            yield return new FeaturedField("featured_mac", nameof(FeaturedApps.FeaturedMac));
            yield return new FeaturedField("featured_linux", nameof(FeaturedApps.FeaturedLinux));
            yield return new FeaturedField("large_capsules", nameof(FeaturedApps.LargeCapsules));
        }
    }
}
