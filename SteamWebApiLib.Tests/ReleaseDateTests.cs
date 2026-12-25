using System;
using SteamWebApiLib.Models.Common;
using Xunit;

namespace SteamWebApiLib.Tests
{
    public sealed class ReleaseDateTests
    {
        public ReleaseDateTests()
        {
        }

        [Theory]
        [InlineData(null, false, "")]
        [InlineData(" ", false, "")]
        [InlineData("", true, "Coming Soon")]
        [InlineData("Q3 2027", true, "Q3 2027")]
        [InlineData("18 May, 2015", false, "18 May, 2015")]
        public void ToString_DateAndStatus_ShowsOnlyKnownFacts(String? date, Boolean comingSoon, String expected)
        {
            // Arrange.
            var release = new ReleaseDate { Date = date, ComingSoon = comingSoon };

            // Act & Assert.
            Assert.Equal(expected, release.ToString());
        }
    }
}
