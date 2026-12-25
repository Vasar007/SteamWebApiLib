using System;
using System.Collections.Generic;

namespace SteamWebApiLib.Tests.TestCases
{
    public sealed record FeaturedSection(String Method, String Json);

    internal sealed class FeaturedSectionCases : TestCaseSource<FeaturedSection>
    {
        public FeaturedSectionCases()
        {
        }

        public override IEnumerable<FeaturedSection> GetCases()
        {
            yield return new FeaturedSection("featured", @"""large_capsules"":[]");
            yield return new FeaturedSection("featured", @"""featured_win"":[]");
            yield return new FeaturedSection("featured", @"""featured_mac"":[]");
            yield return new FeaturedSection("featured", @"""featured_linux"":[]");
            yield return new FeaturedSection("featuredcategories", @"""specials"":{}");
            yield return new FeaturedSection("featuredcategories", @"""coming_soon"":{}");
            yield return new FeaturedSection("featuredcategories", @"""top_sellers"":{}");
            yield return new FeaturedSection("featuredcategories", @"""new_releases"":{}");
            yield return new FeaturedSection("featuredcategories", @"""genres"":{}");
            yield return new FeaturedSection("featuredcategories", @"""trailerslideshow"":{}");
        }
    }
}
