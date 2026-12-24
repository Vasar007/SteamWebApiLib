using System;
using Newtonsoft.Json;

namespace SteamWebApiLibTests.Helpers
{
    internal sealed class StrictJsonScope : IDisposable
    {
        private readonly Func<JsonSerializerSettings>? _previous;

        public StrictJsonScope()
        {
            _previous = JsonConvert.DefaultSettings;
            JsonConvert.DefaultSettings = () => new JsonSerializerSettings
            {
                CheckAdditionalContent = true,
                MissingMemberHandling = MissingMemberHandling.Error,
            };
        }

        public void Dispose()
        {
            JsonConvert.DefaultSettings = _previous;
        }
    }
}
