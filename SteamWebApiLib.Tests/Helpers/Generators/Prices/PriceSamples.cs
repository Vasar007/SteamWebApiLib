using System;
using System.Globalization;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace SteamWebApiLib.Tests.Helpers.Generators.Prices
{
    internal static class PriceSamples
    {
        public static String AppResponse(Int32 appId, Int32 initialCents, Int32 finalCents, Int32 individualCents)
        {
            var data = new
            {
                steam_appid = appId,
                price_overview = new { initial = initialCents, final = finalCents, individual = individualCents },
            };
            var response = new JObject
            {
                [appId.ToString(CultureInfo.InvariantCulture)] = JObject.FromObject(new { success = true, data }),
            };

            return response.ToString(Formatting.None);
        }

        public static String AppJson(Int32 initialCents, Int32 finalCents)
        {
            return JsonConvert.SerializeObject(new
            {
                price_overview = new { initial = initialCents, final = finalCents },
            });
        }

        public static JsonSerializerSettings SerializationSettings(DefaultValueHandling defaults)
        {
            return new JsonSerializerSettings { DefaultValueHandling = defaults };
        }
    }
}
