using System;
using System.Collections.Generic;
using SteamWebApiLib.Models.Featured;

namespace SteamWebApiLib.Tests.TestCases
{
    internal sealed class FeaturedSections : List<Object[]>
    {
        public FeaturedSections()
        {
            Add(new Object[] { "featured_win", nameof(FeaturedApps.FeaturedWin) });
            Add(new Object[] { "featured_mac", nameof(FeaturedApps.FeaturedMac) });
            Add(new Object[] { "featured_linux", nameof(FeaturedApps.FeaturedLinux) });
            Add(new Object[] { "large_capsules", nameof(FeaturedApps.LargeCapsules) });
        }
    }
}
