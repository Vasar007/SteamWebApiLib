using SteamWebApiLib.Models.Common;
using Xunit;

namespace SteamWebApiLib.Tests
{
    public sealed class PlatformsTests
    {
        public PlatformsTests()
        {
        }

        [Fact]
        public void ToString_SomePlatforms_ListsOnlyThese()
        {
            Assert.Equal("Windows", new Platforms { Windows = true }.ToString());
            Assert.Equal("Windows,Mac", new Platforms { Windows = true, Mac = true }.ToString());
            Assert.Equal("Linux,Mac", new Platforms { Linux = true, Mac = true }.ToString());
            Assert.Equal("Windows,Linux,Mac", new Platforms { Windows = true, Linux = true, Mac = true }.ToString());
            Assert.Equal("", new Platforms().ToString());
        }
    }
}
