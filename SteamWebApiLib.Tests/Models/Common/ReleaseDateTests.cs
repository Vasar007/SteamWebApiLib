using SteamWebApiLib.Models.Common;
using SteamWebApiLib.Tests.TestCases;
using SteamWebApiLib.Tests.TestCases.Models.Common;
using Xunit;

namespace SteamWebApiLib.Tests.Models.Common;

public sealed class ReleaseDateTests
{
    public ReleaseDateTests()
    {
    }

    [Theory]
    [ClassData(typeof(ReleaseDateCases))]
    public void ToString_DateAndStatus_ShowsOnlyKnownFacts(TestCase<ReleaseDateText> testCase)
    {
        // Arrange.
        var text = testCase.Value;
        var release = new ReleaseDate { Date = text.Date, ComingSoon = text.ComingSoon };

        // Act & Assert.
        Assert.Equal(text.Expected, release.ToString());
    }
}
