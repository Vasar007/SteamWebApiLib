using System;
using System.Globalization;

namespace SteamWebApiLib.Tests.Helpers
{
    internal sealed class CultureScope : IDisposable
    {
        private readonly CultureInfo _previous;

        public CultureScope(String culture)
        {
            _previous = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
        }

        public void Dispose()
        {
            CultureInfo.CurrentCulture = _previous;
        }
    }
}
