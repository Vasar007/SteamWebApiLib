using System;
using System.Collections.Generic;

namespace SteamWebApiLib.Tests.TestCases
{
    internal sealed class FeaturedSectionCases : List<Object[]>
    {
        public FeaturedSectionCases()
        {
            Add(new Object[] { "featured", @"""large_capsules"":[]" });
            Add(new Object[] { "featured", @"""featured_win"":[]" });
            Add(new Object[] { "featured", @"""featured_mac"":[]" });
            Add(new Object[] { "featured", @"""featured_linux"":[]" });
            Add(new Object[] { "featuredcategories", @"""specials"":{}" });
            Add(new Object[] { "featuredcategories", @"""coming_soon"":{}" });
            Add(new Object[] { "featuredcategories", @"""top_sellers"":{}" });
            Add(new Object[] { "featuredcategories", @"""new_releases"":{}" });
            Add(new Object[] { "featuredcategories", @"""genres"":{}" });
            Add(new Object[] { "featuredcategories", @"""trailerslideshow"":{}" });
        }
    }
}
