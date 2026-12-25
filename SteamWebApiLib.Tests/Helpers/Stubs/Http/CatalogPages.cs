using System;

namespace SteamWebApiLib.Tests.Helpers.Stubs.Http
{
    internal static class CatalogPages
    {
        public const Int32 FirstAppId = 5;
        public const Int32 GameId = 10;
        public const Int32 DlcId = 20;
        public const Int32 MovieId = 30;
        public const String FirstAppName = "Hardware";
        public const String Game = "Game";
        public const String Dlc = "DLC";
        public const String Movie = "Movie";

        public static readonly String First = CreatePage(CreateApp(FirstAppId, FirstAppName), FirstAppId, more: true);
        public static readonly String Middle = CreatePage(
            CreateApp(GameId, Game) + "," + CreateApp(DlcId, Dlc),
            DlcId,
            more: true
        );
        public static readonly String Last = CreatePage(CreateApp(MovieId, Movie), MovieId, more: false);

        public static String SingleApp(String name)
        {
            return CreateAppList(CreateApp(42, name));
        }

        public static String TwoApps(String firstName, String secondName)
        {
            return CreateAppList(CreateApp(1, firstName) + "," + CreateApp(2, secondName));
        }

        private static String CreateApp(Int32 id, String name)
        {
            return $@"{{""appid"":{id},""name"":""{name}""}}";
        }

        private static String CreateAppList(String apps)
        {
            return @"{""response"":{""apps"":[" + apps + "]}}";
        }

        private static String CreatePage(String apps, Int32 lastAppId, Boolean more)
        {
            var flag = more ? "true" : "false";
            return @"{""response"":{""apps"":[" + apps + @"],""have_more_results"":" + flag +
                @",""last_appid"":" + lastAppId + "}}";
        }
    }
}
