using System;
using System.Collections.Generic;

namespace SteamWebApiLibTests
{
    public static class PriceCases
    {
        public static IEnumerable<Object[]> Cultures()
        {
            yield return new Object[] { String.Empty };
            yield return new Object[] { "en-US" };
            yield return new Object[] { "de-DE" };
            yield return new Object[] { "fr-FR" };
            yield return new Object[] { "ru-RU" };
        }

        public static IEnumerable<Object[]> InvalidPrices()
        {
            yield return new Object[] { @"{""initial"":1900}" };
            yield return new Object[] { @"{""final"":null}" };
            yield return new Object[] { @"{""final"":""14.25""}" };
            yield return new Object[] { @"{""final"":""14,25""}" };
            yield return new Object[] { @"{""final"":14.25}" };
            yield return new Object[] { @"{""final"":""bad""}" };
            yield return new Object[] { @"{""final"":-1}" };
            yield return new Object[] { @"{""final"":""-1""}" };
            yield return new Object[] { @"{""final"":"" 1""}" };
            yield return new Object[] { @"{""initial"":null,""final"":1425}" };
        }

        public static IEnumerable<Object[]> InvalidAmounts()
        {
            yield return new Object[] { -1.0 };
            yield return new Object[] { 14.255 };
            yield return new Object[] { Double.PositiveInfinity };
            yield return new Object[] { 1e17 };
        }
    }
}
